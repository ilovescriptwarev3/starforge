using System; using System.Collections.Generic; using System.Linq; using UnityEngine; using UnityEngine.InputSystem; using IN = SpectatorInput;
// The game's own camera scripts (Content/Scripts/Cameras/Behaviors), line for line. Everything is in its units: centimetres, X forward, Y right, Z up.

/// aa.freecam.luau
public class FreeCam : SpectatorCamera
{
    const float gravityChase = 6, slowChase = .5f, minFov = 10, maxFov = 160, rotSpeed = 180, fovRot = 2, minMove = 200, maxMove = 25000, rollTolerance = 5; float moveSpeed, mouseSensitivity, rate = 1, lookSmoothness; bool smoothing, alignToGravity = true, localAxes = true, continuousFocus, first = true; Quaternion chaser = Quaternion.identity; Vector3 euler, look; public float near = 1;
    public static readonly (string, Vector3, Vector3)[] places = { ("Driftball District", new Vector3(0, -3000, -27000), new Vector3(0, 0, 90)), ("Club District", new Vector3(24000, 1000, 14000), new Vector3(0, 0, 90)), ("Parkour District", new Vector3(-24150, 1457, 14100), new Vector3(0, 0, 90)), ("Shuttle", new Vector3(1325, 15, 84), new Vector3(0, -5, -53)), ("Ares", new Vector3(0, 13800, -4650), new Vector3(0, 0, -90)) };
    public override void Main() { moveSpeed = Load("moveSpeed", 1600f); mouseSensitivity = Load("mouseSensitivity", 3.6f); fieldOfView = 90; }
    public void GoTo(Vector3 p, Quaternion q, float f) { euler = UE.Euler(q); euler.x = 0; position = p; rotation = q; fieldOfView = f; SnapToGravity(); }
    void SnapToGravity() { chaser = S.UpRotation(position); euler.x = 0; }
    public override void Begin(Vector3 p, Quaternion q, float f) { if (first) { GoTo(places[0].Item2, UE.Turn(places[0].Item3), 90); Snap(); } else GoTo(p, q, f); first = false; Smooth(); }
    void Smooth() { positionSmoothing = smoothing ? .15f : .02f; rotationSmoothing = .02f; lookSmoothness = smoothing ? .7f : 0; fieldOfViewSmoothing = smoothing ? .15f : .05f; }
    void Focus() { if (S.Cast(position, position + Forward * 1000000, out var h, out _)) S.effects.focus = (h - position).magnitude; }
    public override void Gui(SpectatorPanel g)
    {
        if (g.Header("Debug")) { g.Indent(); hideNearestHead = g.Checkbox("Hide nearest head", hideNearestHead); g.Unindent(); }
        if (g.Header("Controls")) { g.Indent(); g.Text("Movement"); g.Indent(); g.Text("Planar Movement: WASD or Left Gamepad Stick\nMove Up and Down: Q and E or Gamepad Triggers\nSpeed Up: Left Shift or Right Shoulder\nSlow Down: Left Control or Left Shoulder"); g.Unindent(); g.Text("Rotation"); g.Indent(); g.Text("Pan: Mouse or Right Gamepad Stick\nRoll: Right Click and Drag or D-Pad Left and Right\nAlign to Current Gravity: Spacebar"); g.Unindent(); g.Text("Other"); g.Indent(); g.Text("Toggle Smoothing: Caps Lock\nZoom: Scroll Wheel or D-Pad Up and Down\nFocus: Middle mouse click"); g.Unindent(); g.Unindent(); }
        g.NewLine(); float a = g.Slider("Move Speed", moveSpeed, minMove, maxMove), b = g.Slider("Mouse Sensitivity", mouseSensitivity, 0, 10); if (a != moveSpeed || b != mouseSensitivity) { moveSpeed = a; mouseSensitivity = b; Save("moveSpeed", a); Save("mouseSensitivity", b); } rate = g.Slider("Speed Adjustment Rate", rate, 0, 5); g.Tooltip("How fast the speed adjustment buttons affect the camera speed"); alignToGravity = g.Checkbox("Automatically Align to Gravity", alignToGravity); localAxes = g.Checkbox("Use Local Movement Axes (Hold alt to use other set of axes)", localAxes);
        g.SeparatorText("Locations"); int n = 0; foreach (var (l, p, e) in places) { if (n++ % 3 != 0) g.SameLine(); if (g.Button(l)) GoTo(p, UE.Turn(e), 90); }
        g.NewLine(); g.SeparatorText("Manual Controls"); position = g.Drag3("Position", position, 10, -100000, 100000); var r = g.Drag3("Rotation (roll, pitch, yaw)", euler, 1, -180, 180); if (g.Dragging("Rotation (roll, pitch, yaw)")) { chaser = S.UpRotation(position); euler = r; rotation = UE.Turn(euler); } fieldOfView = g.Slider("Field of View", fieldOfView, minFov, maxFov); S.nameTags = g.Checkbox("Show name tags", S.nameTags); g.NewLine();
        if (g.Header("Smoothing##smoothingSettingsHeader")) { g.Indent(); bool s = g.Checkbox("Smoothing##smoothingCheckbox", smoothing); if (s != smoothing) { smoothing = s; Smooth(); } lookSmoothness = g.Slider("Look Smoothness", lookSmoothness, 0, 1); positionSmoothing = g.Slider("Position Smoothing", positionSmoothing, 0, 1); rotationSmoothing = g.Slider("Rotation Smoothing", rotationSmoothing, 0, 1); fieldOfViewSmoothing = g.Slider("Field of View Smoothing", fieldOfViewSmoothing, 0, 1); g.Unindent(); }
        if (g.Header("Post Processing Settings")) { g.Indent(); S.nearPlane = g.Slider("Near Clipping Plane", S.nearPlane, 1, 100); if (g.Button("Auto Focus")) Focus(); g.SameLine(); continuousFocus = g.Checkbox("Continuous Auto Focus", continuousFocus); g.Unindent(); }
    }
    public override void Tick(float dt)
    {
        if (IN.Button(2) || IN.Pad(p => p.rightStickButton) || continuousFocus) Focus(); Vector3 forward = Forward, gUp = chaser * UE.Z, gForward = Vector3.ProjectOnPlane(forward, gUp).normalized, right = Right, up = Up; bool local = localAxes ^ IN.Key(Key.LeftAlt);
        if (IN.Key(Key.LeftShift) || IN.Pad(p => p.rightShoulder)) moveSpeed = Mathf.Clamp(moveSpeed * (1 + rate * dt), minMove, maxMove); else if (IN.Key(Key.LeftCtrl) || IN.Pad(p => p.leftShoulder)) moveSpeed = Mathf.Min(moveSpeed * (1 - rate * dt), maxMove);
        if (IN.KeyDown(Key.CapsLock)) { smoothing = !smoothing; Smooth(); }
        fieldOfView -= IN.Wheel * 5; if (IN.Pad(p => p.dpad.up)) fieldOfView -= .5f; else if (IN.Pad(p => p.dpad.down)) fieldOfView += .5f; fieldOfView = Mathf.Clamp(fieldOfView, minFov, maxFov);
        var input = Vector3.zero; if (IN.Key(Key.W)) input += local ? forward : gForward; if (IN.Key(Key.S)) input -= local ? forward : gForward; if (IN.Key(Key.D)) input += right; if (IN.Key(Key.A)) input -= right; if (IN.Key(Key.E)) input += local ? up : gUp; if (IN.Key(Key.Q)) input -= local ? up : gUp; input += right * IN.Left.x + forward * IN.Left.y + up * (IN.RightTrigger - IN.LeftTrigger);
        // slower turning when zoomed in
        float turnSpeed = fovRot * (fieldOfView - 90) / 90 + rotSpeed, mouseSpeed = fovRot * (fieldOfView - 90) / 90 + mouseSensitivity, soft = 1 - Mathf.Pow(1 - lookSmoothness, 3), roll = -euler.x * Mathf.Deg2Rad; var d = Vector3.zero; var m = IN.Mouse_;
        if (IN.Button(1)) d.x += m.x * mouseSensitivity / 2; else { d.z += m.x * mouseSpeed; d.y += m.y * mouseSpeed; } if (IN.Key(Key.RightArrow)) d.z += turnSpeed * dt; if (IN.Key(Key.LeftArrow)) d.z -= turnSpeed * dt; if (IN.Key(Key.UpArrow)) d.y += turnSpeed * dt; if (IN.Key(Key.DownArrow)) d.y -= turnSpeed * dt;
        if (IN.Pad(p => p.dpad.right)) d.x += rotSpeed * dt / 2; else if (IN.Pad(p => p.dpad.left)) d.x -= rotSpeed * dt / 2; d.z += IN.Right.x * turnSpeed * dt; d.y += IN.Right.y * turnSpeed * dt;
        look += new Vector3(d.x, d.y * Mathf.Cos(roll) + d.z * Mathf.Sin(roll), d.z * Mathf.Cos(roll) - d.y * Mathf.Sin(roll)); var step = look * Mathf.Min((1 - soft) * dt * 60, 1);
        if (alignToGravity) { var want = S.UpRotation(position); if (Mathf.Abs(Quaternion.Dot(chaser, want)) < .9999999f && S.Pull(position) != 0) { var next = Quaternion.Slerp(chaser, want, (step.magnitude * gravityChase + slowChase) * dt); float keep = euler.x; euler = UE.Euler(Quaternion.Inverse(next) * UE.FromXZ(forward, next * UE.Z)); euler.x += keep; chaser = next; } }
        if (IN.KeyDown(Key.Space)) SnapToGravity(); euler += step; look -= step; euler.y = Mathf.Clamp(euler.y, -89.9f, 89.9f);
        if ((IN.ButtonUp(1) || IN.PadUp(p => p.dpad.right) || IN.PadUp(p => p.dpad.left)) && Mathf.Abs(euler.x) % 360 <= rollTolerance) euler.x = look.x = 0;
        position += input * moveSpeed * dt; rotation = chaser * UE.Turn(euler);
    }
}

