using System; using System.Numerics; using M = System.Numerics.Matrix4x4; using V = System.Numerics.Vector3; using Q = System.Numerics.Quaternion;
/// The game's own body solver, stage by stage (A2AnimationSubsystem): body facing, head, sway, pogo, arms, fingers.
/// Everything here is in the game's axes: centimetres, X forward, Y right, Z up, with the head at 0,0,0. Rows are axes, row 4 the place.
public sealed class DrifterPose
{
    [Serializable] public class Bone { public string name; public int parent; public float[] pos, rot, bpos, brot; }
    [Serializable] public class Hand { public string name; public int[] bones; public float[] pos, rot; }   // one transform per bone
    [Serializable] public class Part { public string part; public int bone; public float[] at; }
    [Serializable] public class Data { public Part[] wear; public Bone[] bones; public Hand[] poses; public float[] headSocket, leftSocket, rightSocket, pogoSocket; public string[] sway; public float minArm, maxUpper, maxFore, maxAbdomen, maxPelvis, pogoIn, pogoOut; }

    sealed class Arm { public int hand, fore, elbow, twist, shoulder; public float upper, lower, elbowOff, handOff; public M correction, socketInv; }
    readonly Data D; public readonly int N; readonly int[] parent; readonly M[] rest, local; public readonly M[] comp; readonly Arm L, R; readonly int head, abdomen, pelvis; readonly M headSocket, pogoSocket; readonly (int bone, float k)[] sway;
    readonly Hand up, down; readonly Hand[][] named = new Hand[2][]; readonly Hand[] thumbUp = new Hand[2], point = new Hand[2], fist = new Hand[2]; readonly int[][][] finger = new int[2][][];
    V forward = V.UnitX; float look; Vector2 smooth; float pogo; readonly float[,] spring = new float[2, 6]; readonly Q[] curRot, fromRot; readonly V[] curPos, fromPos; readonly int[] shown = { -1, -1 }; readonly float[] blend = { 1, 1 };
    public static readonly M Root = Rows(new V(0, -1, 0), new V(1, 0, 0), V.UnitZ, V.Zero); static readonly M RootInv = Inv(Root);

    /// What the body follows this frame.
    public struct Input { public M head, left, right; public Vector2 velocity; public float floor; public V floorUp; public int leftPose, rightPose; public Vector2 leftFingers, rightFingers; }   // floor: how far under the head, fingers: grip, trigger

    public static M Rows(V x, V y, V z, V p) => new M(x.X, x.Y, x.Z, 0, y.X, y.Y, y.Z, 0, z.X, z.Y, z.Z, 0, p.X, p.Y, p.Z, 1);
    static V Row(in M m, int i) => i == 0 ? new V(m.M11, m.M12, m.M13) : i == 1 ? new V(m.M21, m.M22, m.M23) : i == 2 ? new V(m.M31, m.M32, m.M33) : new V(m.M41, m.M42, m.M43);
    static M Inv(M m) => M.Invert(m, out var r) ? r : M.Identity;
    static V Unit(V v) { float s = v.LengthSquared(); return s > 1e-8f ? v / MathF.Sqrt(s) : v; }
    static V Dir(V v, in M m) => V.TransformNormal(v, m);
    static float Sat(float x) => x < 0 ? 0 : x > 1 ? 1 : x;
    static V V3(float[] a, int i = 0) => new V(a[i * 3], a[i * 3 + 1], a[i * 3 + 2]); static Q Q4(float[] a, int i = 0) => new Q(a[i * 4], a[i * 4 + 1], a[i * 4 + 2], a[i * 4 + 3]);
    public static M From(V p, Q q) { var m = M.CreateFromQuaternion(q); m.M41 = p.X; m.M42 = p.Y; m.M43 = p.Z; return m; }
    static M Socket(float[] a) => new M(a[0], a[1], a[2], 0, a[3], a[4], a[5], 0, a[6], a[7], a[8], 0, a[9], a[10], a[11], 1);

