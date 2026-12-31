using UnityEngine;
/// Boost pad, launch pad or boost tank. Lives on the piece itself: drag it or copy it and it works in the new place.
public class StationPad : MonoBehaviour
{
    public enum Kind { BoostPad, LaunchPad, BoostTank, SmallPickup, LargePickup, ZDriftBoost } public Kind kind;
    [Tooltip("BoostPad: m/s added the way you already move. LaunchPad: m/s you leave with. Tank / pickup: how much fuel (1 = full).")] public float strength = 5;
    [Tooltip("Seconds before it works again.")] public float cooldown = 1.5f; [Tooltip("LaunchPad: which way, in the pad's own space.")] public Vector3 direction = Vector3.up;
    public Vector3 boxCentre; public Quaternion boxTurn = Quaternion.identity; public Vector3 boxHalf = Vector3.one * .5f;
    float readyAt, ballReadyAt; Renderer[] shown; bool Hides => kind >= Kind.BoostTank && kind != Kind.ZDriftBoost; [Tooltip("ZDriftBoost: never pushes you past this speed.")] public float topSpeed = 13;
    void OnEnable() { StationGame.pads.Add(this); shown = GetComponentsInChildren<Renderer>(); } void OnDisable() => StationGame.pads.Remove(this);
    bool Touch(Vector3 a, Vector3 b, float r) { var q = Quaternion.Inverse(transform.rotation * boxTurn); var c = transform.position + transform.rotation * boxCentre; return StationGame.Crosses(q * (a - c), q * (b - c), boxHalf + Vector3.one * r); }
    public void Check(Vector3 a, Vector3 b, DriftPlayer p)
    {
        if (Hides && Time.time >= readyAt) foreach (var r in shown) if (r && !r.enabled) r.enabled = true;
        if (Time.time < readyAt || (b - transform.position).sqrMagnitude > 2500 || !Touch(a, b, .25f) && !Touch(a - Up * 1f, b - Up * 1f, .2f)) return; Fire(p);
    }
    Vector3 Up => StationGame.I.player.head.up;
    public void Fire(DriftPlayer p)
    {
        if (Hides && (StationGame.I.fuel >= 1 && kind != Kind.BoostTank)) return; readyAt = Time.time + cooldown; if (kind == Kind.BoostTank) QuestLog.Add("Quest_FTUE_Boost");
        if (kind == Kind.ZDriftBoost) { var v = Vector3.ClampMagnitude(p.Velocity + p.Velocity.normalized * strength, topSpeed); if (v.sqrMagnitude > p.Velocity.sqrMagnitude) p.SetVelocity(v); } else if (kind == Kind.BoostPad) p.AddVelocity(p.Velocity.normalized * strength); else if (kind == Kind.LaunchPad) p.SetVelocity(transform.rotation * direction.normalized * strength); else { StationGame.I.Refuel(strength); foreach (var r in shown) if (r) r.enabled = false; }
        StationSounds.Play(kind == Kind.LaunchPad ? "Play_BoostPad_Jump" : kind == Kind.BoostTank || kind == Kind.LargePickup || kind == Kind.ZDriftBoost ? "Play_Player_IonThrust_GrabBoostLarge" : "Play_Player_IonThrust_GrabBoostSmall", transform.position); if (kind != Kind.BoostPad && kind != Kind.LaunchPad) StationTouch.Play("Generic", -1, .35f);
    }
    /// Boost pads speed up balls too.
    public bool Ball(Vector3 a, Vector3 b, float r, ref Vector3 v) { if ((kind != Kind.BoostPad && kind != Kind.ZDriftBoost) || Time.time < ballReadyAt || !Touch(a, b, r)) return false; ballReadyAt = Time.time + cooldown; StationSounds.Play(kind == Kind.ZDriftBoost ? "Play_Player_IonThrust_GrabBoostLarge" : "Play_Player_IonThrust_GrabBoostSmall", transform.position); v += v.normalized * strength; return true; }
    void OnDrawGizmosSelected() { Gizmos.color = Color.cyan; Gizmos.matrix = Matrix4x4.TRS(transform.position + transform.rotation * boxCentre, transform.rotation * boxTurn, Vector3.one); Gizmos.DrawWireCube(Vector3.zero, boxHalf * 2); if (kind == Kind.LaunchPad) { Gizmos.matrix = Matrix4x4.identity; Gizmos.DrawRay(transform.position, transform.rotation * direction.normalized * 5); } }
}
