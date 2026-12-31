using System; using System.Collections.Generic;
/// Lets some of the solid triangles move, turn, vanish and come back while you play, and carries the player along.
/// Everything stays in the movement code's own lists: a triangle is 9 corner values, a normal and a surface number (0x68 bytes); a tree node is a box, two children, and its run of the index list (0x40 bytes).
public sealed unsafe partial class DriftSim
{
    static readonly int[] Places = { 0, 0x68, 0x80, 0xd8, 0x248, 0x4b8, 0x4d0, 0x4e8, 0x598, 0x5c0 };   // every position the player remembers: body, hands, contacts, holds
    /// Moves the player and everything they hold on to by the same amount (centimetres).
    public void Carry(double x, double y, double z) { foreach (int o in Places) { double* p = (double*)(Player + o); p[0] += x; p[1] += y; p[2] += z; } }
    public double* Corner(int triangle) => (double*)(((ulong*)World)[0] + (ulong)triangle * 0x68);
    /// Rewrites one triangle. on = false takes it out of the way without giving up its place.
    public void SetTriangle(int i, double ax, double ay, double az, double bx, double by, double bz, double cx, double cy, double cz, bool on)
    {
        double* t = Corner(i); if (!on) { t[0] = t[1] = t[2] = t[4] = t[5] = t[6] = t[8] = 1e9; t[3] = 1e9 + 100; t[7] = 1e9 + 100; t[9] = t[10] = 0; t[11] = 1; return; }
        double ux = bx - ax, uy = by - ay, uz = bz - az, vx = cx - ax, vy = cy - ay, vz = cz - az, nx = uy * vz - uz * vy, ny = uz * vx - ux * vz, nz = ux * vy - uy * vx, l = Math.Sqrt(nx * nx + ny * ny + nz * nz); if (l < 1e-9) { l = 1; nx = ny = 0; nz = 1; }
        t[0] = ax; t[1] = ay; t[2] = az; t[3] = bx; t[4] = by; t[5] = bz; t[6] = cx; t[7] = cy; t[8] = cz; t[9] = nx / l; t[10] = ny / l; t[11] = nz / l;
    }
    /// The tree nodes that hold any of these triangles, children before parents.
    public int[] NodesOf(int first, int count)
    {
        ulong* w = (ulong*)World; int n = (int)((w[7] - w[6]) / 0x40); int* ix = (int*)w[9]; var list = new List<int>(); var up = new int[n]; for (int i = 0; i < n; i++) up[i] = -1; for (int i = 0; i < n; i++) { int* c = (int*)(w[6] + (ulong)i * 0x40 + 0x30); if (c[0] > 0) { up[c[0]] = i; up[c[1]] = i; } }
        var hit = new bool[n]; for (int i = 0; i < n; i++) { int* c = (int*)(w[6] + (ulong)i * 0x40 + 0x30); if (c[0] > 0) continue; for (int k = c[2]; k < c[2] + c[3]; k++) if (ix[k] >= first && ix[k] < first + count) { for (int q = i; q >= 0 && !hit[q]; q = up[q]) hit[q] = true; break; } }
        for (int i = n - 1; i >= 0; i--) if (hit[i]) list.Add(i); return list.ToArray();
    }
    /// The same for many pieces at once, whose triangles follow each other from 'first' on.
    public int[][] NodesOf(int first, int[] counts)
    {
        ulong* w = (ulong*)World; int n = (int)((w[7] - w[6]) / 0x40); int* ix = (int*)w[9]; int total = 0; foreach (int c in counts) total += c; var whose = new int[total]; for (int i = 0, k = 0; i < counts.Length; i++) for (int j = 0; j < counts[i]; j++) whose[k++] = i; var up = new int[n]; for (int i = 0; i < n; i++) up[i] = -1; for (int i = 0; i < n; i++) { int* c = (int*)(w[6] + (ulong)i * 0x40 + 0x30); if (c[0] > 0) { up[c[0]] = i; up[c[1]] = i; } }
        var sets = new HashSet<int>[counts.Length]; for (int i = 0; i < sets.Length; i++) sets[i] = new HashSet<int>(); for (int i = 0; i < n; i++) { int* c = (int*)(w[6] + (ulong)i * 0x40 + 0x30); if (c[0] > 0) continue; for (int k = c[2]; k < c[2] + c[3]; k++) { int t = ix[k] - first; if (t < 0 || t >= total) continue; for (int q = i; q >= 0 && sets[whose[t]].Add(q); q = up[q]) { } } }
        var all = new int[counts.Length][]; for (int i = 0; i < all.Length; i++) { all[i] = new int[sets[i].Count]; sets[i].CopyTo(all[i]); Array.Sort(all[i]); Array.Reverse(all[i]); } return all;
    }
    public void CornerOf(int triangle, out double x, out double y, out double z) { double* c = Corner(triangle); x = c[0]; y = c[1]; z = c[2]; }
    /// Gives a triangle another surface (slippery, normal...).
    public void SetSurface(int triangle, int kind) => *(int*)(Corner(triangle) + 12) = kind;
    public void Refit(int[] nodes)
    {
        ulong* w = (ulong*)World; int* ix = (int*)w[9]; foreach (int i in nodes)
        {
            double* b = (double*)(w[6] + (ulong)i * 0x40); int* c = (int*)(b + 6); double a0 = 1e30, a1 = 1e30, a2 = 1e30, b0 = -1e30, b1 = -1e30, b2 = -1e30;
            if (c[0] > 0) for (int s = 0; s < 2; s++) { double* k = (double*)(w[6] + (ulong)c[s] * 0x40); if (k[0] > k[3]) continue; a0 = Math.Min(a0, k[0]); a1 = Math.Min(a1, k[1]); a2 = Math.Min(a2, k[2]); b0 = Math.Max(b0, k[3]); b1 = Math.Max(b1, k[4]); b2 = Math.Max(b2, k[5]); }
            else for (int s = c[2]; s < c[2] + c[3]; s++) { double* t = Corner(ix[s]); if (t[0] >= 1e9) continue; for (int v = 0; v < 9; v += 3) { a0 = Math.Min(a0, t[v]); a1 = Math.Min(a1, t[v + 1]); a2 = Math.Min(a2, t[v + 2]); b0 = Math.Max(b0, t[v]); b1 = Math.Max(b1, t[v + 1]); b2 = Math.Max(b2, t[v + 2]); } }
            if (a0 > b0) { a0 = a1 = a2 = 1e8; b0 = b1 = b2 = 1e8 - 1; } b[0] = a0; b[1] = a1; b[2] = a2; b[3] = b0; b[4] = b1; b[5] = b2;
        }
    }
}