    public DrifterPose(Data d)
    {
        D = d; N = d.bones.Length; parent = new int[N]; rest = new M[N]; local = new M[N]; comp = new M[N]; curRot = new Q[N]; fromRot = new Q[N]; curPos = new V[N]; fromPos = new V[N];
        for (int i = 0; i < N; i++) { parent[i] = d.bones[i].parent; curPos[i] = V3(d.bones[i].pos); curRot[i] = Q4(d.bones[i].rot); rest[i] = local[i] = From(curPos[i], curRot[i]); }
        Chain(); head = B("Head"); abdomen = B("Abdomen"); pelvis = B("Pelvis"); headSocket = Socket(d.headSocket); pogoSocket = Socket(d.pogoSocket);
        L = MakeArm("L", d.leftSocket); R = MakeArm("R", d.rightSocket); sway = Array.ConvertAll(d.sway, s => (B(s), s == "Chest" ? 1.2f : .5f)); Array.Sort(sway, (a, b) => a.Item1 - b.Item1);
        up = P("LookUp"); down = P("LookDown");
        for (int s = 0; s < 2; s++)
        {
            var side = s == 0 ? "Left" : "Right"; var c = s == 0 ? "L" : "R"; named[s] = new[] { P(side + "HandNeutral"), P(side + "HandOpen"), P(side + "HandGrabBall"), P(side + "HoldObject"), P(side + "HoldWrench") }; thumbUp[s] = P(side + "HandThumbsUp"); point[s] = P(side + "HandPoint"); fist[s] = P(side + "HandFist");
            finger[s] = new[] { Three("Thumb" + c), Three("Index" + c), Three("Middle" + c) }; spring[s, 4] = 0;
        }
    }
    int[] Three(string n) => new[] { B(n + "A"), B(n + "B"), B(n + "C") };
    int B(string n) { int i = Array.FindIndex(D.bones, b => b.name == n); if (i < 0) throw new Exception("no bone " + n); return i; }
    Hand P(string n) => Array.Find(D.poses, p => p.name == n) ?? throw new Exception("no pose " + n);
    Arm MakeArm(string s, float[] socket)
    {
        var a = new Arm { hand = B("Hand" + s), fore = B("ForearmLower" + s), elbow = B("ForearmUpper" + s), twist = B("ArmLower" + s), shoulder = B("Arm" + s), socketInv = Inv(Socket(socket)) };
        V At(int b) => Row(comp[b], 3); a.upper = V.Distance(At(a.elbow), At(a.shoulder)); a.lower = V.Distance(At(a.elbow), At(a.hand)); a.elbowOff = V.Distance(At(a.elbow), At(a.twist)); a.handOff = V.Distance(At(a.hand), At(a.fore));
        var x = V.Normalize(Row(rest[a.elbow], 3)); if (x.X < 0) x = -x; var z = V.Normalize(V.UnitZ - x * x.Z); var y = V.UnitY - x * x.Y; y = V.Normalize(y - z * V.Dot(y, z)); a.correction = Inv(Rows(x, y, z, V.Zero)); return a;
    }
    void Chain() { for (int i = 0; i < N; i++) comp[i] = parent[i] < 0 ? local[i] : local[i] * comp[parent[i]]; }

    public void Solve(in Input I, float dt)
    {
        Array.Copy(rest, local, N); Facing(I, dt); Head(I, dt); Chain(); Sway(I, dt); Chain(); Pogo(I, dt); Chain();
        Bend(L, I.left, 1); Bend(R, I.right, -1); Chain(); SetHand(L, I.left, 1); SetHand(R, I.right, -1); Fingers(0, I.leftPose, I.leftFingers, dt); Fingers(1, I.rightPose, I.rightFingers, dt); Chain();
    }

    void Facing(in Input I, float dt)
    {
        var U = V.UnitZ; forward = Unit(forward - U * V.Dot(U, forward)); var hp = Row(I.head, 3); var lh = Row(I.left, 3) - hp; var rh = Row(I.right, 3) - hp; float lw = Sat(lh.Length() * .01f), rw = Sat(rh.Length() * .01f);
        var hu = Row(I.head, 2); float hw = Sat((hu.Z - .1f) * 5) * 2; var hf = Row(I.head, 0); hf = Unit(hf - U * V.Dot(U, hf)); var bl = (hf - hu) * Sat(hu.Z) + hu; float s = bl.LengthSquared(); var rf = s >= 1e-8f ? bl / MathF.Sqrt(s) : forward;
        V Side(V h) { h -= U * V.Dot(U, h); h -= rf * MathF.Min(V.Dot(h, rf) - 30, 0); return Unit(h); }
        var to = Unit(hf * hw + Side(lh) * lw + Side(rh) * rw); float ang = MathF.Acos(Math.Clamp(V.Dot(to, forward), -1, 1)), a = Sat(ang * dt * ang * 20); if (ang < 1e-5f) return;
        var ax = V.Cross(forward, to); if (ax.LengthSquared() < 1e-10f) ax = U; forward = V.Transform(forward, Q.CreateFromAxisAngle(V.Normalize(ax), ang * a));
    }
    /// Starts the body off facing where the head looks (after a jump to another place).
    public void Face(V dir) { dir.Z = 0; if (dir.LengthSquared() > 1e-6f) forward = V.Normalize(dir); smooth = Vector2.Zero; }