/// anotheraxiom.playercamera.luau
public class PlayerCam : SpectatorCamera
{
    static readonly string[] modes = { "POV", "Auto Orbit", "Manual Orbit" }; int mode = 1; float view = 90, near = 1, radius = 500, height, ahead = 100, threshold = 600, manualSoft = .2f, kbMove = 10, gpMove = 10, wheel = 50, rotSpeed = 180, fovRot = 2, mouseSensitivity = 3.6f, smoothing = .15f, nearOffset = -200; bool clip, dynamicFocus; string search = ""; Vector3 dir = new Vector3(1, 0, 0), euler; string target;
    public override void Main() { positionSmoothing = 0; mode = (int)Load("followMode", 1f); view = Load("fieldOfView", 90f); }
    public override void Begin(Vector3 p, Quaternion q, float f) { S.nearPlane = near; Spectator.Seen best = null; foreach (var s in S.players) if (best == null || (s.head - position).sqrMagnitude < (best.head - position).sqrMagnitude) best = s; target = best?.key; }
    int Index { get { int i = S.players.FindIndex(p => p.key == target); return i < 0 ? 0 : i; } } void Turn(int by) { int n = S.players.Count; if (n > 0) target = S.players[(Index + by + n) % n].key; }
    public void Watch(string key, int how) { target = key; mode = how; }
    public override void Gui(SpectatorPanel g)
    {
        var all = S.players; g.Text("Player Camera"); if (g.Combo("Current Mode", modes[mode - 1])) { bool did = false; for (int i = 0; i < 3; i++) if (g.Selectable(modes[i], i + 1 == mode)) { mode = i + 1; if (mode > 1 && radius <= 0) radius = 500; did = true; } g.EndCombo(did); } g.NewLine();
        if (g.Header("Controls")) { g.Indent(); g.Text("Switch Between Players: Left and Right Arrow Keys or D-pad Left and Right\n    OR left-click on a player to switch to them\nOrbit:"); g.Indent(); g.Text("Right Click and drag or WASD or Gamepad Right Thumbstick\nChange Orbit Radius: Scroll Wheel or Arrow Keys Up and Down or Gamepad Left Stick Forward and Back\nChange FOV: Shift + Scroll Wheel\nToggle between Manual and Auto orbit modes: Spacebar"); g.Unindent(); g.Unindent(); g.NewLine(); }
        if (g.Header("Choose a player"))
        {
            g.Indent(); if (all.Count == 0) g.Text("No players present! Try selecting a different place to read game data from at the top of this window");
            else { if (g.Button("\uf0d9")) Turn(-1); g.SameLine(); g.Text(Index + 1 + "/" + all.Count); g.SameLine(); if (g.Button("\uf0da")) Turn(1); g.SameLine(); g.Text("Currently spectating: " + (all.Find(p => p.key == target)?.name ?? "")); search = g.Input("Filter by name", search); g.BeginList("Player List"); foreach (var p in all) if (p.name.ToLower().Contains(search.ToLower()) && g.Selectable(p.name, p.key == target)) { search = ""; target = p.key; } g.EndList(); }
            g.Unindent(); g.NewLine();
        }
        if (g.Header("Settings"))
        {
            g.Indent(); view = g.Slider("Field of View", view, 10, 170); S.nameTags = g.Checkbox("Show name tags", S.nameTags); clip = g.Checkbox("Clip Everything Before Player", clip); g.Tooltip("Useful for far away zoom shots!"); if (clip) nearOffset = g.Slider("Near Clip Offset", nearOffset, -200, 200); else near = g.Slider("Near Clipping Plane", near, 1, 100);
            if (g.Header("Orbit Settings")) { radius = g.Slider("Orbit Radius", radius, 0, 1000); dir = g.Slider3("Camera Direction", dir, -1, 1).normalized; height = g.Slider("Orbit Height", height, 0, 1000); ahead = g.Slider("Look Ahead Distance", ahead, 0, 300); smoothing = g.Slider("Smoothing", smoothing, 0, 1); }
            if (g.Header("Post Processing Settings")) { dynamicFocus = g.Checkbox("Enable Dynamic Depth Of Field", dynamicFocus); g.Disabled(!dynamicFocus); S.effects.fstop = g.Slider("Depth of Field Fstop", S.effects.fstop, 0, 6); S.effects.sensor = g.Slider("Depth of Field Sensor Width", S.effects.sensor, 0, 100); g.Disabled(false); S.effects.blur = g.Slider("Motion Blur Amount", S.effects.blur, 0, 1); S.effects.vignette = g.Slider("Vignette Intensity", S.effects.vignette, 0, 1); }
            if (g.Header("Other Settings")) { kbMove = g.Slider("Keyboard Move Sensitivity", kbMove, 5, 20); gpMove = g.Slider("Gamepad Move Sensitivity", gpMove, 5, 20); wheel = g.Slider("Mouse Wheel Sensitivity", wheel, 10, 100); fovRot = g.Slider("FOV Rotation Speed Multiplier", fovRot, 1, 3); mouseSensitivity = g.Slider("Mouse Sensitivity", mouseSensitivity, .5f, 6); manualSoft = g.Slider("Manual Orbit Smoothing Multiplier", manualSoft, 0, 1); }
            g.Unindent(); g.NewLine();
        }
        if (g.Button("Save Config")) { Save("followMode", mode); Save("fieldOfView", view); }
    }
    public override void Tick(float dt)
    {
        var all = S.players; if (all.Count == 0) return; if (all.FindIndex(p => p.key == target) < 0) target = all[0].key; if (IN.KeyDown(Key.LeftArrow) || IN.PadDown(p => p.dpad.left)) Turn(-1); else if (IN.KeyDown(Key.RightArrow) || IN.PadDown(p => p.dpad.right)) Turn(1);
        if (IN.ButtonDown(0) && S.CastFromMouse(out var hit)) { var ray = (hit - position).normalized; Spectator.Seen best = null; float most = Mathf.Cos(5 * Mathf.Deg2Rad); foreach (var p in all) { float q = Vector3.Dot((p.head - position).normalized, ray); if (q > most) { most = q; best = p; } } if (best != null) target = best.key; }
        var t = all.Find(p => p.key == target); float change = 0; if (IN.Key(Key.DownArrow)) change += kbMove; if (IN.Key(Key.UpArrow)) change -= kbMove; change -= IN.Left.y * gpMove; if (IN.Key(Key.LeftShift) || IN.Key(Key.RightShift)) view = Mathf.Clamp(view - IN.Wheel * wheel * .1f, 5, 170); else change -= IN.Wheel * wheel;
        radius += change; var stick = IN.Right; if (radius <= 0) { mode = 1; radius = 0; }
        if (mode == 1) { hideNearestHead = true; positionSmoothing = rotationSmoothing = 0; if (change > 0) { mode = 2; radius = 10; } position = t.head; rotation = t.headTurn; }
        else
        {
            hideNearestHead = false; positionSmoothing = rotationSmoothing = smoothing; if (IN.KeyDown(Key.Space)) mode = 5 - mode; var up = t.rootTurn * UE.Z;
            if (mode == 2)
            {
                var see = t.head + t.headTurn * UE.X * ahead; dir = t.velocity.magnitude <= threshold ? -(t.headTurn * UE.X) : -t.velocity.normalized; dir = Vector3.ProjectOnPlane(dir, up); if (dir.sqrMagnitude > 1e-8f) euler = UE.Euler(Quaternion.Inverse(t.rootTurn) * UE.FromXZ(-dir, up));
                var end = t.head + dir * radius + up * height; if (S.Cast(t.head, end, out var h, out _)) end = (h + t.head) / 2; if (IN.Button(1) || stick.magnitude > .1f) mode = 3; position = end; LookAt(see, up);
            }
            else
            {
                positionSmoothing = rotationSmoothing = manualSoft * smoothing; float ms = fovRot * (fieldOfView - 90) / 90 + mouseSensitivity, rs = fovRot * (fieldOfView - 90) / 90 + rotSpeed; var d = Vector3.zero; if (IN.Button(1)) { d.z += IN.Mouse_.x * ms; d.y += IN.Mouse_.y * ms; } if (IN.Key(Key.D)) d.z += rs * dt; if (IN.Key(Key.A)) d.z -= rs * dt; if (IN.Key(Key.S)) d.y += rs * dt; if (IN.Key(Key.W)) d.y -= rs * dt; d.z += stick.x * rs * dt; d.y -= stick.y * rs * dt;
                euler += d; euler.y = Mathf.Clamp(euler.y, -89.9f, 89.9f); dir = -(t.rootTurn * (UE.Turn(euler) * UE.X)); position = t.head + dir * radius; LookAt(t.head, up);
            }
        }
        float far = (at - t.head).magnitude; if (clip) near = Mathf.Max(1, far + nearOffset); S.nearPlane = near; S.effects.focus = dynamicFocus && mode > 1 ? far - 12 : 0; fieldOfView = view;
    }
}

