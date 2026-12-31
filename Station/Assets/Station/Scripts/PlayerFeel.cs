using System; using UnityEngine;
/// The player's own sounds and vibrations, read from the game: recordings, volumes, how they follow speed and impact, and the vibration patterns.
public class PlayerFeel : ScriptableObject
{
    [Serializable] public class Curve { public string by; public int what; public float[] x, y; public float At(float v) { if (v <= x[0]) return y[0]; for (int i = 1; i < x.Length; i++) if (v <= x[i]) return Mathf.Lerp(y[i - 1], y[i], (v - x[i - 1]) / Mathf.Max(1e-5f, x[i] - x[i - 1])); return y[y.Length - 1]; } }
    [Serializable] public class Layer { public AudioClip[] clips; public float db, cents; public Curve[] curves; } [Serializable] public class State { public Layer[] layers; }
    [Serializable] public class Sound { public string key, by; public float[] at; public float far; public State[] states; }
    [Serializable] public class Feel { public string name; public float[] t, v; public float Length => t[t.Length - 1]; public float At(float s) { if (s <= t[0]) return v[0]; for (int i = 1; i < t.Length; i++) if (s <= t[i]) return Mathf.Lerp(v[i - 1], v[i], (s - t[i - 1]) / Mathf.Max(1e-5f, t[i] - t[i - 1])); return 0; } }
    public Sound[] sounds; public Feel[] feels;
}
