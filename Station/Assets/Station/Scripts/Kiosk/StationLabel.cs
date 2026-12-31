using UnityEngine;
/// A line of text in the station that changes: name plates, reserved places, party box.
public class StationLabel : MonoBehaviour
{
    public enum Kind { Fixed, StationName, Reserved, ReservedNames, Party } public Kind kind; public TextMesh mesh; public float see = 60; Renderer r; float next; ArenaMatch match;
    void Start() { r = GetComponent<Renderer>(); if (kind == Kind.Reserved || kind == Kind.ReservedNames) { float d = 1e9f; foreach (var m in FindObjectsByType<ArenaMatch>(FindObjectsSortMode.None)) { float q = (m.transform.position - transform.position).sqrMagnitude; if (q < d) { d = q; match = m; } } } }
    void Update()
    {
        if ((next -= Time.deltaTime) > 0) return; next = .4f; var g = StationGame.I; if (!g) return; float d = (g.Now - transform.position).magnitude; r.enabled = g.Near(transform.position) < see; bool mine = match && g.reserved == match;
        if (kind == Kind.StationName) mesh.text = StationGame.StationName; else if (kind == Kind.Reserved) r.enabled &= mine; else if (kind == Kind.ReservedNames) mesh.text = mine ? KioskPage.You : ""; else if (kind == Kind.Party) mesh.text = d < 2.5f ? KioskPage.You : "";
    }
}
