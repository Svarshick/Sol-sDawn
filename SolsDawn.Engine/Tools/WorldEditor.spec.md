# World Editor Specification

This spec is the source of truth. Where the code disagrees, the code is wrong unless the spec is changed first.

Code: `WorldEditor.cs`, the mouse gate in `SolsDawn.Engine/Input/Input.cs`. Focus point models and their camera behaviour are in `SolsDawn.Engine/Host/Camera.spec.md` (CAM-03, CAM-04, CAM-30 to CAM-32).

Requirements are `WED-nn`.

## Terminology

| Term | Meaning |
|---|---|
| Debug UI | The ImGui tools drawn by `DebugWindow`. |
| Editor click | A mouse button press while Ctrl is held and the debug UI is shown. |
| Active set | The active `FocusPointSet` of `CameraSpecs.Focus.Set`, reached through the camera slot that `RunLevels` was given (CAM-10). |
| Pick | The point an editor click is on: among the points of the active set that the cursor is inside (as defined for the player in CAM), enabled or not, the one with the nearest `Position`. |
| Selection | The one selected point of the active set, or none. It is runtime state and is never saved. |

## Editor clicks

- **WED-01** Editor clicks do not reach gameplay: while Ctrl is held and the debug UI is shown, gameplay sees every mouse button as released, as it does while ImGui captures the mouse. The keyboard still reaches gameplay.
- **WED-02** A click that ImGui captures is not an editor click.

## Window

- **WED-10** A `Focus Points` checkbox in `DebugWindow`, next to `Speed Graph`, opens the World Editor window. It is closed by default.
- **WED-11** The window shows a `Place point` drag source, and below it the fields of the selection, edited with the inspector's widgets, or `No point selected`.
- **WED-12** The template is edited in the inspector as `Camera/Focus/Template`, not in the World Editor window.
- **WED-13** While the window is open, every point of the active set is drawn in the world as its ellipse. Disabled points are drawn muted, and the selection is highlighted.
- **WED-14** While the window is closed, editor clicks do nothing, and the points are not drawn. WED-01 still applies.

## Editing

- **WED-20** Dragging `Place point` and releasing it over the world, not over an ImGui window, appends a point to the active set. It takes the template's values, its `Position` is the world point under the cursor, and it becomes the selection.
- **WED-21** An editor click with the left button selects the pick, or clears the selection when there is no pick.
- **WED-22** An editor click with the right button removes the pick from the active set. Removing the selection clears it.
- **WED-23** Editing the selection's fields changes that point in place.
- **WED-24** Every change to the points is an edit of the active set through its slot (CFG-07). When the set is a default model, the first change copies it by CFG-23, and the change applies to the copy.
- **WED-25** The selection clears when the active set changes, as after picking another set in the slot's search.

## Verification

- WED-24: an automated test with xUnit v3 that appending a point to a default set copies it, and that the point is saved and loaded with the copy.
- WED-01, WED-02, WED-10 to WED-23, WED-25: manual check in the running game.

## Known limits

- Points are not dragged in the world. A point moves only through its `Position` field.
