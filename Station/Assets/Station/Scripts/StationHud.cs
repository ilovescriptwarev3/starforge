using System; using System.Collections.Generic; using UnityEngine;
/// The game's own HUD: the brackets round your view, the boost bar with your ping and speed under it, the glow round the ball, and the red arrow that points to it when you cannot see it. Shapes, places, sizes and colours are the game's.
[DefaultExecutionOrder(130)] public class StationHud : MonoBehaviour
{
    public static StationHud I; HudParts parts; Transform root; GameObject brackets; Transform fill; TextMesh text; MeshRenderer arrow, glow; MaterialPropertyBlock block; float nextText, off; bool arrowShown, front; Vector3 arrowAt, lastEye; float speed; public string Reads => text ? text.text : ""; public bool Glowing => glow && glow.enabled; public bool Pointing => arrow && arrow.enabled; public float Boost { get; private set; } public bool Shown => root && root.gameObject.activeSelf; public bool BracketsOn => brackets && brackets.activeInHierarchy;
    static readonly int Color_ = Shader.PropertyToID("_Color"), Turn_ = Shader.PropertyToID("_Turn");
    const float Px = .00035f; /* the panel: 575 x 225 pixels, 0.35 mm each, 27 cm ahead and 12 cm down, tilted 15 degrees */
    public static bool Brackets { get => PlayerPrefs.GetInt("station.hudbrackets", 1) == 1; set => PlayerPrefs.SetInt("station.hudbrackets", value ? 1 : 0); }
    void Awake() { I = this; parts = Resources.Load<HudParts>("Hud"); block = new MaterialPropertyBlock(); if (parts) Make(); }
    void OnDestroy() { if (root) Destroy(root.gameObject); if (glow) Destroy(glow.gameObject); if (arrow) Destroy(arrow.gameObject); if (I == this) I = null; }
    MeshRenderer Part(string n, Transform up, Mesh m, Material mat, Color c) { var o = new GameObject(n, typeof(MeshFilter), typeof(MeshRenderer)) { layer = 5 }; o.transform.SetParent(up, false); o.GetComponent<MeshFilter>().sharedMesh = m; var r = o.GetComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off; r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off; Paint(r, c); return r; }
    void Paint(Renderer r, Color linear) { block.Clear(); block.SetVector(Color_, linear); r.SetPropertyBlock(block); }
    void Make()
    {
        root = new GameObject("HUD").transform; brackets = Part("Brackets", root, parts.brackets, parts.flat, Color.white).gameObject; var panel = new GameObject("Panel").transform; panel.SetParent(root, false); panel.localPosition = new Vector3(0, -.123341f, .272149f); panel.localRotation = Quaternion.Euler(15, 0, 0);
        // boost bar: 375 x 12 pixels, 10 from the top
        var back = Part("Boost back", panel, parts.quad, parts.flat, new Color(.025187f, .025187f, .025187f, .75f)).transform; back.localPosition = new Vector3(0, 96.5f * Px, 0); back.localScale = new Vector3(375 * Px, 12 * Px, 1); fill = Part("Boost", panel, parts.quad, parts.flat2, new Color(.072272f, .723055f, 1)).transform; fill.localPosition = back.localPosition;
        var t = new GameObject("Speed") { layer = 5 }; t.transform.SetParent(panel, false); t.transform.localPosition = new Vector3(0, 80.5f * Px, 0); text = t.AddComponent<TextMesh>(); text.font = parts.font; text.fontSize = 64; text.characterSize = 24 * Px * 10 / 64; text.anchor = TextAnchor.UpperCenter; text.alignment = TextAlignment.Center; text.color = Color.white; var tr = t.GetComponent<MeshRenderer>(); tr.sharedMaterial = new Material(parts.letters) { mainTexture = parts.font.material.mainTexture }; tr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        glow = Part("Ball glow", null, parts.sphere, parts.glow, Color.white); glow.enabled = false; arrow = Part("Ball arrow", null, parts.quad, parts.arrow, new Color(1, 0, 0, .5f)); arrow.transform.localScale = Vector3.one * .06f; arrow.enabled = false; root.gameObject.SetActive(false);
    }
    void LateUpdate()
    {
        if (!parts) return; var g = StationGame.I; var f = GameFlow.I; bool on = g && g.player && !Spectator.Client && !(Spectator.I && Spectator.I.On) && (!f || !f.Busy && f.At != "Entry" && f.Black < .5f); if (root.gameObject.activeSelf != on) root.gameObject.SetActive(on); if (!on) { glow.enabled = arrow.enabled = arrowShown = false; off = 0; return; }
        var head = g.player.head; root.SetPositionAndRotation(head.position, head.rotation); if (brackets.activeSelf != Brackets) brackets.SetActive(Brackets); float dt = Mathf.Max(1e-4f, Time.deltaTime);
        Boost = g.useFuel ? Mathf.Clamp01(g.fuel) : 1; fill.localScale = new Vector3(Mathf.Max(1e-5f, 375 * Px * Boost), 12 * Px, 1); fill.localPosition = new Vector3(-187.5f * Px * (1 - Boost), 96.5f * Px, 0);
        var eye = head.position; float v = g.player.Flying ? Mathf.Min((eye - lastEye).magnitude / dt, 99) : g.player.Velocity.magnitude; lastEye = eye; speed = g.player.Flying ? Mathf.Lerp(speed, v, 1 - Mathf.Exp(-dt * 10)) : v;
        if (Time.unscaledTime >= nextText) { nextText = Time.unscaledTime + .15f; text.text = $"RTT: {(StationNet.I ? StationNet.I.Ping : 0)}ms {speed.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture)} m/s"; }
        var a = g.arena; var ball = a && a.Ready && a.ball && a.ball.gameObject.activeInHierarchy ? a.ball : null; glow.enabled = ball && !ball.frozen; if (ball) { glow.transform.position = ball.transform.position; glow.transform.localScale = Vector3.one * (ball.radius / .1775f * .35f); } Point(ball && g.team >= 0 ? ball.transform : null, head, dt);
    }
    // UHUDIndicatorComponent: an ellipse 1 m ahead. While the ball is outside it the arrow sits on the edge and points the way.
    void Point(Transform ball, Transform head, float dt)
    {
        if (!ball) { arrow.enabled = arrowShown = false; off = 0; return; } var to = ball.position - head.position; var dir = to.normalized; var mid = head.position + head.forward; float t = 1 / Vector3.Dot(dir, head.forward); var plane = head.position + dir * t; var o = plane - mid; float angle = Mathf.Atan2(Vector3.Dot(o, head.up), Vector3.Dot(o, head.right)); front = Vector3.Dot(to, head.forward) >= 0; bool seen = front && o.magnitude < new Vector2(Mathf.Cos(angle) * .52f, Mathf.Sin(angle) * .40f).magnitude;
        off = Mathf.MoveTowards(off, seen ? 0 : 1, dt * 4); if (off <= 0) { arrow.enabled = arrowShown = false; return; } const float Pi = Mathf.PI, B = Pi / 4; if (!front) { angle += Pi; if (angle >= Pi) angle -= 2 * Pi; if (B < angle && angle < Pi / 2) angle = Pi / 2 - B; else if (Pi / 2 < angle && angle < B + Pi / 2) angle = B + Pi / 2; else if (-B > angle && angle > -Pi / 2) angle = B - Pi / 2; else if (angle < -Pi / 2) angle = Mathf.Min(-Pi / 2 - B, angle); }
        var edge = mid + head.right * (Mathf.Cos(angle) * .47f) + head.up * (Mathf.Sin(angle) * .35f); var at = Vector3.Lerp(edge, Vector3.Lerp(edge, ball.position, .5f), 1 - off); var local = Quaternion.Inverse(head.rotation) * (at - head.position); arrowAt = arrowShown && !seen ? Vector3.Lerp(arrowAt, local, Mathf.Clamp01(dt * 15)) : local; arrowShown = true;
        arrow.transform.SetPositionAndRotation(head.position + head.rotation * arrowAt, Quaternion.LookRotation(head.rotation * arrowAt, head.up)); block.Clear(); block.SetVector(Color_, new Vector4(1, 0, 0, .5f * off)); block.SetFloat(Turn_, angle); arrow.SetPropertyBlock(block); arrow.enabled = true;
    }
}