/// anotheraxiom.sideline.luau
public class SidelineCam : SpectatorCamera
{
    Vector3 max = new Vector3(2271, 3300, 1350), min = new Vector3(-2271, -3300, -100); float xOff = 2100, minZ = 300, maxZ = 1115, maxY = 1300, cornerOff = 400, cx0 = 1400, cx1 = 2300, cy0 = 1250, cy1 = 3200, pan0 = 500, pan1 = 1350, pan = 20, maxFov = 85, minFov = 60; const float playerRadius = 1200; bool free; ArenaMatch arena; Transform ball; public ArenaMatch Arena => arena;
    static float Part(float t, float a, float b) => Mathf.Clamp01((t - a) / (b - a)); List<ArenaMatch> Arenas => S.arenas.Where(a => a && a.mode.StartsWith("Driftball")).ToList();
    static Vector3 Centre(ArenaMatch a) => UE.FromUnity(a.transform.position); static Quaternion Facing(ArenaMatch a) => UE.FromXZ(UE.Dir(a.transform.rotation * Vector3.left), UE.Dir(a.transform.rotation * Vector3.up));
    List<Transform> Balls(ArenaMatch a) { var c = Centre(a); var q = Quaternion.Inverse(Facing(a)); return S.balls.Where(b => b && In(q * (UE.FromUnity(b.position) - c))).ToList(); } bool In(Vector3 p) => p.x >= min.x && p.y >= min.y && p.z >= min.z && p.x <= max.x && p.y <= max.y && p.z <= max.z;
    Transform Closest(Vector3 c) => S.balls.Where(b => b).OrderBy(b => (UE.FromUnity(b.position) - c).sqrMagnitude).FirstOrDefault(); public void Choose(ArenaMatch a) { arena = a; var l = Balls(a); waiting = l.Count == 0; ball = waiting ? null : l[0]; } bool waiting; /* the ball comes when the arena wakes up */
    public override void Gui(SpectatorPanel g)
    {
        var all = Arenas; g.Text("Currently Spectating: " + (arena ? arena.Name : "")); g.BeginList("Arena List"); foreach (var a in all) if (g.Selectable(a.Name, a == arena)) Choose(a); g.EndList(); g.NewLine();
        if (g.Button("Select Ball")) { ball = null; waiting = false; } g.SameLine(); if (g.Button("Next Ball") && arena) { var l = Balls(arena); ball = l.Count == 0 ? Closest(Centre(arena)) : l[(l.IndexOf(ball) + 1) % l.Count]; } if (!ball) { g.SameLine(); g.Text("Select a ball to enter sideline view"); } g.NewLine();
        if (!g.Header("Tunings")) return; g.Indent(); g.Text("Smoothing"); positionSmoothing = g.Slider("Position Smoothing", positionSmoothing, 0, 1); rotationSmoothing = g.Slider("Rotation Smoothing", rotationSmoothing, 0, 1); fieldOfViewSmoothing = g.Slider("Field Of View Smoothing", fieldOfViewSmoothing, 0, 1); g.NewLine();
        g.Text("Field of view limits"); maxFov = g.Slider("Max Fov", maxFov, 10, 150); minFov = g.Slider("Min Fov", minFov, 10, 150); g.NewLine(); g.Text("Sideline Zone"); xOff = g.Slider("Sideline depth", xOff, 0, 4000); minZ = g.Slider("Sideline bottom height", minZ, -1000, 2000); maxZ = g.Slider("Sideline top height", maxZ, -1000, 2000); maxY = g.Slider("SidelineWidth", maxY * 2, 0, 5000) / 2; g.NewLine();
        g.Text("Special Corner Adjustment"); cornerOff = g.Slider("Offset Amount", cornerOff, -1000, 3000); cx0 = g.Slider("cornerStartX", cx0, -1000, 6000); cx1 = g.Slider("cornerEndX", cx1, -1000, 6000); cy0 = g.Slider("cornerStartY", cy0, -1000, 6000); cy1 = g.Slider("cornerEndY", cy1, -1000, 6000); g.NewLine();
        g.Text("Pan down on high balls"); pan0 = g.Slider("Min Pan Down Height", pan0, 0, 1500); pan1 = g.Slider("Max Pan Down Height", pan1, 0, 1500); pan = g.Slider("Pan Down Amount in Degrees", pan, 0, 90); g.NewLine(); free = g.Checkbox("Enable freecam", free); g.Unindent();
    }
    public override void Tick(float dt)
    {
        Follow(free ? S.Camera("anotheraxiom.freecam") : null); if (!arena) { var l = Arenas; if (l.Count == 0) return; Choose(l[0]); } var c = Centre(arena); var q = Facing(arena); var up = q * UE.Z; if (waiting) { var l = Balls(arena); if (l.Count > 0) { ball = l[0]; waiting = false; } }
        if (!ball)
        {   // from above, until a ball is picked
            position = c + q * new Vector3(0, 0, 5500); rotation = q * UE.Turn(0, -90, 180); fieldOfView = 70; S.nearPlane = 5500 - max.z; var l = Balls(arena);
            if (S.CastFromMouse(out var h)) { var ray = (h - position).normalized; Transform best = null; float most = Mathf.Cos(5 * Mathf.Deg2Rad); foreach (var b in l) { float k = Vector3.Dot((UE.FromUnity(b.position) - position).normalized, ray); if (k > most) { most = k; best = b; } } if (best && IN.ButtonDown(0)) ball = best; S.Dot(best ? UE.FromUnity(best.position) : h, best ? Color.cyan : Color.white, best ? 80 : 10); } foreach (var b in l) S.Dot(UE.FromUnity(b.position), Color.white, 50); return;
        }
        S.nearPlane = 1; var w = UE.FromUnity(ball.position); if ((w - c).magnitude > 4500) { var n = Closest(c); if (n) { ball = n; w = UE.FromUnity(ball.position); } } var p = Quaternion.Inverse(q) * (w - c);
        float corner = Part(p.x, cx0, cx1) * Mathf.Max(Part(p.y, cy0, cy1), Part(p.y, -cy1, -cy0)); position = c + q * new Vector3(xOff - cornerOff * corner, Mathf.Lerp(-maxY, maxY, Part(p.y, min.y, max.y)), Mathf.Lerp(minZ, maxZ, Part(p.z, min.z, max.z)));
        var close = S.players.Where(s => (s.head - w).magnitude <= playerRadius).ToList(); var off = Vector3.zero; foreach (var s in close) { var d = s.head - w; off += d * (1 - Part(d.magnitude, 0, playerRadius)) / close.Count; } LookAt(w + off / 2, up);
        var e = UE.Euler(rotation); e.y -= Part(p.z, pan0, pan1) * pan; rotation = UE.Turn(e); fieldOfView = Mathf.Lerp(maxFov, minFov, Mathf.Clamp01((w - position).magnitude / 3000));
    }
}