    void Head(in Input I, float dt)
    {
        float z = Row(I.head, 0).Z, want = MathF.Max((MathF.Abs(z) - .2f) * 1.25f, 0); if (z <= 0) want = -want; look += (want - look) * Sat(dt * 5); float w = Sat((look + 1) * .5f);
        for (int k = 0; k < up.bones.Length; k++) { var a = Q4(down.rot, k); var b = Q4(up.rot, k); float s = Q.Dot(a, b) < 0 ? -1 : 1; var q = Q.Normalize(a * (s * (1 - w)) + b * w); local[up.bones[k]] = From(V.Lerp(V3(down.pos, k), V3(up.pos, k), w), q); }
        var f = Dir(forward, RootInv); var u = Dir(V.UnitZ, RootInv); local[0] = Rows(V.Cross(f, u), -u, f, Row(local[0], 3)); Chain();
        var H = I.head * RootInv; var ax = Rows(-Row(H, 1), -Row(H, 2), Row(H, 0), V.Zero); var par = comp[parent[head]]; var keep = Row(local[head], 3); var hl = ax * Inv(par); hl.M41 = keep.X; hl.M42 = keep.Y; hl.M43 = keep.Z; local[head] = hl;
        var off = Row(H, 3) - Row(headSocket * (hl * par), 3); local[0].M41 += off.X; local[0].M42 += off.Y; local[0].M43 += off.Z;
    }

    void Sway(in Input I, float dt)
    {
        smooth += (I.velocity - smooth) * Sat(dt * 10); float s2 = smooth.LengthSquared(); if (s2 < 1) return; float sp = MathF.Sqrt(s2); var d = Dir(new V(smooth, 0), RootInv) / sp; var axis = new V(-d.Y, d.X, 0); float ang = Sat(sp * .00125f) * .34906557f;
        // the game puts the whole angle where a turn normally takes half of it; kept
        foreach (var (b, k) in sway) { var a = V.Normalize(Dir(axis, Inv(comp[b]))); float x = ang * k; local[b] = M.CreateFromQuaternion(new Q(a * MathF.Sin(x), MathF.Cos(x))) * local[b]; }
    }

    void Pogo(in Input I, float dt)
    {
        var w = pogoSocket * comp[pelvis] * Root; var u = I.floorUp; float depth = MathF.Max(-I.floor - V.Dot(u, Row(w, 3)), 0), facing = MathF.Abs(V.Dot(u, Unit(Row(w, 1)))), most = D.maxAbdomen + D.maxPelvis; float to = I.floor > 1e6f ? 0 : MathF.Min(depth / MathF.Max(facing, .01f), most);
        pogo += MathF.Min((to <= pogo ? D.pogoOut : D.pogoIn) * dt, 1) * (to - pogo); local[pelvis].M42 -= pogo * D.maxPelvis / most; local[abdomen].M42 -= pogo * D.maxAbdomen / most;
    }

