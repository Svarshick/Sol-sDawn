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
| Margin | A percentage `k` from 0 to 1000. |
| `dt` | The frame time in seconds. |
| Move | One update toward a target `t` with margin `k`: `c = (100 − k · dt) / 100 · c + k · dt / 100 · t`. So `k` is the percentage of the distance per second. |
| Input, `i` | The heading while the still frames are below 2, otherwise 0. So the first still frame keeps the input, as on a reversal that stops the player for one frame. |
| Lead, `l` | `Delta / 100 · E`: how far ahead of the player `Forward` puts the camera. |
| Focus point, `f` | A point in the world with an axis-aligned ellipse around it. Designers place it with the World Editor (`SolsDawn.Engine/Tools/WorldEditor.spec.md`). |
| Inside | `p` is inside a focus point when `((p.x − f.x) / RadiusX)² + ((p.y − f.y) / RadiusY)² ≤ 1`. |

## Models

- **CAM-01** `CameraSpecs` is a model type with the `Camera` category. It has `Debug`, shown first, `Zoom`, from 0.1 to 2, and the containers `Active` and `Focus`. `Active` has two slots of category `Camera axis`: `X` and `Y`.
- **CAM-02** `Follow` and `Forward` are the camera axis model types. `Follow` is `[Default]`. Both have a slot `Finish` of category `Camera finish` and a slot `Movement` of category `Camera movement`. `Forward` also has the integer `Delta`, from 0 to 50.
- **CAM-03** `Focus` has the integers `XMargin` and `YMargin`, from 0 to 1000, a slot `Set` of category `Focus points`, and a container `Template` of type `FocusPointTemplate`. `FocusPointSet` is the only model type of that category.
- **CAM-04** `FocusPointSet` has a data field `Points` (CFG-07), a list of `FocusPoint`. `FocusPointTemplate` has `RadiusX` and `RadiusY`, from 0.1 to 100, the integer `Priority`, from 0 to 100, and `Enabled`. `FocusPoint` is a `FocusPointTemplate` with a `Position`.
- **CAM-05** Camera models hold only configuration. The state of each axis is kept by the camera, is never saved and is reset by CAM-11.
- **CAM-06** The camera reads `CameraSpecs` and the axis slots' active models on every update, so an edit or a swap takes effect at once (CFG-67).
- **CAM-07** `MarginAdsr` is the only model type of category `Camera movement`. It has the integers `ControlledMargin` and `PeakMargin`, from 0 to 1000, and the slots of `Adsr`: `Attack`, `Decay`, `Release` and `Turn` (MOV-30). It runs MOV-33 to MOV-39 with `C = ControlledMargin` and `P = PeakMargin`, where speed is a margin. `PeakMargin >= ControlledMargin` is kept as MOV-31 keeps `P >= C`.
- **CAM-08** `MarginAds` is the only model type of category `Camera finish`. It has the integer `PeakMargin`, from 0 to 1000, and the slots `Attack` and `Decay` of `Ads`. It runs MOV-51 with `P = PeakMargin` and `inputDir = 1`, where speed is a margin. The margin it gets is never negative, so no turn runs and it has no `Turn` slot.

## Startup and frame

- **CAM-10** `RunLevels(start, camera)` takes the `CameraSpecs` slot. The camera updates in the after phase, after `CombatSystem.Resolve` (LVL-04).
- **CAM-11** When `G.Player` is alive and is not the player of the previous update, as after a spawn or a level restart, the camera moves to the player and each axis gets zero margins, zero memories, zero heading and zero still frames. While there is no player, the camera does not move.

## Axis

- **CAM-20** Each update of an axis first counts `Δp` into the heading and the still frames, then runs `Movement` (CAM-07) as `Calculate(margin, i, dt, ref memory)`, where `margin` is the signed margin the axis kept from its previous update, and keeps the result. Then it moves (CAM-21, CAM-22).
- **CAM-21** While the memory's phase is Idle, the axis finishes: it runs `Finish` (CAM-08) as `Calculate(finish, dt, ref finishMemory)`, where `finish` is the finish margin the axis kept from its previous update, keeps the result and moves toward `p` with it. Otherwise the finish margin and the finish memory become zero, so every finish starts from 0 in A, and the axis moves with the absolute value of the margin toward:

  | Model | Target |
  |---|---|
  | `Follow` | `p` |
  | `Forward` | `p + i · l` |

- **CAM-22** So moving runs A, D and S, stopping runs R and then the finish, and a reversal runs the turn, which brakes the margin before the target crosses to the other side. In `Forward` the target already lies on the new side during the turn, and lies at `p` during R.
- **CAM-23** Each update, for each axis, the camera keeps the margin `k` and the target `t` of the move it applied: those of CAM-21, or those of the focus move (CAM-31). The signed margin is `k · sign(c − t)`, with `c` the position before the move, so it is 0 when `c = t`. With the offset `c − t`, the extent, the phase of each axis with the sign of its ADSR margin as its direction, and the focus point, it is read by the Speed Graph (SPG-08) and changes nothing in the camera.

## Focus

- **CAM-30** Focus moves both axes together. Each update, after both axes have moved by CAM-20, the camera looks for the enabled points of the active `FocusPointSet` of `Focus.Set` that the player is inside. If there are none, the axis moves stand.
- **CAM-31** Otherwise the camera focuses on the point with the highest `Priority`. A tie goes to the nearest `Position` to `p`, then to the earlier point in `Points`. With `t = (p + f) / 2`, it replaces the axis moves with one move toward `t` on each axis with margin `Focus.XMargin` or `Focus.YMargin`, where `c` is the position before the axis moves.
- **CAM-32** The axes keep counting heading and still frames and keep running `Movement` during focus, so when focus ends they continue from that state. Focus keeps no state of its own.

## Verification

- CAM-20 to CAM-23: automated tests with xUnit v3 that run one axis directly.
- CAM-30 to CAM-32: automated tests with xUnit v3 of the point choice and the focus move.
- CAM-01 to CAM-07, CAM-10, CAM-11: manual check in the running game.

## Known limits

- A move is applied once per update, not scaled by `dt`. It relies on the fixed time step of `Game`.
- `Δp = 0` is compared exactly, with no tolerance. If physics makes the player jitter slightly along an axis, especially Y, still frames never reach 2 and the axis never finishes.
