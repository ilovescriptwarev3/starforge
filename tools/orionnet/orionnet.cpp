// orionnet: a small bridge between the station and Photon Realtime Core (rooms, events and voice). One handle is one connection.
#include "RealtimeCore/Matchmaking/RealtimeClient.h"
#include "RealtimeCore/Voice/VoiceClient.h"
#include "RealtimeCore/Common/ScopedSubscription.h"
#include <algorithm>
#include <cstring>
#include <deque>
#include <map>
#include <mutex>
#include <string>
#ifdef __ANDROID__
// Photon's Android library uses this number (only in a log line) but does not contain it. Without it Android refuses to load the whole plugin.
extern "C" { extern const int on_loss asm("_ZN9ExitGames5Voice4Opus7EncoderIfE22PACKET_LOSS_PERCENTAGEE"); const int on_loss = 10; extern const int on_loss2 asm("_ZN9ExitGames5Voice4Opus7EncoderIsE22PACKET_LOSS_PERCENTAGEE"); const int on_loss2 = 10; }
#endif
#if defined(_WIN32)
#define API extern "C" __declspec(dllexport)
#else
#define API extern "C" __attribute__((visibility("default")))
#endif
using namespace RealtimeCore::Matchmaking; using namespace RealtimeCore::Voice; using RealtimeCore::Common::StringType; using RealtimeCore::Common::Subscription; using RealtimeCore::Common::ScopedSubscription;
namespace {
StringType S(const char* s) { return s ? StringType(reinterpret_cast<const StringType::value_type*>(s)) : StringType(); }
template <class T> std::string C(const T& s) { return std::string(reinterpret_cast<const char*>(s.data()), s.size()); }
// 12 the open rooms (text: name, players, most, one a line), 1 connected, 2 failed (a = code, text), 3 lost (a = cause), 4 in a room (a = me, b = host), 5 could not enter (a = code, text), 6 someone came (a = who, text = name), 7 someone left (a), 8 new host (a), 9 message (a = who, b = kind), 10 left the room, 11 error text
template <class T, class F> Task<void> After(Task<T> t, F f) { f(co_await std::move(t)); }
struct Msg { int type, a, b; std::string data; };
struct Net {
	std::unique_ptr<RealtimeClient> client; std::unique_ptr<VoiceClient> voice; std::unique_ptr<LocalVoice> mic; std::deque<Msg> out; std::vector<ScopedSubscription> subs; std::string region; std::mutex lock; std::map<int, std::shared_ptr<RemoteVoice>> heard; bool picked = false;
	void Put(int t, int a = 0, int b = 0, std::string d = {}) { out.push_back({t, a, b, std::move(d)}); }
};
}
API Net* on_create(const char* app, const char* version, const char* region, int voice)
{
	try {
		auto n = new Net(); ClientConstructOptions o; o.AppId = S(app); o.AppVersion = S(version); n->region = region ? region : ""; o.RegionSelection = n->region.empty() ? RegionSelectionMode::Best : RegionSelectionMode::Select; n->client = std::make_unique<RealtimeClient>(o); auto& c = *n->client;
		n->subs.emplace_back(c.OnDisconnected.Subscribe([n](DisconnectCause w) { n->Put(3, (int)w); }));
		n->subs.emplace_back(c.OnError.Subscribe([n](ClientError e, RealtimeCore::Common::StringViewType t) { n->Put(11, (int)e, 0, C(t)); }));
		n->subs.emplace_back(c.OnPlayerJoined.Subscribe([n](const Player& p) { n->Put(6, p.Number, 0, C(p.Name)); }));
		n->subs.emplace_back(c.OnPlayerLeft.Subscribe([n](int who, bool) { n->Put(7, who); }));
		n->subs.emplace_back(c.OnMasterClientChanged.Subscribe([n](int now, int) { n->Put(8, now); }));
		n->subs.emplace_back(c.SubscribeEvent<std::span<const uint8_t>>(1, 100, [n](uint8_t code, int who, std::span<const uint8_t> d) { n->Put(9, who, code, std::string(reinterpret_cast<const char*>(d.data()), d.size())); }));
		if (voice) {
			VoiceClientOptions v; v.PlaybackDelayMs = 80; n->voice = std::make_unique<VoiceClient>(c, v);
			n->subs.emplace_back(n->voice->OnRemoteVoiceAdded.Subscribe([n](const std::shared_ptr<RemoteVoice>& r) { std::lock_guard<std::mutex> g(n->lock); n->heard[r->GetInfo().PlayerNumber] = r; }));
			n->subs.emplace_back(n->voice->OnRemoteVoiceRemoved.Subscribe([n](const std::shared_ptr<RemoteVoice>& r) { std::lock_guard<std::mutex> g(n->lock); auto i = n->heard.find(r->GetInfo().PlayerNumber); if (i != n->heard.end() && i->second == r) n->heard.erase(i); }));
		}
		return n;
	} catch (...) { return nullptr; }
}
API void on_destroy(Net* n) { if (!n) return; { std::lock_guard<std::mutex> g(n->lock); n->heard.clear(); } n->mic.reset(); n->subs.clear(); n->voice.reset(); n->client.reset(); delete n; }
API void on_service(Net* n) { try { n->client->Service(); if (n->voice) n->voice->Service(); } catch (const std::exception& e) { n->Put(11, -1, 0, e.what()); } }
API void on_connect(Net* n, const char* user, const char* name)
{
	ConnectOptions o; o.Auth.UserId = S(user); o.Username = S(name); n->client->SetPlayerName(S(name));
	(void)After(n->client->Connect(o), [n](auto r) { if (r.IsOk()) n->Put(1); else n->Put(2, (int)r.GetErrorCode(), 0, C(r.GetError().Message)); });
	if (!n->region.empty()) (void)After(n->client->AvailableRegions(), [n](auto r) {   // the list has to be here before one can be picked
		if (!r.IsOk()) { n->Put(11, (int)r.GetErrorCode(), 0, "regions: " + C(r.GetError().Message)); return; }
		(void)After(n->client->SelectRegion(S(n->region.c_str())), [n](auto q) { if (!q.IsOk()) n->Put(11, (int)q.GetErrorCode(), 0, "region: " + C(q.GetError().Message)); });
	});
}
API void on_join(Net* n, const char* room, int most)
{
	CreateRoomOptions o; o.MaxPlayers = (uint8_t)most; o.IsVisible = true; (void)After(n->client->JoinOrCreateRoom(S(room), o), [n](auto r) { if (!r.IsOk()) { n->Put(5, (int)r.GetErrorCode(), 0, C(r.GetError().Message)); return; } int me = n->client->GetLocalPlayer().Number; const Room& q = r.GetValue(); n->Put(4, me, q.GetMasterClientId()); for (const auto& p : q.GetPlayers()) if (p.Number != me && !p.IsInactive) n->Put(6, p.Number, 1, C(p.Name)); });
}
namespace { void Rooms(Net* n, const std::vector<RoomListing>& l) { std::string s; for (const auto& r : l) if (r.IsOpen) s += C(r.Name) + "\t" + std::to_string(r.PlayerCount) + "\t" + std::to_string((int)r.MaxPlayers) + "\n"; n->Put(12, (int)l.size(), 0, s); } }
// asks to be told about the open rooms; only for a connection that is not in one
API void on_browse(Net* n)
{
	n->subs.emplace_back(n->client->OnRoomListUpdated.Subscribe([n](const std::vector<RoomListing>&) { Rooms(n, n->client->GetCachedRoomList()); }));
	(void)After(n->client->JoinLobby(), [n](auto r) { if (!r.IsOk()) n->Put(5, (int)r.GetErrorCode(), 0, C(r.GetError().Message)); else Rooms(n, n->client->GetCachedRoomList()); });
}
API void on_leave(Net* n) { (void)After(n->client->LeaveRoom(), [n](auto) { n->Put(10); }); }
API void on_disconnect(Net* n) { (void)n->client->Disconnect(); }
API int on_state(Net* n) { return (int)n->client->GetState(); }
API int on_ping(Net* n) { return n->client->GetStats().RoundTripTimeMs; }
API int on_time(Net* n) { return n->client->GetServerTime(); }
// to: 0 everyone else, above 0 that player
API int on_send(Net* n, int kind, const uint8_t* data, int size, int sure, int to)
{
	EventOptions o; o.Reliable = sure != 0; o.Channel = sure ? 0 : 1; if (to > 0) o.TargetPlayers = {to}; return n->client->SendEvent((uint8_t)kind, std::span<const uint8_t>(data, (size_t)size), o) ? 1 : 0;
}
// takes the next message; returns its size, or -1 when there is none. A message larger than room is cut.
API int on_poll(Net* n, int* type, int* a, int* b, uint8_t* into, int room)
{
	if (n->out.empty()) return -1; Msg m = std::move(n->out.front()); n->out.pop_front(); *type = m.type; *a = m.a; *b = m.b; int z = std::min((int)m.data.size(), room); if (z > 0) std::memcpy(into, m.data.data(), (size_t)z); return z;
}
API int on_mic_start(Net* n, int rate) { if (!n->voice) return 0; LocalVoiceOptions o; o.InputSamplingRate = rate; o.SamplingRate = 48000; o.Bitrate = 24000; o.VoiceDetection = true; n->mic = n->voice->CreateLocalVoice(o); return n->mic ? 1 : 0; }
API void on_mic_stop(Net* n) { n->mic.reset(); }
API void on_mic_push(Net* n, const float* s, int count) { if (n->mic) n->mic->PushAudio(std::span<const float>(s, (size_t)count)); }
API void on_mic_open(Net* n, int on) { if (n->mic) n->mic->SetTransmitEnabled(on != 0); }
API int on_mic_talking(Net* n) { return n->mic && n->mic->IsTransmitting() ? 1 : 0; }
// one channel at 48000 a second; may be called from the sound thread. Returns how many samples were speech, -1 when that player has no voice.
API int on_hear(Net* n, int who, float* into, int count)
{
	std::shared_ptr<RemoteVoice> r; { std::lock_guard<std::mutex> g(n->lock); auto i = n->heard.find(who); if (i == n->heard.end()) return -1; r = i->second; } return (int)r->GetPlaybackBuffer().Read(std::span<float>(into, (size_t)count));
}