/// aa.stationcam
public class StationCam : SpectatorCamera
{
    [Serializable] class Place { public string name, district; public float[] at, turn; public float fov; } [Serializable] class Places { public Place[] places; } Place[] all = new Place[0]; bool cycle = true, editing; float delay = 10, smoothing, switched;
    public override void Main() { var t = S.stationPlaces; if (t) all = JsonUtility.FromJson<Places>(t.text).places; cycle = Load("autoSwitch", true); delay = Load("autoSwitchDelay", 10f); smoothing = Load("smoothing", 0f); if (all.Length > 0) Set(all[0]); }
    void Set(Place p) { editing = false; Follow(null); position = new Vector3(p.at[0], p.at[1], p.at[2]); rotation = new Quaternion(p.turn[0], p.turn[1], p.turn[2], p.turn[3]).normalized; fieldOfView = p.fov; }
    public void Show(string name) { cycle = false; Set(all.First(p => p.name == name)); } public string[] Names => all.Select(p => p.name).ToArray();
    public override void Gui(SpectatorPanel g)
    {
        if (editing) { if (g.Button("Exit Edit Mode")) { editing = false; Follow(null); } g.NewLine(); if (g.Button("Log Position")) Debug.Log($"{{name= \"New Position\", position= Vec3.new({position.x}, {position.y}, {position.z}), rotation= Quat.new({rotation.x}, {rotation.y}, {rotation.z}, {rotation.w}), fieldOfView= {fieldOfView}}}"); return; }
        cycle = g.Checkbox("Cycle cameras", cycle); if (cycle) { delay = g.Drag("Auto Switch Delay (seconds)", delay, .5f, .1f, 6000); g.Disabled(true); g.Slider("##since", Time.time - switched, 0, delay); g.Disabled(false); } smoothing = g.Slider("Camera Smoothing", smoothing, 0, 1); if (g.Button("Save Config")) { Save("autoSwitch", cycle); Save("autoSwitchDelay", delay); Save("smoothing", smoothing); }
        foreach (var d in new[] { "Club", "Driftball", "Parkour", "Scraprun", "Space" }) { g.NewLine(); g.Text(d); int n = 0; foreach (var p in all) if (p.district == d) { if (n++ % 4 != 0) g.SameLine(); if (g.Button(p.name)) Set(p); } } g.NewLine(); if (g.Button("Edit Mode")) { editing = true; Follow(S.Camera("anotheraxiom.freecam")); }
    }
    public override void Tick(float dt) { if (cycle && Time.time - switched >= delay && all.Length > 1) { switched = Time.time; Set(all[UnityEngine.Random.Range(0, all.Length - 1)]); } positionSmoothing = rotationSmoothing = fieldOfViewSmoothing = smoothing; }
}

