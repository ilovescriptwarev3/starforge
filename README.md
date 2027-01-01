# Starforge

Private. Not for publishing: it contains models, sounds and pictures from Orion Drift.

| Folder | What it is |
|---|---|
| `Station/` | The Unity project (6000.3.27f1, URP). The PC game, the Quest game and the spectator are all built from it |
| `Dashboard/` | The dashboard and its servers, and the MCP server an AI builds levels with. Start it with `Start dashboard.bat` |
| `Levels/` | Levels from the level editor |
| `tools/` | Build scripts, tests and the converters for the game's files |
| Releases | The finished games: `Starforge.apk`, the PC game and the spectator |

**Open it:** clone with [Git LFS](https://git-lfs.com) installed (two files need it), then open `Station/` in Unity. The first time takes long, because Unity makes its `Library` again. To see every district: menu Station > Open every district for editing.

**Not in here:** `Dashboard/link.json` (the dashboard's key; it makes a new one by itself) and `Dashboard/data` (players, roles, bans), Unity's `Library`, and `raw/`, the files taken out of the original game, which only the converters in `tools/` need. The scripts expect the project at `F:/ODMapKit`.

---

# Notes from the building of it

# Orion Drift map kit (private: just you and friends, don't publish)

Source: Early-ZDrift-District-Update (CL 68365, not encrypted). Characters and cosmetics are left out.

- `ODMap/` - Unity 6000.3.27f1 (URP) project. Pieces are in `Assets/Starforge/Models`; build in `Assets/MyMap.unity`.
- `raw/` - original .glb meshes, .png textures and `materials.json` (use these for Blender).
- `tools/` - ODRip (exporter), resolve.py (materials -> kit.json), tofbx.py (glb -> FBX), od_blender.py (Blender materials).

UV0 = panel texture, UV1 = lightmap, UV2 = colour palette. Colour variants are separate models (suffix like _CG1, _CB, _CP2).
Animated effect materials (holograms, force fields, water) are flat stand-ins.
Rebuild materials: Unity menu Starforge > Rebuild materials (overwrites edits to kit materials; duplicate one before changing it).

## Lighting
Unity menu Starforge > Lighting > pick a season. It changes only the open scene's sun, sky, reflections and ambient light (Ctrl+Z does not undo the sky; just pick another season).
Values come from the game's lighting levels (`raw/lighting/*.json`) through `tools/lighting.py`. The game leaves its own fog and colour grading off, so none is added.
The March 26 sky uses the game's clean capture (512 px per side) because the sharp version is stored with visible grain. "Blue nebula" pairs an older skybox with the default level's sun.
Baked lightmaps are not included: they only fit the original levels.

## Movement
`Assets/Starforge/Movement`: ChallengeDrift's movement (used with its author's permission), translated from its Android library to C#. `DriftCore.cs` is generated, so tune the settings on the `DriftPlayer` object instead (centimetres, seconds, degrees).
- Controls: grip = grab, A / X = thruster on that hand, B / Y = brake, right stick = turn. No headset: WASD, Q/E, hold right mouse button to look, Shift = faster.
- The player starts where the `DriftPlayer` object stands, facing its blue arrow. New scene: menu Starforge > Add VR player to this scene.
- Everything with a collider is solid. Add `DriftSurface` to a piece for Ice, FullGrip, Climbable or Ignore. Pieces with "GrabBar" in the name are climbable by themselves.
- Collision is read once at start: call `DriftPlayer.RebuildWorld()` after changing the map in play. Moving platforms are not supported.
- Checked against the original library in an emulator: identical positions and speeds (`friend_apk/test`, `friend_apk/scripts/Oracle.java`).
- `friend_apk/trans.py` regenerates `DriftCore.cs`.

## Station (separate Unity project: `Station/`)
The full-quality station rebuilt from the game's own level data. Open `Assets/Station/Station.unity` and press Play, or use the menu Station > Open every district for editing.
- `Station loader` object: Start At (district), Load Everything (off = only nearby districts at full quality, far copies for the rest), Baked Brightness.
- One scene per district in `Assets/Station/Scenes`. Real close-up geometry comes from the game's `Simplygon/Standins`; `HLOD` files are the far copies.
- Indoor areas use the game's baked light. Outdoor districts use the Summer 26 sun and a neutral ambient, because their baked light IDs are not matched yet.
- Ring gravity: `Ring gravity` object (from the game's values; its near edge is extended to 40 m so the transit platforms have weight).
- Rebuild: tools/ODLevel -> tools/station.py -> StationBuilder.RelightAll / Refresh. Material rules: tools/kitmat.py with raw/switches.json (the game's own switches).
- Not there: cosmetics, moving trams/lifts, working doors/boards/shops, animated effects.

## Level Editor (1-1-27)
The UI of level editor does need a bit of work, but it should be fine until release. 
- We can get an idea of what the UI should look like from a YouTube video `https://www.youtube.com/watch?v=elGJHxG0Jjc&t=1542s` or simply search `Orion Drift Level Editor` on YouTube and you can find some references to what the UI should look like.

## Station status (2026-12-27): built and checked
- All 9 districts load, collision 2,742,764 triangles builds in ~12 s, player lands at every start (Central is zero-g). Pictures: `station_check.png`, `pictures/`.
- Far copies use the game's own baked pictures: `tools/ODHlod` -> `raw/hlod/hlod.json` + PNGs; `station.py` matches them by slot name.
- `DriftSim.Reserve` allocates the triangle list once (growing it ran out of memory). Movement maths unchanged; old files in `raw/Drift*_before.cs`.
- Club starts at `CLB_LowerLevel_01`; most RockClimbing spawns are in the air.
- Run Unity steps with `CAP_GB=7 STALL=150 python tools/unity_safe.py <method> <log> [quit]` (no `quit` for StationDebug.Play). Quick update: StationBuilder.MaterialsOnly, then StationDebug.Drop / Play, StationBuilder.CheckLight.
- Left: 5 slots without material, some outdoor props without baked light. Not tested: headset, Quest build, distance loading.
- Next: port new materials/shaders/Reserve to ODMap; doors, trams/lifts, boards, shops, boost pads; Drifter body; multiplayer.

## Gameplay (2026-12-27, evening)
- `tools/ids.py` (unique piece ids, blueprint parent chains) -> `tools/hidden.py` (arena invisible walls -> raw/extra.json) -> `tools/station.py` -> `tools/game.py` (Station/Data/game.json: 57 boost pads, 26 tanks, 3 launch pads, 6 doors, 16 arenas) -> Unity `StationBuilder.Update` (`Fresh` = drop user edits).
- Blueprints dumped with bytecode by `tools/ODBp` into raw/bp; read them with `python tools/bpview.py <BP> props|code [filter]`.
- Scripts: Station/Assets/Station/Scripts/Game (StationPiece, StationGame, StationPad, StationDoor, DriftBall, ArenaMatch, StationText). Match = port of driftballcomp gamemode.luau; ball bounce = UPropMovementComponent bounce mode 3 from D:/A2Project.
- User edits survive rebuilds (moved/deleted/copied/added); scene backups go to F:/ODMapKit/backups.
- Tests: StationTests.Play (no `quit`), .Edits, .Pictures. All passed: 56/56 pads, 26/26 tanks, 3/3 launch pads, doors, 0 of 24 balls escape in each arena kind, whole matches.
- The game's own Driftball level has all its boost pickups switched off, so none are placed.
- Not from the game: ball hit bounce 0.55, team gate radius, powered doors open without their puzzle, thrust x0.325 when empty outside arenas.
- To do: Scraprun, trams/lifts/quick travel, ZDrift boosts (2.5 m/s, max 13), boards/shops, splitting merged pads, movement check, other hidden walls outside the arenas.

## Real scoreboards and arena parts (2026-12-27, night)
- User wants only what the real game has (no stand-ins). Floating score text removed.
- `tools/arenaparts.py` (called by hidden.py) places monitors, ball, "place ball" sign, shield doors, midfield walls from the level files; 17 arenas now (ZDT_Slot_01 added, uses the zdrift_a2level layout - a guess).
- `StationBoard.cs` rebuilds WBP_TKB_ActiveScoreboard / PregameBoard / EmptyArena / Sideboard from `tools/widget.py <WBP>`; font MagistralBold.otf, logos raw/ui/logos (BC7, 20 x 1024 at byte 468 of T_2DArray_TeamLogos; R = shape). Clock mm:ss.hh.
- Match starts when the ball enters the SM_PlaceBallSign box (Prefab_BP_CylinderPrimitive_Trigger). Shield doors set the team, the box behind them clears it. Door lights = colour of the team the door gives.
- Tests: StationTests.Play / Boards / Pictures / Edits, all pass.
- Still not the game's: hand-hit bounce 0.55, ZDrift ball model (default HeartBall, scale 2), powered doors open without power, player name missing on the goal line.
- To do: half courts (3), training rooms (6), goal celebration (BP_VFX_TackleBallGoal01a), sounds, ZDrift boosts, Scraprun, trams, shops, multiplayer.

## Arenas finished except sounds (2026-12-27, late)
- Training rooms (6): `TrainingRoom.cs` = BP_TackleballTraining (45 shot targets, speeds, waits, texts, high scores kept only while playing). Press the kiosk buttons by hand; without a headset look at a button and left-click.
- Goal celebration: `GoalShow.cs` + `GoalShow.shader` (9 x 9 film, arrows), in the 7 Driftball arenas like the level files say. ZDrift boosts: 4 per arena, +2.5 m/s, max 13.
- Half courts have no game mode in the files; only their invisible bounce wall was missing (added). Same for training rooms.
- Blueprint offsets: always go through ids.tree (parent chain).
- StationTests.Play needs CAP_GB >= 5.6. StationTests.Rooms = pictures/rooms.png.
- Sounds: 332 .wem in raw/audio/wem (names in raw/audio/media.txt, events raw/audio/Play_*.json). All Wwise Vorbis (0xFFFF); need vgmstream-cli to turn into wav. Download needs the user's OK.

## Real shaders, hits, sounds (2026-12-27, night 2)
- Exact material maths: `tools/shaders.py find` -> ODShader (reads Oodle groups) -> `shaders.py split` -> `tools/dxmat.py <material> [v]` prints the game's own shader. Texture names of parameterless materials: read the .uasset name table. ~100 kit materials still use my approximations (list: materials with no picture); port them with this.
- PlaceBall ring: prefab parent box scale 3.2 -> 3.8 m wide (always use ids.tree). Shader Station/PlaceBall.
- Arena door lights are a player counter: mask via UV2 (`Use UV.C for Emissive Mask`), offset players x 0.2 / team size, texture must CLAMP. Dark when empty. Check TextureAddress in raw/bp when a glow bleeds.
- Ball hits = ABallSimManager::SolveContact (paddle box 21 x 12 cm, C_PropHitHandSpeedRestitutionCurve, max 18 m/s). Only ZDrift's ball can be held.
- Sounds: vgmstream in tools/vgmstream; `tools/bank.py` decodes Wwise banks (layers, dB, cents, delay, switches by FNV1 name); `tools/sounds.py` -> Data/sounds.json + 1002 ogg (74 MB, CompressedInMemory).
- ChallengeDrift movement = real defaults for 42 of 48 comparable settings (D:/A2Project A2ConfigSchema.cpp); others are gravity, brake, unused speed decay.
- Guess left: announcer for 4v4, soccer and ZDrift arenas (uses CrankshaftAndSpark).

## Materials from the game's own shaders (tools/gamemat.py)
169 materials (signs, holograms, door screens, crystals, handrail lights, monitors, graffiti, thrusters...) run the game's compiled shaders, translated instruction by instruction to URP.
- `raw/shader/targets.json` lists them; `gamemat.py` (about 70 s) writes `Assets/Starforge/Shaders/Game/*.shader`, `Textures/Game`, `Data/gamemats.json` and `Data/pics`; `GameMats.Use` puts them in the scenes during `StationBuilder.MaterialsOnly`. `GameMats.Check` compiles all and updates values without a rebuild.
- Helpers: `dxport.py` (translator), `uniform.py` (values), `reftex.py` (picture order), `ucas.py` + `ODShader` (pictures too big for CUE4Parse).
- `StationTests.MaterialsSheet` then `python tools/sheet.py` = labelled close-ups in `pictures/materials_N.png`.
- Shared Lit code is `GameLit.hlsl`: colour and glow are the game's, light is the baked light.
- Reflection cubes stay uncompressed: Unity's BC6H turned March26 green. The URP depth texture is on (midfield wall, light cards).
- Arena camera monitors are black: in the game they show live cameras, not a picture.
- StationTests.Play now needs CAP_GB of about 6.1 (5.6 runs out).
- Soccer: 0 of 400 full-speed throws leave. The 1 in 24 seen once before never came back; no cause was found.

## Second materials pass (all 439) and fixes from the user's screenshots
- Every kit material with a game shader now goes through `gamemat.py` (439 materials, 162 shaders, ~45 s, 4 processes). New ones: `tools/targets.py`, `tools/pull.sh`, `tools/gamemat.py`, then `StationBuilder.UpdateLit`. The old kit rules only still serve plain colours, the particle materials and the far copies.
- T_2DArray_TeamLogos pixels start at byte 496. Older offsets (468, 500) gave brown/black logos; the default IAA logo is BLUE. (The old "byte 468, R = shape" note is wrong.)
- Vertex shader choice matters: use the version with ATTRIBUTE 0-4 and 13 only; the skinned one has its coordinates in 5 and 6. UB.zw = the mesh's fourth coordinates (uv4), exported only for materials in FOUR (station.py).
- Baked light: mesh default LightMapCoordinateIndex is 0 (raw/meshinfo, UV0LIGHT). Props whose light coordinates are one point (shop robots) need their whole patch unpacked (StationBuilder.OnePoint). New pieces need their light .exr deleted and redone (UpdateLit).
- `Prime_Tram` (44 transit rings, grey tram) is an old level the main map never loads: skipped in station.py. The user confirmed the rings are old.
- Shop = SHP_Fracture2026 (the FRACTURE walls are real event art). Plain robots, bottles, food and speakers are in (PROPS in station.py); outfits and paint jobs on sale are left out.
- Batch Unity runs with -force-d3d11 (D3D12 crashed once). Close the user's Unity first: batch needs the project and the memory.
- Still odd: the 75 head stands (SM_A2RobotD_Mannequin_EyeDisplay) are mostly black; their look comes from per-player data.

## Kiosks, boards and quest beacons (2026-12-27)
- `Scripts/Kiosk`: KioskPart (Unreal-style menu layout on uGUI), KioskScreen (builds only while you are near; fingertip or mouse), KioskPages (what each menu does), QuestBeacon, QuestLog (progress and times in PlayerPrefs, this PC only), StationLabel, KioskBook.asset (menus, quests, pictures, fonts).
- Data: `tools/ui.py` -> Kiosk/ui.json, `tools/kiosks.py` -> Data/kiosks.json, `tools/timedquests.py` -> Data/quests.json + raw/quest_parts.json (read by station.py). Placed by `Editor/StationKiosks.cs`: 177 screens, 53 labels, 14 beacons.
- World text: em = WorldSize / 1.2. Cached private classes on MonoBehaviours/ScriptableObjects need [NonSerialized], or Unity returns them as empty objects after a reload.
- Tests: `bash tools/kiosktest.sh` (KITK_PLACES=TackleBall for one district; pictures in pictures/kiosk), `bash tools/fullcheck.sh` = everything. Loading all districts plus the kiosk test needs over 6.5 GB, so it goes district by district.
- Not in this build, left out on purpose: Heartball pedestal (so New Robot stops at 6 of 7), the listed parkour/bouldering task beacons, names and medal times of 7 Parkour + 2 Club chip quests (shown as "Collection Quest N"), promo board pictures (from the web), friends, station list. Golf is not built. Music, NPC, VOIP and GAIA sliders only save. Party button does nothing (needs multiplayer).
- The name on boards is `playerName` on the "Station game" object.
- Admin tab (Settings kiosk): real WBP_PlayerAdmin with mute / ban / kick screens, lists only you, Confirm does nothing until multiplayer. Reward (paid cosmetics) left out. Make it host-only with multiplayer.

## Ares and the spawn shuttle (scouted 2026-12-27, built the same day, see below)
- Shuttle = `A2/Content/A2/Maps/PlayerStart/PlayerStart_P`: 275 pieces, 111 meshes (74 new), 196k triangles, light found for 193 of 275. Ares = `Station_Ares/Station_Ares_4v4_01_P` (ring sections, 4v4 arenas, plaza, Xpress shop): 453 pieces, 99 meshes (54 new), 317k triangles, 3 spawn points. `_02_P` still crashes the reader.
- Reader: `tools/ODLevel/bin/out2/ODLevel.dll ... nolight nonanite` (Nanite decoding corrupts memory on the Ares). Output in raw/maps. The Ares' baked light still has to be read in small batches. Needs Unity closed.
- SM_StandInMeshActor names repeat per level: always key meshes by full path.

## Startup, shuttle and Ares (2026-12-27)
- The flow is `Scripts/Maps/GameFlow.cs` ("Game flow" object, `begin` picks what Play starts with): Entry (BP_EntryPawn's real lines and waits) -> Shuttle -> Orion / Ares / Ares2 through the browser kiosks; fade 0.5 s each way as in UA2TransitionSubsystem. Sign-in and the terms screen are skipped.
- Maps come from `tools/ODLevel` (bin/out2) -> raw/maps -> `tools/maps.py`, shared by station.py, game.py, kiosks.py, hidden.py (`hidden.py maps` -> extra_maps.json). `tools/maprip.py` exports missing models to raw/mp. PlayerStart_LD is not loaded by the game: left out.
- The cooked Ares lost the plaza levels' offset: Unreal Y -6000 (spine gap, spawn points and robots' stop agree). Ares2 uses BP_Ethan slots = level file driftballtestmode, not driftballcomp.
- **run_safe.py bug, fixed:** it lacked CREATE_BREAKAWAY_FROM_JOB, so every CUE4Parse tool ran under a 100 MB cap. All the old "OutOfMemory / stack overflow / internal CLR error" trouble came from that. The real cap still holds.
- After adding materials whose shader reads UB.zw, run station.py AGAIN and delete those models' files in Assets/Station/Meshes, or decals land in wrong places (missing fourth coordinates).
- The user wants the shuttle corridor plain: MI_TKB_Trim_Mech_03_CSMD is in KEEP in targets.py. When a look changes, compare with the earlier picture; new grime or patches are a bug, not "detail". `StationTests.MapMaterials` makes the side-by-side pictures.
- MI_TowBot_1a's pictures are set by hand in gamemat.py. Tow robots: AA2TowBot numbers (accelerate 2 m/s2, top 80 m/s), nodes from Ares_NodeNet.
- Tests: `tools/gametest.sh` (whole game from launch), `StationTests.GameFromEditor` (with every district open), `tools/finish_maps.sh` (waits for memory, then everything).
- Not there: GAIA's other lines, PlayerGrabsOn voice (bank not decoded), shuttle poster pictures from the web, redemption terminal and shops, Roboto font (Unity's own instead), battery/socket door with 4 sockets in Orion (SmallRoom_Door).