    static M Mirror(M h, float side) => side > 0 ? h : Rows(Row(h, 0), -Row(h, 1), -Row(h, 2), Row(h, 3));
    void Bend(Arm A, in M handIn, float side)
    {
        var U = V.UnitZ; var fw = Dir(forward, RootInv); var sideAx = V.Cross(fw, U); var hc = Mirror(handIn, side) * RootInv; var wrist = A.socketInv * hc; var T = Row(wrist, 3); var S = Row(comp[A.shoulder], 3); var to = T - S; float dist = MathF.Max(to.Length(), .01f); var td = to / dist;
        float reach = (D.minArm * .01f + 1) * dist, grow = Sat((reach - A.upper - A.lower) / (D.maxUpper + D.maxFore)), up = A.upper + grow * D.maxUpper, lo = A.lower + grow * D.maxFore, span = MathF.Min(up + lo, dist);
        float ang = MathF.Acos(Math.Clamp((up * up + span * span - lo * lo) / (2 * up * span), -1, 1));
        var guess = T - Row(hc, 0) * lo; var ow = V.Cross((fw - td) * (td.Z * td.Z) + td, U); ow = Unit(ow) * side; guess += ow * MathF.Max(10 - V.Dot(ow, guess - S), 0);
        float so = (MathF.Max(V.Dot(sideAx, T) * side, V.Dot(S, sideAx) * side) + 5) * side; var pole = (fw * V.Dot(S, fw) + sideAx * so + U * (S.Z - 30) + guess) * .5f;
        var bend = V.Cross(pole - S, T - pole); float bs = bend.LengthSquared(); bend = (bs >= 1e-8f ? bend / MathF.Sqrt(bs) : fw * side) * side;
        var ud = V.Normalize(V.Transform(td, Q.CreateFromAxisAngle(V.Normalize(bend), -ang * side))); var E = S + ud * up; var par = comp[parent[A.shoulder]];
        var sl = A.correction * (Rows(ud, -bend, V.Normalize(V.Cross(bend, ud)), S) * Inv(par)); local[A.shoulder] = sl; var sc = sl * par;
        var wz = Unit(Row(wrist, 2)) * side; var tw = T - E; float fs = MathF.Max(tw.Length(), .01f); var fd = tw / fs; var fy = V.Normalize(wz - fd * V.Dot(fd, wz)); var em = Rows(fd, fy, V.Cross(fd, fy), E);
        var tl = M.CreateTranslation(up - A.elbowOff, 0, 0); local[A.twist] = tl; local[A.elbow] = em * Inv(tl * sc); local[A.fore] = M.CreateTranslation(fs - A.handOff, 0, 0);
    }
    void SetHand(Arm A, in M handIn, float side) => local[A.hand] = A.socketInv * Mirror(handIn, side) * RootInv * Inv(comp[A.fore]);

    // ---- fingers
    void Fingers(int s, int pose, Vector2 pull, float dt)
    {
        void Step(int k, float to) { float damp = 1 / ((dt * dt * 508.14084f + 1.0074606f + dt * 20.023956f) * (dt * 44.444443f) + 1), off = spring[s, k] - to, imp = (off * 44.444443f + spring[s, k + 1]) * dt; spring[s, k] = (imp + off) * damp + to; spring[s, k + 1] = (spring[s, k + 1] - imp * 44.444443f) * damp; }
        Step(2, (pose & 4) != 0 ? -1 : pull.Y); Step(0, pull.X); Step(4, (pose & 1) != 0 ? 0 : 1);
        int kind = pose >> 4; if (kind != shown[s]) { var all = named[s][0].bones; if (shown[s] >= 0) { foreach (int b in all) { fromPos[b] = curPos[b]; fromRot[b] = curRot[b]; } blend[s] = 0; } shown[s] = kind; }
        blend[s] = MathF.Min(1, blend[s] + dt * 10);
        if (kind < named[s].Length) Mix(s, named[s][kind], named[s][kind], 0, null);
        else { float t = spring[s, 2]; Mix(s, named[s][0], thumbUp[s], spring[s, 4], finger[s][0]); Mix(s, named[s][0], t < 0 ? point[s] : fist[s], MathF.Abs(t), finger[s][1]); Mix(s, named[s][0], fist[s], spring[s, 0], finger[s][2]); }
    }
    void Mix(int s, Hand a, Hand b, float w, int[] only)
    {
        for (int k = 0; k < a.bones.Length; k++)
        {
            int n = a.bones[k]; if (only != null && Array.IndexOf(only, n) < 0) continue; var q = Q.Slerp(Q4(a.rot, k), Q4(b.rot, k), w); var p = V.Lerp(V3(a.pos, k), V3(b.pos, k), w);
            if (blend[s] < 1) { q = Q.Slerp(fromRot[n], q, blend[s]); p = V.Lerp(fromPos[n], p, blend[s]); } q = Q.Normalize(q); curRot[n] = q; curPos[n] = p; local[n] = From(p, q);
        }
    }
}
