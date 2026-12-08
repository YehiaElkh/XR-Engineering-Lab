# Controls guide

## Robot (my scripts – implemented in code)
| Key | Action |
|---|---|
| 1 / 2 / 3 / 4 | Select joint J1 base, J2 shoulder, J3 elbow, J4 wrist |
| Up / Down arrow | Rotate selected joint (45°/s, clamped to limits) |
| Home | Robot back to initial pose |
| Backspace | Reset everything (robot + all objects, releases held objects) |
| Ray at a robot link + select | Select the matching joint (highlighted yellow; hover = cyan) |

## XR Interaction Simulator (from the Unity sample – verify in its on-screen panel)
The XR Interaction Simulator shows its own key list in its UI. Typical defaults of Unity's simulators:
WASD move, mouse look, hold a modifier key (Left Shift / Space) to drive the left / right controller,
mouse buttons for trigger/grip, a key to cycle device. **These are from memory, not verified for your exact version.**

## Hands
- Direct interactor (small sphere on each hand): bring the hand close to an object, press **grip**.
- Ray interactor: aim at an object, press **trigger** to select/grab.
