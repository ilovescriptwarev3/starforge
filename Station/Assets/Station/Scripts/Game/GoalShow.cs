using UnityEngine;
/// The game's goal celebration (BP_VFX_TackleBallGoal01a): the "GOAL!" film on the screens every 2 seconds, and arrows running round the arena in the scorer's colour. Fades in and out over half a second.
public class GoalShow : MonoBehaviour
{
    public Renderer screen, text, pulse; MaterialPropertyBlock p; float fade, clock; bool on; static readonly Color Home = new Color32(0x9D, 0, 0xEE, 255), Away = new Color32(0, 0xE5, 0x0C, 255); Color tint;
    void Start() { p = new MaterialPropertyBlock(); Draw(); } public bool Showing => fade > 0;
    public void Play(int team) { on = true; clock = 0; tint = (team == 0 ? Home : Away).linear * 2; tint /= Mathf.Max(1, tint.maxColorComponent); transform.localRotation = Quaternion.Euler(0, team == 0 ? 0 : 180, 0); } public void Stop() => on = false;
    void Update() { if (!on && fade <= 0) return; fade = Mathf.MoveTowards(fade, on ? 1 : 0, Time.deltaTime * 2); clock += Time.deltaTime; Draw(); }
    void Draw() { screen.enabled = text.enabled = pulse.enabled = fade > 0; if (fade <= 0) return; p.SetFloat("_Phase", clock / 2 % 1); p.SetFloat("_Opacity", fade); p.SetColor("_Color", tint); screen.SetPropertyBlock(p); text.SetPropertyBlock(p); pulse.SetPropertyBlock(p); }
}