/// anotheraxiom.drone.luau
public class DroneCam : SpectatorCamera
{
    Quaternion drone = Quaternion.identity; Vector3 velocity; float pitchOffset = 30, thrust = 3500, rotSpeed = 130; bool collide = true, half;
    public override void Main() => fieldOfView = 100; public override void Begin(Vector3 p, Quaternion q, float f) { position = p; rotation = q; }
    public override void Gui(SpectatorPanel g) { if (g.Header("Controls")) { g.Indent(); g.Text("Throttle and yaw: Left stick\nPitch and roll: Right stick"); g.Unindent(); } g.NewLine(); pitchOffset = g.Slider("Pitch Offset", pitchOffset, 0, 60); thrust = g.Slider("Thrust", thrust, 0, 6000); rotSpeed = g.Slider("Rotation Speed", rotSpeed, 0, 300); fieldOfView = g.Slider("Field of View", fieldOfView, 40, 170); collide = g.Checkbox("Collision Enabled", collide); half = g.Checkbox("Half Precision Thrust", half); g.Tooltip("Start thrust at zero from the middle of the left analog stick Y axis"); }
    public override void Tick(float dt)
    {
        var up = drone * UE.Z; float k = rotSpeed * 1.8f * dt; var next = drone * UE.Turn(IN.Right.x * k, -IN.Right.y * k, IN.Left.x * k); velocity += up * (half ? Mathf.Clamp01(IN.Left.y) : Mathf.Clamp01((IN.Left.y + 1) / 2)) * thrust * dt; velocity *= .998f; velocity -= S.UpDirection(position) * 980 * dt;
        if (collide && velocity.sqrMagnitude > 1e-4f && S.Cast(position, position + velocity.normalized * 100, out _, out var n)) velocity = -(n * Vector3.Dot(velocity, n) / velocity.sqrMagnitude); position += velocity * dt; drone = next; rotation = drone * UE.Turn(0, pitchOffset, 0);
    }
}

