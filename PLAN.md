# Plan: focus camera and World Editor

The specs are already written. Each step implements its requirement IDs, checks the result against them, and builds and tests clean before it is done. Delete this file after step 4.

## Step 1: focus camera

IDs: CAM-03, CAM-04, CAM-30 to CAM-32. Spec: `SolsDawn.Engine/Host/Camera.spec.md`.

- Add `FocusCatchup`, the `Focus` slot, its category and model attributes, and `FocusPointSet`, `FocusPointTemplate` and `FocusPoint` to `CameraController.cs`.
- In `CameraController.Update`, keep both axis steps and then apply focus. Put the point choice and the 2D step in a static method that tests can call directly, like `Step`.
- Add tests next to the existing camera axis tests in `SolsDawn.Tests`.
- For a manual check, add points to the local `_Data` by hand, or temporarily in code.

## Step 2: data field

IDs: CFG-01, CFG-07, WED-24 (only its test). Spec: `SolsDawn.Engine/Config/ConfigurationSystem.spec.md`.

- Public, non-`[Inspect]` fields are probably saved and copied already, because the JSON options set `IncludeFields` and copies are a JSON round trip. Confirm this with a test instead of assuming it.
- Find, or add, a Library entry point that lets a tool edit a model through a slot path with CFG-23 copy-on-edit and an unsaved mark. The inspector's `ModelEdit` already does this for the inspector itself.

## Step 3: editor clicks

IDs: WED-01, WED-02. Spec: `SolsDawn.Engine/Tools/WorldEditor.spec.md`.

- In `Input.Update`, release the mouse buttons for gameplay while Ctrl is held and the debug UI is shown, the same way the `WantCaptureMouse` branch does.
- Expose the raw press state and the world position (`Camera.ScreenToWorld`) to the World Editor.

## Step 4: World Editor

IDs: WED-10 to WED-25.

- Add `Tools/WorldEditor.cs` and wire its window into `DebugWindow`.
- Draw the ellipses as polygons with `Painter.BorderPolygon`. Painter has no ellipse primitive.
- Draw the selection's fields with the inspector's field widgets. That may need a small internal entry point in `Inspector.cs`, covered by the configuration rule.
- Use an ImGui drag source for `Place point`. On mouse release while the payload is active and no ImGui window is hovered, append the point.
