using System; using System.Collections; using System.Collections.Generic; using System.Linq; using UnityEngine;
/// One of the club's volleyball courts, by the rules of the game's own court (BP_SquareVolleyballCourt and BP_VolleyballBuilder): a floor tile breaks a quarter of a second after the ball touches it;
/// when the ball falls through, that side's tiles come back and the ball goes to that side's tee.
public partial class Volleyball : MonoBehaviour
{
    [Serializable] public class Box { public float[] pos, rot, half; public bool In(Vector3 p) { var l = Quaternion.Inverse(Q(rot)) * (p - V(pos)); return Mathf.Abs(l.x) < half[0] && Mathf.Abs(l.y) < half[1] && Mathf.Abs(l.z) < half[2]; } }
    [Serializable] public class Court { public string name, ball; public float[] pos, rot; public string[] ballOnly, tees, tiles, flash, ground; public Box[] resets; public Box ceiling, lid; } [Serializable] public class File_ { public Court[] courts; }
    static Vector3 V(float[] a) => new Vector3(a[0], a[1], a[2]); static Quaternion Q(float[] a) => new Quaternion(a[0], a[1], a[2], a[3]);
    public TextAsset data; public int index; public Vector3[] spawns = new Vector3[2]; public Court D { get; private set; } public DriftBall Ball { get; private set; } readonly Dictionary<string, StationPiece> by = new Dictionary<string, StationPiece>(); readonly Dictionary<Collider, int> tile = new Dictionary<Collider, int>(); StationPiece[] tiles; float[] breaks; public bool Ready { get; private set; }
    bool loading, slowed; int busy = -1, onTee = -1; Renderer flash; float flashUntil; public int Broken => tiles == null ? 0 : tiles.Count(t => t && !t.GetComponent<Renderer>().enabled);
    StationPiece P(string id) => by.TryGetValue(id, out var p) ? p : null; StationGame S => StationGame.I;
    void Awake()
    {
        D = JsonUtility.FromJson<File_>(data.text).courts[index]; foreach (var r in gameObject.scene.GetRootGameObjects()) foreach (var p in r.GetComponentsInChildren<StationPiece>(true)) if (p.id != null && p.id.StartsWith("VOLLEY|" + D.name + "|")) by[p.id] = p;
        foreach (var id in D.ballOnly) if (P(id)) { P(id).solid = false; P(id).ballOnly = true; } tiles = D.tiles.Select(P).ToArray(); breaks = new float[tiles.Length]; foreach (var t in tiles) if (t) t.solid = false; var b = P(D.ball); if (b) { b.solid = false; Ball = b.gameObject.AddComponent<DriftBall>(); Ball.frozen = true; Ball.touched = Touched; b.gameObject.SetActive(false); } if (D.flash.Length > 0 && P(D.flash[0])) flash = P(D.flash[0]).GetComponent<Renderer>(); Tee(0, false); Tee(1, false);
    }
    void Load()
    {
        loading = true; Physics.queriesHitBackfaces = true; foreach (var p in by.Values) if (p && (p.solid || p.ballOnly || tiles.Contains(p)) && !D.ground.Contains(p.id) && !p.GetComponent<Collider>()) { p.gameObject.layer = DriftBall.Layer; var c = p.gameObject.AddComponent<MeshCollider>(); c.sharedMesh = p.GetComponent<MeshFilter>().sharedMesh; int i = Array.IndexOf(tiles, p); if (i >= 0) tile[c] = i; }
        var lid = new GameObject("Lid") { layer = DriftBall.Layer }; lid.transform.SetParent(transform, false); lid.transform.SetPositionAndRotation(V(D.lid.pos), Q(D.lid.rot)); lid.AddComponent<BoxCollider>().size = V(D.lid.half) * 2; foreach (int s in new[] { 0, 1 }) Tee(s, false); if (Ball) { Ball.ring = S.player.ringGravity; Ball.gameObject.SetActive(true); StartCoroutine(Place(0)); } Ready = true; Debug.Log($"Volleyball ready: {D.name}, {tile.Count} tiles");
    }
    void Tee(int s, bool on) { var p = P(D.tees[s]); if (!p) return; p.GetComponent<Renderer>().enabled = on; if (p.TryGetComponent<Collider>(out var c)) c.enabled = on; }
    void Touched(Collider c) { if (tile.TryGetValue(c, out int i) && breaks[i] == 0) breaks[i] = Time.time + .25f; }
    void Tile(int i, bool on) { var t = tiles[i]; if (!t) return; t.GetComponent<Renderer>().enabled = on; if (t.TryGetComponent<Collider>(out var c)) c.enabled = on; breaks[i] = 0; }
    IEnumerator Place(int side) { busy = side; Ball.transform.position = spawns[side]; Ball.velocity = Ball.spin = Vector3.zero; Ball.frozen = true; Tee(side, true); onTee = side; yield return new WaitForSeconds(2); Ball.frozen = false; busy = -1; }
    /// side 0 = blue (the second half of the tiles), 1 = red.
    IEnumerator Fell(int side) { busy = side; Ball.frozen = true; int half = tiles.Length / 2; for (int i = side == 0 ? half : 0; i < (side == 0 ? tiles.Length : half); i++) Tile(i, true); StationSounds.Play("Play_goal_sound", Ball.transform.position); yield return new WaitForSeconds(1); yield return Place(side); }
    void Update()
    {
        if (!S) return; float far = S.Near(transform.position); if (!Ready) { if (!loading && far < 45 && S.player.enabled) Load(); return; } if (!Ball) return; if (Ball.onStruck == null) Ball.onStruck = _ => Take(false); Online(Time.deltaTime); if (!Mine) return; for (int i = 0; i < breaks.Length; i++) if (breaks[i] > 0 && Time.time >= breaks[i]) { var at = tiles[i].transform; Tile(i, false); breaks[i] = -1; StationSounds.Play("Play_Ball_Collision_VolleyballTile", tiles[i].GetComponent<Renderer>().bounds.center); if (flash) { flash.transform.SetPositionAndRotation(at.position + at.up * .001f, at.rotation); flash.enabled = true; flashUntil = Time.time + .4f; } }
        if (flash && flash.enabled && Time.time > flashUntil) flash.enabled = false; if (busy >= 0) return; var p = Ball.transform.position; for (int s = 0; s < 2; s++) if (D.resets[s].In(p)) { StartCoroutine(Fell(s)); return; } if (onTee >= 0 && (p - spawns[onTee]).magnitude > 1.6f) { Tee(onTee, false); onTee = -1; }
        bool high = D.ceiling.In(p); if (high && !slowed) Ball.velocity /= 6; slowed = high; if ((p - transform.position).magnitude > 40) StartCoroutine(Place(0));
    }
}