/// anotheraxiom.ringspin.luau
public class RingCam : SpectatorCamera
{
    bool rotate = true; float radius = 200, speed = 1, angle, along = 170, view = 90, yaw = 90, pitch;
    public override void Main() { rotate = Load("rotate", true); radius = Load("radius", 200f); speed = Load("rotationSpeed", 1f); along = Load("longitudinalOffset", 170f); view = Load("fieldOfView", 90f); yaw = Load("yaw", 90f); pitch = Load("pitch", 0f); }
    float Field(SpectatorPanel g, string label, float v, float start, float lo, float hi) { if (g.Button("\uf0e2##" + label)) v = start; g.SameLine(); return g.Slider(label, v, lo, hi); }
    public override void Gui(SpectatorPanel g)
    {
        rotate = g.Checkbox("Rotate", rotate); if (rotate) { g.Indent(); speed = Field(g, "Rotation Speed (deg/s)", speed, 1, -90, 90); radius = Field(g, "Radius (m)", radius, 200, 0, 400); g.Tooltip("How far away from the center of rotation the camera is."); along = Field(g, "Longitudinal Offset (m)", along, 170, -1000, 1000); g.Tooltip("Slide the camera along the axis of rotation."); view = Field(g, "Field of View (deg)", view, 90, 1, 179); yaw = Field(g, "Yaw (deg)", yaw, 90, -180, 180); g.Tooltip("Point the camera left or right."); pitch = Field(g, "Pitch (deg)", pitch, 0, -90, 90); g.Tooltip("Point the camera up or down."); g.Unindent(); }
        if (g.Button("Reset All")) { rotate = true; radius = 200; speed = 1; angle = 0; along = 170; view = 90; yaw = 90; pitch = 0; position = Vector3.zero; rotation = Quaternion.identity; } g.SameLine(); if (g.Button("\uf0c7")) { Save("rotate", rotate); Save("radius", radius); Save("rotationSpeed", speed); Save("longitudinalOffset", along); Save("fieldOfView", view); Save("yaw", yaw); Save("pitch", pitch); } g.Tooltip("Save");
    }
    public override void Tick(float dt)
    {
        if (IN.Key(Key.UpArrow)) radius -= 100 * dt; if (IN.Key(Key.DownArrow)) radius += 100 * dt; if (IN.Key(Key.LeftArrow)) along += 100 * dt; if (IN.Key(Key.RightArrow)) along -= 100 * dt; if (IN.KeyDown(Key.PageUp)) speed *= 2; if (IN.KeyDown(Key.PageDown)) speed /= 2; if (!rotate) return;
        float a = angle * Mathf.Deg2Rad; rotation = Between(UE.Z, new Vector3(0, position.y, 0) - position) * UE.Turn(0, pitch, yaw); position = new Vector3(Mathf.Sin(a) * radius * 100, -along * 100, Mathf.Cos(a) * radius * 100); angle += dt * speed; fieldOfView = view;
    }
    /// FQuat::FindBetweenVectors: straight opposite turns about the X axis.
    static Quaternion Between(Vector3 a, Vector3 b) { float n = Mathf.Sqrt(a.sqrMagnitude * b.sqrMagnitude), w = n + Vector3.Dot(a, b); if (n < 1e-6f) return Quaternion.identity; if (w >= 1e-6f * n) { var c = Vector3.Cross(a, b); return new Quaternion(c.x, c.y, c.z, w).normalized; } return Mathf.Abs(a.x) > Mathf.Abs(a.y) ? new Quaternion(-a.z, 0, a.x, 0).normalized : new Quaternion(0, -a.z, a.y, 0).normalized; }
}
