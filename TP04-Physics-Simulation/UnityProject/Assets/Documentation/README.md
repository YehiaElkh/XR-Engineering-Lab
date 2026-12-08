# TP4 — Manipulation d'Objets et Simulation Physique (Unity 6 / 6.3)

> **Honest status.** All code was written without access to a Unity Editor, so it has **not been compiled or run**.
> Nothing in this README is a measured result. Section 7 lists exactly what you must verify in Unity.
> All performance numbers come from *your* runs (HUD / CSV), never from this document.

---
## 1. Quick start (5 minutes)
1. Create a Unity 6 / 6.3 project (3D URP or 3D Built-in both work).
2. Copy the folder `Assets/` of this archive into your project's `Assets/`.
3. Wait for compilation. Menu **TP4 → Build Main Scene**. It creates materials, physics materials, 8 piece prefabs, the whole hierarchy, configures the joints, and saves `Assets/Scenes/TP4_MainScene.unity`.
4. Press **Play**.
5. If you get *InvalidOperationException … Input System* or missing `UnityEngine.InputSystem`: see §8 (Input).

Controls: **left drag** = grab/move/drop pieces, push the door, pull the lever · **wheel while carrying** = height · **right drag** = orbit · **wheel** = zoom · **O** door motor · **R** reset pieces · **F3** physics timing ON/OFF · **1/2** focus workstation / test cell · **H** HUD · **Esc** cancel experiment.

## 2. Project presentation
**Objective:** an interactive mechanical workstation (sorting station) to (1) build a metric scene, (2) pick objects with Raycast, (3) simulate a door (Hinge Joint) and a lever (Configurable Joint), (4) study collisions/forces/materials and how load and collision precision affect FPS and physics time.

```
Assets/
 ├ Scripts/Interaction  InputCompat, ObjectGrabber, ObjectInteraction, CameraOrbit
 ├ Scripts/Mechanics    DoorController, LeverController, ConveyorBelt
 ├ Scripts/Physics      PerformanceMonitor, PhysicsExperimentManager, CollisionCounter, ProceduralMeshes
 ├ Scripts/UI           InteractionUI
 ├ Editor               TP4SceneBuilder   (menu TP4 > Build Main Scene)
 ├ Scenes / Materials / Prefabs / Models / Documentation
```
**Scene (metres, Y up, table & belt surface at y = 0.85):** floor 26×14 · work table 1.6×0.8 (x −2.2…−0.6) · conveyor 2.4 m (x −0.6…1.8) with rails · sorting bin at the belt end · partition wall with a 1 m door opening · door (hinge at x −0.98, z 1.2) · control stand + lever at (0.4, 0.9, −0.7) · 8 pieces (steel block, aluminium block, shaft, ball bearing, plate, gear, rubber block, slippery puck) · **TestCell** arena at x = 7 (3×3 m, walls 1.5 m) for experiments · main camera, directional light, `_Managers`.

**Gameplay chain:** lever tilted right → `LeverController.Value` > 0 → `ConveyorBelt` accelerates pieces on it (lamp turns green) → pieces fall into the bin.

## 3. Technical explanations
Format per concept: **Definition · Role here · Key Inspector parameters · Example · Common mistakes.**

