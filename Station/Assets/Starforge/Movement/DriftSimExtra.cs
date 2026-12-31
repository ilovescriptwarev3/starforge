using System; using System.Runtime.InteropServices;
/// A small second set of solid triangles (what is built in the level editor) hung next to the big one, so that a change there does not mean working out the whole station again.
/// Call MakeRoom once after Build; SetExtra swaps the small set as often as you like, between two steps.
public sealed unsafe partial class DriftSim
{
    int mainTris = -1, mainNodes, mainIndex, roomTris, roomNodes, roomIndex; public bool HasRoom => mainTris >= 0; public int MainTriangles => mainTris >= 0 ? mainTris : Triangles; public int ExtraNode => mainNodes; public int Nodes { get { ulong* w = (ulong*)World; return (int)((w[7] - w[6]) / 0x40); } }
    static void Empty(byte* node) { double* b = (double*)node; b[0] = b[1] = b[2] = 1e8; b[3] = b[4] = b[5] = 1e8 - 1; int* c = (int*)(node + 0x30); c[0] = c[1] = -1; c[2] = c[3] = 0; }
    /// Room for this many triangles more. Every node moves up one place: the new first one holds the old tree and the small one.
    public void MakeRoom(int tris)
    {
        ulong* w = (ulong*)World; if (!built || mainTris >= 0) throw new InvalidOperationException("Build() first, and only once"); tris = Math.Max(tris, 16); int t = Triangles, n = Nodes, x = (int)((w[10] - w[9]) / 4); roomTris = tris; roomNodes = tris * 2 + 2; roomIndex = tris;
        if ((long)(w[2] - w[0]) < (long)(t + tris) * 0x68) { long b = (long)(t + tris) * 0x68; w[0] = (ulong)Marshal.ReAllocHGlobal((IntPtr)(long)w[0], (IntPtr)b); w[1] = w[0] + (ulong)t * 0x68; w[2] = w[0] + (ulong)b; }
        byte* k = (byte*)Marshal.AllocHGlobal((IntPtr)((long)(n + 1 + roomNodes) * 0x40)); Buffer.MemoryCopy((void*)w[6], k + 0x40, (long)n * 0x40, (long)n * 0x40); for (int i = 1; i <= n; i++) { int* c = (int*)(k + (long)i * 0x40 + 0x30); if (c[0] > 0) { c[0]++; c[1]++; } } Marshal.FreeHGlobal((IntPtr)(long)w[6]); w[6] = (ulong)k; w[7] = w[6] + (ulong)(n + 2) * 0x40; w[8] = w[6] + (ulong)(n + 1 + roomNodes) * 0x40;
        int* ix = (int*)Marshal.AllocHGlobal((IntPtr)((long)(x + roomIndex) * 4)); Buffer.MemoryCopy((void*)w[9], ix, (long)x * 4, (long)x * 4); Marshal.FreeHGlobal((IntPtr)(long)w[9]); w[9] = (ulong)ix; w[10] = w[9] + (ulong)x * 4; w[11] = w[9] + (ulong)(x + roomIndex) * 4; mainTris = t; mainNodes = n + 1; mainIndex = x; Empty(k + (long)mainNodes * 0x40); Top();
    }
    void Top() { byte* k = (byte*)((ulong*)World)[6]; double* a = (double*)k, l = (double*)(k + 0x40), r = (double*)(k + (long)mainNodes * 0x40); bool none = r[0] > r[3]; for (int i = 0; i < 3; i++) { a[i] = none ? l[i] : Math.Min(l[i], r[i]); a[i + 3] = none ? l[i + 3] : Math.Max(l[i + 3], r[i + 3]); } int* c = (int*)(k + 0x30); c[0] = 1; c[1] = mainNodes; c[2] = c[3] = 0; }
    /// Swaps the small set for this one (built already, same surfaces; null for none). False when there is not enough room: then the whole world has to be built again.
    public bool SetExtra(DriftSim o)
    {
        if (mainTris < 0) return false; ulong* w = (ulong*)World; int t = o == null ? 0 : o.Triangles; byte* k = (byte*)w[6]; if (t == 0) { w[1] = w[0] + (ulong)mainTris * 0x68; w[7] = w[6] + (ulong)(mainNodes + 1) * 0x40; w[10] = w[9] + (ulong)mainIndex * 4; Empty(k + (long)mainNodes * 0x40); Top(); return true; }
        ulong* q = (ulong*)o.World; int n = o.Nodes, x = (int)((q[10] - q[9]) / 4); if (t > roomTris || n > roomNodes || x > roomIndex) return false;
        Buffer.MemoryCopy((void*)q[0], (void*)(w[0] + (ulong)mainTris * 0x68), (long)t * 0x68, (long)t * 0x68); byte* to = k + (long)mainNodes * 0x40; Buffer.MemoryCopy((void*)q[6], to, (long)n * 0x40, (long)n * 0x40); for (int i = 0; i < n; i++) { int* c = (int*)(to + (long)i * 0x40 + 0x30); if (c[0] > 0) { c[0] += mainNodes; c[1] += mainNodes; } else c[2] += mainIndex; }
        int* from = (int*)q[9], ix = (int*)w[9] + mainIndex; for (int i = 0; i < x; i++) ix[i] = from[i] + mainTris; w[1] = w[0] + (ulong)(mainTris + t) * 0x68; w[7] = w[6] + (ulong)(mainNodes + n) * 0x40; w[10] = w[9] + (ulong)(mainIndex + x) * 4; Top(); return true;
    }
    void RoomFrom(DriftSim o) { mainTris = o.mainTris; mainNodes = o.mainNodes; mainIndex = o.mainIndex; roomTris = o.roomTris; roomNodes = o.roomNodes; roomIndex = o.roomIndex; }
}
