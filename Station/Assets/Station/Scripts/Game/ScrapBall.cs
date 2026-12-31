using System; using UnityEngine;
/// Scraprun's big balls: the plinko balls, the giant ball, the two remote-controlled ones, the bomb and what the guns shoot. They fall, bounce, roll and shove you.
public class ScrapBall : MonoBehaviour
{
    public float radius = .9f, bounce = .65f, gravity = .357f, push = 1; public bool frozen = true; public Vector3 velocity, drive; public Action<ScrapBall, Vector3> hit; public string bodySound = "Play_Scraprun_RC_Ball_Hit_Player", wallSound; [NonSerialized] public Vector3 home; [NonSerialized] public float dies; float soundAt; bool resting; Vector3 floor;
    public void Home(bool freeze) { transform.position = home; velocity = Vector3.zero; frozen = freeze; resting = false; }
    void Update() { float dt = Mathf.Min(Time.deltaTime, .1f); if (frozen || !StationGame.I || Scraprun.I && !Scraprun.I.Ready) return; int n = Mathf.Max(1, Mathf.CeilToInt(dt * 90)); for (int i = 0; i < n && !frozen; i++) Step(dt / n); if (!frozen) Shove(); }
    public void Step(float h)
    {
        var p = transform.position; var up = StationGame.I.player.ringGravity ? StationGame.I.player.ringGravity.Up(p, out float g) : Vector3.up * (g = 550) / 550; velocity += (-up * (g * .01f * gravity) + drive) * h; if (drive != Vector3.zero || resting) velocity -= Vector3.ProjectOnPlane(velocity, up) * Mathf.Min(1, .6f * h); float left = h; resting = false;
        for (int k = 0; k < 4 && left > 1e-5f; k++)
        {
            float d = velocity.magnitude * left; if (d < 1e-6f) break; if (!Physics.SphereCast(p, radius * .98f, velocity.normalized, out var w, d + .01f, 1 << DriftBall.Layer, QueryTriggerInteraction.Ignore)) { p += velocity * left; break; }
            float go = Mathf.Clamp(w.distance - .01f, 0, d); p += velocity.normalized * go; left *= 1 - go / d; float into = -Vector3.Dot(velocity, w.normal); if (into > 0) { float e = into < .8f ? 0 : bounce; if (e == 0) resting = true; velocity += w.normal * (into * (1 + e)); if (into > 1.5f && Time.time - soundAt > .15f && wallSound != null) { soundAt = Time.time; StationSounds.Play(wallSound, p); } hit?.Invoke(this, w.point); if (frozen) return; } floor = w.normal;
        }
        for (int k = 0; k < 3; k++) { int m = Physics.OverlapSphereNonAlloc(p, radius * .98f, near, 1 << DriftBall.Layer); bool clear = true; for (int j = 0; j < m; j++) if (Physics.ComputePenetration(Shape, p, Quaternion.identity, near[j], near[j].transform.position, near[j].transform.rotation, out var dir, out float deep) && deep > 1e-4f) { p += dir * deep; clear = false; float into = -Vector3.Dot(velocity, dir); if (into > 0) velocity += dir * into; } if (clear) break; }
        var by = p - transform.position; transform.position = p; if (by.sqrMagnitude > 1e-10f) { var ax = Vector3.Cross(resting || drive != Vector3.zero ? up : floor == Vector3.zero ? up : floor, by); if (ax.sqrMagnitude > 1e-12f) transform.rotation = Quaternion.AngleAxis(by.magnitude / radius * Mathf.Rad2Deg, ax.normalized) * transform.rotation; }
    }
    void Shove()
    {
        if (push <= 0) return; var pl = StationGame.I.player; if (pl.Flying) return; var eye = pl.Eye; var at = transform.position; var low = eye - pl.head.up * .7f; var ab = eye - low; var q = low + ab * Mathf.Clamp01(Vector3.Dot(at - low, ab) / ab.sqrMagnitude); float r = radius + .2f; var n = q - at; float d = n.magnitude; if (d >= r || d < 1e-4f) return; n /= d;
        pl.Push(n * (r - d)); float into = Vector3.Dot(velocity - pl.Velocity, n); if (into > 0) { pl.AddVelocity(n * into * push); if (into > 1 && Time.time - soundAt > .4f) { soundAt = Time.time; StationSounds.Play(bodySound, q); } } hit?.Invoke(this, q);
    }
    static readonly Collider[] near = new Collider[16]; static SphereCollider shape; SphereCollider Shape { get { if (!shape) { var g = new GameObject("Scrap ball shape") { hideFlags = HideFlags.HideAndDontSave, layer = 2 }; g.transform.position = Vector3.up * 1e4f; shape = g.AddComponent<SphereCollider>(); shape.isTrigger = true; } shape.radius = radius * .98f; return shape; } }
}
