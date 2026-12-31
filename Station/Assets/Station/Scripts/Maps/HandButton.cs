using UnityEngine; using UnityEngine.InputSystem;
/// One of the game's push buttons: press it with a fingertip, or click it without a headset.
public class HandButton
{
    readonly Transform t; readonly Vector3 rest; float press; bool armed = true; public HandButton(Transform b) { t = b; rest = b.localPosition; }
    public bool Pressed(DriftPlayer p)
    {
        if (!t || (p.Eye - t.position).sqrMagnitude > 64) return false; bool on = false; for (int i = 0; i < 2; i++) if (p.HandTracked(i)) on |= (t.position - (p.HandPosition(i) + p.HandRotation(i) * Vector3.forward * .06f)).magnitude < .13f;
        var m = Mouse.current; var c = Camera.main; if (p.Flying && m != null && c && m.leftButton.wasPressedThisFrame) { var r = c.ScreenPointToRay(m.position.ReadValue()); var d = t.position - r.origin; if (d.magnitude < 5 && Vector3.Cross(r.direction, d).magnitude < .14f) on = true; }
        press = Mathf.MoveTowards(press, on ? 1 : 0, Time.deltaTime * 8); t.localPosition = rest - t.localRotation * Vector3.up * press * .02f; if (on && armed) { armed = false; return true; } if (!on) armed = true; return false;
    }
}
