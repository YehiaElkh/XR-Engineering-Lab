# TP3 – VR Rig with OpenXR (Unity 6.3 LTS, URP, XR Interaction Toolkit)

Automated project: one menu command builds the whole scene (environment, XR Origin, two hands with
Direct + Ray interactors, XR Interaction Simulator, simplified 4-joint robot arm with TCP, grabbable objects, HUD).

> **Status: NOT compiled or run.** I had no Unity Editor in my environment. The code was written against
> XR Interaction Toolkit 3.x / Unity 6 APIs and only checked statically (see `Docs/Tests.md`).
> Expect to possibly fix a small API mismatch; the Console messages are prefixed `[TP3]`.

## Install (about 10 minutes)
1. Unity Hub → install **Unity 6.3 LTS** (Linux editor) → *New project* → template **Universal 3D** (this gives you URP). Name it e.g. `TP3_VR`.
2. Close Unity. Copy this archive's `Assets/TP3_VR` folder into your project's `Assets/`.
   Replace your `Packages/manifest.json` with the one provided (or keep yours and add XR Interaction Toolkit,
   XR Plugin Management, OpenXR Plugin, Input System). If Unity says a package version does not exist,
   open *Window > Package Manager* and install the latest verified version of that package.
3. Open the project. Wait for compilation. If asked to enable the new Input System backend → **Yes** (restart).
   (Project Settings > Player > Active Input Handling = *Input System Package (New)* or *Both*.)
4. Menu **Tools > TP3 VR > 1 - Import XRI Samples** (imports *Starter Assets* and the *XR Interaction Simulator* sample). Wait for compilation.
5. Menu **Tools > TP3 VR > 2 - Open XR Plug-in Management** → Standalone tab → tick **OpenXR**
   (manual: not automated on purpose; the simulator works without a headset or OpenXR runtime).
6. Menu **Tools > TP3 VR > Generate Complete Scene**. Scene saved to `Assets/TP3_VR/Scenes/TP3_VR_Workcell.unity`.
7. Menu **Tools > TP3 VR > Validate Scene**, then press **Play**.

## What is automated / manual
| Automated by script | Manual |
|---|---|
| Scene, lights, floor, walls, table, safety posts, materials | Create project from URP template |
| XR Origin (from Starter Assets prefab, or XRI menu as fallback) | Tick OpenXR in XR Plug-in Management |
| Direct + Ray interactor on both hands, input copied from rig | Accept Input System restart |
| Simulator prefab instantiated | Fix package versions if Unity cannot resolve them |
| Robot arm, TCP, grabbables, target zone, HUD, reset | |

## Files
- `Assets/TP3_VR/Scripts/Runtime/` – RobotJoint, RobotArmController, RobotJointSelectable, ResettableObject, ResetManager, TcpMarker, TargetZone, Tp3Hud
- `Assets/TP3_VR/Scripts/Editor/` – Tp3SceneBuilder (menu), Tp3RigBuilder, Tp3RobotBuilder, Tp3Assets, Tp3ProjectSetup
- `Docs/Rapport_TP3.md` (French report), `Docs/Guide_Controles.md`, `Docs/Tests.md`

## Known assumptions / limits
- Starter Assets prefab names (`XR Origin (XR Rig)`) and XRI serialized field names (`m_SelectInput`, `m_ActivateInput`) are assumed from XRI 3.x. If copying inputs fails, the Console says so; then assign Select/Activate inputs on the new interactors in the Inspector.
- The robot is a simplified model: direct joint rotation, **no inverse kinematics**, not a real industrial robot.
- Simulator key bindings come from the sample itself (version-dependent): read its on-screen panel.
- Real headset / real OpenXR runtime: not tested (none available).
