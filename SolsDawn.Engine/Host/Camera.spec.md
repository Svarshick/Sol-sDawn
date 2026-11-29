# Camera Specification

This spec is the source of truth. Where the code disagrees, the code is wrong unless the spec is changed first.

Code: `CameraController.cs`, `CartesianCamera.cs`. `GameConfig.Camera` is designer content in `SolsDawn.Gameplay`.

Requirements are `CAM-nn`.

## Terminology

| Term | Meaning |
|---|---|
| Axis | X or Y. Each axis runs on its own, with the model in its slot. |
| Extent, `E` | The visible width of the camera in world units for X, the visible height for Y, at the current zoom. |
| `c`, `p` | The camera and player positions along the axis. |
| `Δp` | The player's displacement along the axis since the previous camera update, so a player pressing into a wall has `Δp = 0`. |
| Heading, `h` | The sign of the last nonzero `Δp`. |
| Still frames | The number of consecutive updates with `Δp = 0`. |
| Margin, `m` | `Margin / 100 · E`: how far the player may be from the camera before the axis model becomes active. |
| Lead, `l` | `Lead / 100 · E`: how far ahead of the player `Forward` puts the camera. |
| Catch-up | A percentage `k`. An update with target `t` sets `c = (100 − k) / 100 · c + k / 100 · t`. |
| Focus point, `f` | A point in the world with an axis-aligned ellipse around it. Designers place it with the World Editor (`SolsDawn.Engine/Tools/WorldEditor.spec.md`). |
| Inside | `p` is inside a focus point when `((p.x − f.x) / RadiusX)² + ((p.y − f.y) / RadiusY)² ≤ 1`. |

## Models

- **CAM-01** `CameraSpecs` is a model type with the `Camera` category. It has `Debug`, shown first, `Zoom`, from 0.1 to 2, and the containers `Idle`, `Active` and `Focus`. `Idle` has the integers `XCatchup` and `YCatchup`, from 0 to 100. `Active` has two slots of category `Camera axis`: `X` and `Y`.
- **CAM-02** `Follow` and `Forward` are the camera axis model types. `Follow` is `[Default]`. Both have the integers `Margin`, from 0 to 50, and `Catchup`, from 0 to 100. `Forward` also has the integer `Lead`, from 0 to 50.
- **CAM-03** `Focus` has the integers `XCatchup` and `YCatchup`, from 0 to 100, a slot `Set` of category `Focus points`, and a container `Template` of type `FocusPointTemplate`. `FocusPointSet` is the only model type of that category.
- **CAM-04** `FocusPointSet` has a data field `Points` (CFG-07), a list of `FocusPoint`. `FocusPointTemplate` has `RadiusX` and `RadiusY`, from 0.1 to 100, the integer `Priority`, from 0 to 100, and `Enabled`. `FocusPoint` is a `FocusPointTemplate` with a `Position`.
- **CAM-05** Camera models hold only configuration. The state of each axis is kept by the camera, is never saved and is reset by CAM-11.
- **CAM-06** The camera reads `CameraSpecs` and the axis slots' active models on every update, so an edit or a swap takes effect at once (CFG-67).

## Startup and frame

- **CAM-10** `RunLevels(start, camera)` takes the `CameraSpecs` slot. The camera updates in the after phase, after `CombatSystem.Resolve` (LVL-04).
- **CAM-11** When `G.Player` is alive and is not the player of the previous update, as after a spawn or a level restart, the camera moves to the player and both axes become idle with zero heading and zero still frames. While there is no player, the camera does not move.

## Axis

- **CAM-20** An axis is idle or active. Each update first counts `Δp` into the heading and the still frames, then decides the mode (CAM-21, CAM-22), then applies one catch-up step:

  | Mode | Target | Catch-up |
  |---|---|---|
  | Idle | `p` | `Idle.XCatchup` or `Idle.YCatchup` of `CameraSpecs` |
  | `Follow` active | `p` | `Catchup` |
  | `Forward` active | `p + h · l` | `Catchup` |

  Idle is a `Follow` with zero margin, so the designer sets only its catch-up.
- **CAM-21** `Follow` is active while `|p − c| > m`, measured before the step.
- **CAM-22** `Forward` becomes active when `|p − c| > m`, measured before the step, and stays active until the still frames reach 2. It does not become active while they are 2 or more. A single still frame, as on a reversal, does not end it. The target follows the heading, so a reversal moves it to the other side of the player.

## Focus

- **CAM-30** Focus is a third mode beside idle and active, and it moves both axes together. Each update, after both axes have stepped by CAM-20, the camera looks for the enabled points of the active `FocusPointSet` of `Focus.Set` that the player is inside. If there are none, the axis steps stand.
- **CAM-31** Otherwise the camera focuses on the point with the highest `Priority`. A tie goes to the nearest `Position` to `p`, then to the earlier point in `Points`. With `t = (p + f) / 2`, it replaces the axis steps with one catch-up step on each axis: `c = (100 − k) / 100 · c + k / 100 · t`, where `k` is `Focus.XCatchup` or `Focus.YCatchup` and `c` is the position before the axis steps.
- **CAM-32** The axes keep counting heading and still frames and keep deciding their mode during focus, so when focus ends they continue from that state. Focus keeps no state of its own.

## Verification

- CAM-20 to CAM-22: automated tests with xUnit v3 that run one axis directly.
- CAM-30 to CAM-32: automated tests with xUnit v3 of the point choice and the focus step.
- CAM-01 to CAM-05, CAM-06, CAM-10, CAM-11: manual check in the running game.

## Known limits

- A catch-up step is applied once per update, not scaled by `dt`. It relies on the fixed time step of `Game`.
- `Δp = 0` is compared exactly, with no tolerance. If physics makes the player jitter slightly along an axis, especially Y, still frames never reach 2 and `Forward` stays active.