1. **GameObject & Transform** — GameObject = container of components; Transform = position/rotation/scale + parent hierarchy. *Here:* clean hierarchy (`TP4_Workstation/…`); the Door and Lever roots sit exactly on their pivot with scale 1. *Params:* Position, Rotation, Scale (metres). *Example:* panel = child of Door, offset 0.48 m so the hinge is at the edge. *Mistakes:* non-uniform scale on a Rigidbody/joint parent (scales anchors and colliders unexpectedly); moving a Rigidbody via `transform.position` every frame.
2. **Rigidbody** — makes an object obey the physics engine. *Here:* pieces, door, lever are dynamic; control stand is kinematic. *Params:* Mass, Linear/Angular Damping (Unity 6 names), Use Gravity, Is Kinematic, Interpolation, Collision Detection, Constraints. *Example:* door mass 12 kg, angular damping 1.5. *Mistakes:* mass ratios >100:1 between linked bodies (unstable); forgetting that `Rigidbody.velocity` is `linearVelocity` in Unity 6.
3. **Collider** — shape used for contacts. *Params:* Is Trigger, Material, Center/Size. Primitive (Box/Sphere/Capsule), Mesh (convex or not). *Mistakes:* Mesh Collider non-convex on a dynamic Rigidbody (not allowed); trigger colliders give no physical response. Unity's Cylinder primitive has a **Capsule** collider (rounded ends) — a documented approximation here.
4. **Physics.Raycast** — casts a ray and returns the first collider hit. *Here:* `cam.ScreenPointToRay(mouse)` then `Physics.Raycast(ray, out hit, maxDistance, mask, QueryTriggerInteraction.Ignore)`. *Mistakes:* ray without a layer mask hitting your own colliders; using it in `FixedUpdate` for UI hover.
5. **RaycastHit** — hit result: `point`, `normal`, `distance`, `collider`, `rigidbody`. *Here:* `point` becomes the grab point (stored in the body's local space); `collider.GetComponentInParent<ObjectInteraction>()` finds the pickable root.
6. **Drag & Drop** — grab → follow cursor → release. *Here:* two strategies (see `ObjectGrabber`). Free pieces: set velocity toward a target on a horizontal plane (collision-safe, Continuous Dynamic, rotation cancelled, gravity off, speed clamps). Door/lever: mass-scaled spring-damper force at the grab point on a camera-facing plane; the joint constrains the motion. *Mistakes:* teleporting with `transform.position` (tunnelling, no collisions), huge forces (explosions).
7. **Hinge Joint** — one rotational degree of freedom (a door hinge). *Params:* Connected Body (None = world), Anchor, Axis, Use Spring, Use Motor, **Use Limits (Min/Max)**, Bounciness. *Mistakes:* anchor not on the real hinge line; wrong axis sign.
8. **Configurable Joint** — every axis individually Locked/Limited/Free + drives. *Params:* X/Y/Z Motion, Angular X/Y/Z Motion, Low/High Angular X Limit, Angular X Drive (Spring, Damper, Max Force), Axis/Secondary Axis, Target Rotation. *Mistakes:* secondary axis not perpendicular to axis; leaving a motion Free by accident.
9. **Anchor & Axis** — Anchor = pivot point in the object's local space; Axis = rotation direction in local space. Because both are *local and scaled by lossy scale*, this project puts the object origin on the pivot with scale 1 → Anchor = (0,0,0).
10. **Joint limits** — Hinge: Min/Max degrees. Configurable: Low/High Angular X Limit (−35…+35°). Keep limits ≥ a few degrees wide and avoid bounciness for mechanical parts.
11. **Physics Materials** (`PhysicsMaterial` in Unity 6; formerly `PhysicMaterial`) — Dynamic/Static Friction, Bounciness, Friction/Bounce Combine. *Here:* Steel (0.4/0.5/0.1), Rubber (0.9/1.0/0.6), Belt (0.8/0.9/0, Maximum combine), Slippery (0.05/0.08, Minimum combine), Floor. *Mistake:* ignoring the Combine rule (the pair decides the result).
12. **Collision detection** — Rigidbody **Collision Detection** modes: **Discrete** (test at each step; fast bodies can tunnel), **Continuous** (sweeps against static colliders), **Continuous Dynamic** (against static and dynamic; most expensive), **Continuous Speculative** (speculative contacts, works on kinematic too, cheaper, can create "ghost" contacts). *Here:* pieces use Continuous Speculative; held pieces switch to Continuous Dynamic; Experiment C compares the four.
13. **Broad phase** — cheap elimination of pairs whose bounding volumes (AABBs) cannot touch. Cost grows with the number of bodies. *Unity side:* handled inside PhysX; the only related user setting is **Project Settings → Physics → Broadphase Type** (check the exact options in your Editor version). There is no "Broad Phase" checkbox on components.
14. **Narrow phase** — for the surviving pairs, compute exact contact (points, normals, depth) between the *collider shapes*. Cost depends on shape type/complexity: sphere/box ≪ convex mesh ≪ big non-convex mesh.
15. **Exact collision testing** — the course's most precise level: geometric test at the detail of the real geometry (e.g. triangle level). In Unity this corresponds to *what shape you give the collider* (Mesh Collider with detailed mesh), not to a switch. Distinguish **theory** (Broad → Narrow → Exact) from **Unity configuration** (collider type, convex, cooking options, Collision Detection mode, Broadphase Type).
16. **FixedUpdate vs Update** — `Update` = once per rendered frame (variable rate): input, UI, hover. `FixedUpdate` = fixed step (default 0.02 s, `Time.fixedDeltaTime`): forces, velocities, joint reading. *Mistake:* applying forces in `Update`.
17. **Unity Physics Engine** — 3D physics = NVIDIA PhysX: broad phase → narrow phase → solver (contacts + joints) → integration, in fixed steps. Physics Debugger: *Window → Analysis → Physics Debugger*.
18. **FPS & physics performance** — FPS = 1 / frame time. If physics step time approaches `fixedDeltaTime`, Unity runs several steps per frame ("spiral of death"). Watch both frame ms and physics ms.
19. **Stats & Profiler** — *Game view → Stats*: FPS, CPU main, batches. *Window → Analysis → Profiler → Physics module*: simulation time, contacts, active bodies. Profile in a **Development Build** for trustworthy numbers (the Editor adds overhead). Use the Profiler to validate the in-game HUD.

## 4. Scripts
| Script | Responsibility | Key members | Talks to | Modify |
|---|---|---|---|---|
| `InputCompat` | works with legacy/new/both input | `PointerPosition`, `PrimaryDown/Held`, `ScrollSign`, `KeyDown(HotKey)` | all scripts | add a `HotKey` + 2 branches |
| `ObjectInteraction` | marks pickable rigidbody; highlight; reset | `DragMode`, `SetVisualState`, `ResetToStart`, `All` | Grabber, Monitor | tint colours, `fallResetHeight` |
| `ObjectGrabber` | Raycast hover/grab/drag/drop | `followGain`, `maxHoldSpeed`, `maxThrowSpeed`, `articulatedSpring/Damper/MaxAcceleration` | ObjectInteraction, UI | softer/stiffer feel |
| `CameraOrbit` | orbit/zoom/focus | `yaw`, `pitch`, `distance` | Grabber (no zoom while carrying) | speeds, limits |
| `DoorController` | hinge config, motor open/close, angle | `ApplyJointConfiguration`, `ToggleDoor`, `Angle`, `invertMotor` | HingeJoint, UI | limits, speed |
| `LeverController` | configurable-joint config, angle→`Value` | `maxAngle`, `damper`, `returnSpring`, `deadZone`, `invert` | ConveyorBelt, UI | spring-return lever |
| `ConveyorBelt` | moves bodies in contact | `maxSpeed`, `grip`, `direction` | Lever | speed, direction |
| `PerformanceMonitor` | FPS, frame ms, physics ms (manual `Physics.Simulate` in a Stopwatch), CPU, bodies, collisions, sampling | `SetPhysicsTiming`, `StartSampling/StopSampling` | Manager, UI | add metrics |
| `PhysicsExperimentManager` | experiments A/B/C, results, CSV | `objectCounts`, `geometryObjectCount`, `projectileSpeed`, `disableSleeping` | Monitor, UI | counts, durations |
| `CollisionCounter` | registers body, counts collision events | — | Monitor | — |
| `ProceduralMeshes` | gear, terrain, default material | `Gear`, `Terrain` | Manager, Builder | teeth, resolution |
| `InteractionUI` | HUD + buttons (IMGUI) | — | all | layout |
| `TP4SceneBuilder` (Editor) | builds everything | `Build()` | — | dimensions, materials |

## 5. Inspector configuration (as generated)
**Door** (`Door` root, position (−0.98, 0, 1.2), scale 1): Rigidbody mass 12, Linear Damping 0.05, Angular Damping 1.5, Interpolate, Discrete. Child `Panel` BoxCollider scale (0.96, 1.96, 0.04). **Hinge Joint:** Connected Body *None* (fixed to world/wall), Anchor (0,0,0), **Axis (0,−1,0)**, Use Limits ✔ **Min 0 / Max 110**, Bounciness 0, Use Spring ✘, Use Motor ✘ (script toggles it), Enable Collision ✘. *Why:* the root origin is the hinge line; panel width extends along +X, so rotating about −Y swings it toward +Z, away from the table. Damping gives a heavy-door feel. **If it opens the wrong way:** set Axis (0,1,0) and limits −110…0 (and tick `invertMotor` if the motor runs backward).

**Lever** (`Lever` root at the pivot (0.4, 0.9, −0.7)): Rigidbody mass 0.4, **Use Gravity ✘** (models pivot friction so it stays where left; with gravity a top-heavy lever would fall to a limit), Angular Damping 2. Children `Rod` (capsule) and `Knob` (sphere). **Configurable Joint:** Connected Body = ControlStand (kinematic), Anchor (0,0,0), **Axis (0,0,1)**, Secondary Axis (0,1,0), **X/Y/Z Motion Locked**, **Angular X Motion Limited** (Low −35, High +35), **Angular Y/Z Locked**, Rotation Drive Mode *X and YZ*, Angular X Drive: Spring 0, Damper 4, Max Force 100, Target Rotation identity, Enable Collision ✘. *Why:* it can only tilt about Z (left/right along the conveyor), within ±35°. Set `returnSpring` > 0 for a spring-return lever.

**Pieces:** Rigidbody (mass 0.2–2 kg), Interpolate, Continuous Speculative; colliders: Box / Capsule (shaft, puck) / Sphere / convex Mesh (gear); physics materials per §3.11.

## 6. Experiments (Part 4)
**Setup for all:** build a **Development Build** or at least close other windows; keep the Game view size constant; run each experiment **3 times** and average. In the Editor, also open *Stats* and *Profiler → Physics* and compare with the HUD. HUD physics time needs **F3** (experiments enable it automatically; it switches the engine to `SimulationMode.Script` and times `Physics.Simulate`, which includes broad+narrow phase, solver and collision callbacks). Rigidbody interpolation is not applied while in this mode (cosmetic only).
Bodies are made non-sleeping (`disableSleeping`) so the solver works during the whole sample; set it to *false* to see the effect of sleeping.
Buttons: right panel → **A / B / C**, then **Export CSV** (`<project>/TP4_Results/` in Editor, `persistentDataPath` in builds). Press **2** to view the TestCell.

**A — Object quantity.** *Objective:* relation between body count and cost. *Config:* 5/20/50/100 boxes & spheres, primitive colliders, Discrete, 0.5 s warm-up + 4 s sample. *Expect to study:* physics ms and collision events/s vs N; broad phase pair growth.
**B — Collider geometry.** *Objective:* effect of collision shape precision. *Variants (60 gears):* Primitive Box · Compound (3 boxes) · Convex Mesh low (12 teeth) · Convex Mesh high (96 teeth) · Box colliders on a dense **non-convex static** Mesh terrain (~29 k triangles). Non-convex Mesh Colliders are not allowed on dynamic Rigidbodies, so they are tested as static. Rough theory: primitives cheapest; compound = several cheap shapes; convex mesh costs grows with hull size; large non-convex mesh adds mid-phase/triangle tests. *Verify this with your numbers; do not assume it.*
**C — Collision detection modes.** *Objective:* tunnelling vs cost. 20 small spheres at 60 m/s (≈1.2 m per fixed step) vs a 2 cm static wall and a 2 cm position-frozen dynamic plate, for Discrete / Continuous / Continuous Dynamic / Continuous Speculative. The result notes show tunnelled counts per target. Rows also contain physics ms.

**Results table to fill (your measured values):**
| Exp | Variant | Avg FPS | Avg physics ms | Max physics ms | Collisions/s | Notes |
|---|---|---|---|---|---|---|
| A | 5 | | | | | |
| A | 20 | | | | | |
| A | 50 | | | | | |
| A | 100 | | | | | |
| B | Primitive Box | | | | | |
| B | Compound | | | | | |
| B | Convex low | | | | | |
| B | Convex high | | | | | |
| B | Box on mesh terrain | | | | | |
| C | Discrete / Continuous / Cont. Dynamic / Cont. Speculative | | | | | tunnelled? |

**Comparison methodology:** same machine, same resolution, 3 runs each, report mean ± spread; compare *physics ms* first (FPS is capped by vsync/rendering); check against Profiler; change one variable at a time; discard the first run after a domain reload (shader/collider cooking warm-up). Discuss: growth law (linear? super-linear?), which stage (broad/narrow/exact) your change affected, and what the CSV *cannot* tell (e.g. GPU cost).

## 7. Validation checklist
**Not verified (no Editor available) — please tick yourself:**
- [ ] All scripts compile with no errors (check Console; fix names if your Unity 6 build differs).
- [ ] *TP4 → Build Main Scene* runs without errors and saves the scene.
- [ ] Hierarchy contains Floor, WorkTable, Conveyor, SortingBin, DoorAssembly, ControlPanel, 8 Pieces, TestCell, camera, light, `_Managers`.
- [ ] Hovering a piece tints it yellow; clicking grabs it (cyan); dragging moves it; releasing drops it; it never goes below the floor or through the table.
- [ ] Wheel while carrying raises/lowers; right-drag orbits.
- [ ] Door: open by mouse and by **O**; stops at 0° and ~110°; opens away from the table (else apply the fix in §5).
- [ ] Lever: drags only left/right, stops at ±35°; belt runs, lamp changes colour; pieces fall into the bin.
- [ ] Collisions between pieces visible; rubber bounces, puck slides.
- [ ] HUD shows FPS, selected object, bodies, experiment status; F3 shows physics ms.
- [ ] Experiments A, B, C finish; results appear; CSV file is created.
- [ ] Profiler/Stats numbers roughly agree with the HUD.

**Known limitations:** IMGUI allocates a little per frame (acceptable for a lab HUD); `FrameTimingManager` CPU value may stay "n/a" unless Frame Timing Stats is enabled in Player Settings; manual stepping disables interpolation; collision-event counting uses a script callback on each body (same cost in every variant); Cylinder primitives use capsule colliders; Experiment C outcome depends on your PhysX version and fixed timestep — report what you observe.

## 8. Troubleshooting
- **Input:** `InputCompat` uses the legacy manager if enabled, else the Input System. If neither compiles in your project, set *Player → Active Input Handling* to *Both* and install `com.unity.inputsystem`.
- **Pink materials:** the builder picks URP Lit when a URP asset is active, else Standard.
- **Door opens wrong way / motor reversed:** §5.
- **Lever drifts:** keep Use Gravity off, raise Damper.
- **`PhysicsMaterial` not found:** you are on Unity < 6; rename to `PhysicMaterial`, `linearVelocity`→`velocity`, `angularDamping`→`angularDrag`, `linearDamping`→`drag`, `PhysicsMaterialCombine`→`PhysicMaterialCombine`.
