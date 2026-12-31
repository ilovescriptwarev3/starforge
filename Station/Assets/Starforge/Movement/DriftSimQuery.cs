using System;
/// Questions about the collision world: what is under a point, and is something touching it. Same units and axes as DriftSim.
public sealed unsafe partial class DriftSim
{
    int* Node(int i) => (int*)(((ulong*)World)[6] + (ulong)i * 64) + 12;   // left, right, first, count; the box is the six doubles in front
    /// Distance to the first surface along a direction (length 1), or max.
    public double Ray(double x, double y, double z, double dx, double dy, double dz, double max)
    {
        ulong* w = (ulong*)World; if (!built || w[6] == w[7]) return max; double* o = stackalloc double[3] { x, y, z }, d = stackalloc double[3] { dx, dy, dz }; int* stack = stackalloc int[128]; int n = 1; stack[0] = 0;
        while (n > 0)
        {
            var q = Node(stack[--n]); double* b = (double*)(q - 12); double t0 = 0, t1 = max; bool hit = true;
            for (int k = 0; k < 3 && hit; k++) { if (Math.Abs(d[k]) < 1e-12) { hit = o[k] >= b[k] - 1e-6 && o[k] <= b[k + 3] + 1e-6; continue; } double p = (b[k] - o[k]) / d[k], r = (b[k + 3] - o[k]) / d[k]; if (p > r) (p, r) = (r, p); t0 = Math.Max(t0, p - 1e-6); t1 = Math.Min(t1, r + 1e-6); hit = t0 <= t1; }
            if (!hit) continue; if (q[0] >= 0) { if (n < 126) { stack[n++] = q[0]; stack[n++] = q[1]; } continue; }
            for (int i = 0; i < q[3]; i++)
            {
                double* t = (double*)(w[0] + (ulong)((int*)w[9])[q[2] + i] * 0x68); double ax = t[3] - t[0], ay = t[4] - t[1], az = t[5] - t[2], bx = t[6] - t[0], by = t[7] - t[1], bz = t[8] - t[2]; double px = dy * bz - dz * by, py = dz * bx - dx * bz, pz = dx * by - dy * bx, det = ax * px + ay * py + az * pz; if (Math.Abs(det) < 1e-12) continue;
                double sx = x - t[0], sy = y - t[1], sz = z - t[2], u = (sx * px + sy * py + sz * pz) / det; if (u < 0 || u > 1) continue; double qx = sy * az - sz * ay, qy = sz * ax - sx * az, qz = sx * ay - sy * ax, v = (dx * qx + dy * qy + dz * qz) / det; if (v < 0 || u + v > 1) continue; double h = (bx * qx + by * qy + bz * qz) / det; if (h >= 0 && h < max) max = h;
            }
        }
        return max;
    }
    /// Is any surface within r of this point?
    public bool Near(double x, double y, double z, double r)
    {
        ulong* w = (ulong*)World; if (!built || w[6] == w[7]) return false; int* stack = stackalloc int[128]; int n = 1; stack[0] = 0;
        while (n > 0)
        {
            var q = Node(stack[--n]); double* b = (double*)(q - 12); if (x < b[0] - r || y < b[1] - r || z < b[2] - r || x > b[3] + r || y > b[4] + r || z > b[5] + r) continue; if (q[0] >= 0) { if (n < 126) { stack[n++] = q[0]; stack[n++] = q[1]; } continue; }
            for (int i = 0; i < q[3]; i++) if (Gap((double*)(w[0] + (ulong)((int*)w[9])[q[2] + i] * 0x68), x, y, z) < r * r) return true;
        }
        return false;
    }
    // squared distance from a point to a triangle
    static double Gap(double* t, double x, double y, double z)
    {
        double ax = t[3] - t[0], ay = t[4] - t[1], az = t[5] - t[2], bx = t[6] - t[0], by = t[7] - t[1], bz = t[8] - t[2], px = x - t[0], py = y - t[1], pz = z - t[2]; double aa = ax * ax + ay * ay + az * az, ab = ax * bx + ay * by + az * bz, bb = bx * bx + by * by + bz * bz, pa = px * ax + py * ay + pz * az, pb = px * bx + py * by + pz * bz, det = aa * bb - ab * ab;
        if (det > 1e-12) { double u = (bb * pa - ab * pb) / det, v = (aa * pb - ab * pa) / det; if (u >= 0 && v >= 0 && u + v <= 1) return Sq(px - u * ax - v * bx, py - u * ay - v * by, pz - u * az - v * bz); }
        return Math.Min(Edge(px, py, pz, ax, ay, az), Math.Min(Edge(px, py, pz, bx, by, bz), Edge(px - ax, py - ay, pz - az, bx - ax, by - ay, bz - az)));
    }
    static double Sq(double x, double y, double z) => x * x + y * y + z * z;
    static double Edge(double px, double py, double pz, double ex, double ey, double ez) { double l = Sq(ex, ey, ez), k = l < 1e-12 ? 0 : Math.Clamp((px * ex + py * ey + pz * ez) / l, 0, 1); return Sq(px - k * ex, py - k * ey, pz - k * ez); }
}
