# Animations Specification

This spec is the source of truth. Where the code disagrees, the code is wrong unless the spec is changed first.

Code: `SolsDawn.Engine/Animations/`, `Host/Painter.cs`, the draw order in `Host/Game.cs`, the hierarchy in `SolsDawn.Kernel/GameObject.cs`, `GameObjectPool.cs` and `Transform2.cs`, `Entities/Player/PlayerLook.cs`, `Entities/Enemy/EnemyLook.cs`, the collider overlay in `Physics/Physics.cs` and `Tools/Debug.cs`, `Visuals` and `Traces` in `Api/GameplayAPI.cs`.

Requirements are `ANM-nn`.

## Terminology

| Term | Meaning |
|---|---|
| Layer | A float. Lower layers are drawn first, so higher layers cover them. |
| Draw command | One primitive that `Painter` records for the current frame. |
| Visual | A component that records draw commands for its game object every frame: a `Sprite` or a `ShapeVisual`. |
| Asset name | A path under `SolsDawn.Content/Assets` with `/` separators and without extension, e.g. `Ducky/walk`. |
| Clip | A declared animation: frames sliced from one texture, with a speed and a loop flag. |
| Look | The clips and layers an entity is drawn with: `PlayerLook` or `EnemyLook`. |
| Body | The visual of an entity, on a child game object of the entity. |
| Pose | The clip a look selects in the current update. |
| Override | A clip a sprite plays instead of its own clip until the override ends. |
| Trace | A game object that fades out and then destroys itself, owned by the level job. |
| Level job | The job of the current level (LVL-05). |
| Debug layer | `Painter.DebugLayer`, `1e6`. |

## Painter

- **ANM-01** `Painter` records draw commands while the game object pool and the debug tools draw, then draws them all between one `ShapeBatch.Begin` and `End`, over the board background, with the camera view.
- **ANM-02** Every draw call takes a layer. The commands of a frame are drawn sorted by layer, ascending, and commands of equal layer in the order they were recorded. The order of calls between layers does not matter.
- **ANM-03** A draw command copies its values when it is recorded. Changing a shape, a transform or a color after the call does not change what that frame draws.
- **ANM-04** Recording a command allocates nothing once the command buffer has grown to the frame's command count. The buffer is reused every frame.
- **ANM-05** The primitives are: filled circle, circle border, filled rectangle with rotation, filled triangle, filled line with a radius, and texture quad (texture, source rectangle, world matrix, mask color). Composite drawings, such as polygon borders, are recorded as these primitives when they are called.
- **ANM-06** Textures are sampled with `PointClamp`, so pixel art stays sharp at any zoom.
- **ANM-07** The batch draws with culling off (`RasterizerState.CullNone`). Culling drops triangles by their winding on screen, and every Y flip reverses it. Apos.Shapes builds quads that are clockwise on a Y-down screen, and its default `CullCounterClockwise` keeps them. The camera view flips Y, so shapes reach the screen counterclockwise. Sprites flip Y once more (ANM-43), so they reach it clockwise, and a sprite with `FlipX` counterclockwise again. Any culling mode would hide some of them, and in 2D there are no back faces to hide.

## Layers

- **ANM-10** Every API call that creates a visual or a trace takes a layer. Engine has no names for game layers. Designer code names them as `const float` fields in `SolsDawn.Gameplay`.
- **ANM-11** Engine's debug drawings use the debug layer and above: the collider overlay (ANM-60) and its traces at `DebugLayer`, the World Editor at `DebugLayer + 1`. Game layers stay below the debug layer.

## Clips

- **ANM-20** `Clip` is a class that designer code declares as a static readonly field, e.g. `new Clip("Ducky/walk") { Fps = 12 }`:

  | Field | Default | Meaning |
  |---|---|---|
  | `Asset` | required | Asset name of the texture, a PNG file. |
  | `FrameSize` | `(64, 64)` | Frame width and height in pixels. |
  | `Row` | 0 | Row of the frames, counted from the top. |
  | `First` | 0 | Column of the first frame. |
  | `Count` | 0 | Number of frames. 0 means every frame from `First` to the end of the row. |
  | `Fps` | 12 | Frames per second. |
  | `Loop` | `true` | After the last frame, start again from the first. |
  | `Pivot` | frame center | The point of the frame, in pixels from its top left corner, that sits on the game object's position. |
  | `PixelsPerUnit` | 64 | Frame pixels per world unit. |

- **ANM-21** Frame `i` of a clip is the rectangle of size `FrameSize` at `((First + i) * FrameSize.X, Row * FrameSize.Y)`, `i` from 0 to `Count - 1`.
- **ANM-22** A clip loads its texture the first time it is drawn, from `Content/<Asset>`. Clips with the same asset share one texture. A missing asset, a frame outside the texture, a `Count` that leaves no frames, or `Fps <= 0` is a fatal error that names the asset.
- **ANM-23** A test in `SolsDawn.Tests` finds every static `Clip` field of `SolsDawn.Gameplay` and checks that `SolsDawn.Content/Assets/<Asset>.png` exists, that every frame fits the image and that `Fps > 0`. So a wrong clip fails job `check` of the designer workflow.

## Hierarchy

- **ANM-30** A game object has `Parent`, a game object or null, and a list of children. Setting `Parent` keeps the local position, rotation and scale, so the object moves with its new parent. The transform hierarchy follows the game object hierarchy and is set only through `Parent`.
- **ANM-31** Destroying a game object destroys its children in the same call, depth-first.
- **ANM-32** `Detach()` sets `Parent` to null and keeps the world position, rotation and scale.
- **ANM-33** A destroyed game object leaves its parent's children during the cleanup of the game object pool. Components do not clear the parent themselves.
- **ANM-34** Setting `Parent` to the object itself, to one of its descendants or to a destroyed object is a fatal error.

## Visuals

- **ANM-40** A visual is a component, so it lives exactly as long as its game object, and its owner job ending destroys it (CMB-04). Visuals are kept in no list other than the game object pool. A visual records its commands during the pool's draw, with the world transform of its game object at that moment.
- **ANM-41** Every visual has `Layer`, `Color` and `Visible`. A change takes effect at the next draw.
- **ANM-42** `Visuals.Shape(go, shape, color, layer, thickness = 0)` creates a `ShapeVisual`. With `thickness` 0 it fills the shape: a circle as a filled circle, a polygon as filled triangles. With `thickness > 0` it draws the border of the shape, `thickness` wide. An edge is a line `thickness` wide and is not drawn with `thickness` 0. `Shape` and `Thickness` may change, and a change takes effect at the next draw.
- **ANM-43** `Visuals.Sprite(go, clip, layer)` creates a `Sprite` that plays `clip`. It draws its current frame as a texture quad `FrameSize / PixelsPerUnit` world units large, with the clip's pivot on the game object's world position, turned and scaled by the game object's world transform. The frame's top points along the object's local +Y, so in the Y-up world the sprite is upright. `Color` is the mask, and white draws the texture unchanged. `FlipX` mirrors the frame across the vertical line through the pivot.
- **ANM-44** Each update a sprite's time grows by `DeltaTime * Speed`. `Speed` defaults to 1 and is never negative. The frame is `floor(time * Fps)`. A looping clip wraps it modulo `Count`. A clip that does not loop stays on its last frame.
- **ANM-45** `Play(clip)` makes `clip` the sprite's clip. If it is already the clip, nothing changes. Otherwise the time restarts at 0. `Restart()` sets the time to 0.
- **ANM-46** `Finished` is an event stream of the job the sprite was created in. It fires once per play of a clip that does not loop, in the update in which its time reaches `Count / Fps`.
- **ANM-47** `Override(clip)` plays `clip` from time 0 instead of the sprite's own clip. The override is a resource of the calling job. It ends when `clip` does not loop and finishes, when the calling job ends, or when another `Override` replaces it. While it lasts, the time of the sprite's own clip stands still, and `Play` changes the own clip without showing it.

## Traces

- **ANM-50** A trace is owned by the level job, whatever job creates it. The creating job ending does not remove a trace; the level job ending does. A trace started while no level job runs is destroyed at once.
- **ANM-51** Over its duration a trace fades: the alpha of each color of its visuals goes linearly from its value at the start to 0, and the RGB values stay. At the end of the duration the trace is destroyed. With a duration of 0 or less, no trace is created.
- **ANM-52** `Traces.Line(from, to, width, duration, color, layer)` is a filled rectangle from `from` to `to`, `width` wide.
- **ANM-53** `Traces.Shape(shape, position, rotation, duration, color, layer, thickness = 0)` is a `ShapeVisual` (ANM-42) at that pose.
- **ANM-54** `Traces.Fade(go, duration)` turns an existing game object into a trace: it detaches (ANM-32), the level job becomes the owner of it and of its descendants, so their previous owner jobs ending no longer destroys them, and the visuals of it and of its descendants fade by ANM-51.
- **ANM-55** Traces are visuals only and never take part in Resolve (CMB-63).

## Collider overlay

- **ANM-60** Every frame, the collider overlay draws the border of every live collider at its world pose on the debug layer. It is not a visual. A collider has a kind, set by whatever creates it: `Body` for entities, `Platform`, `Hurtbox`, `Parrybox`, `Attack`. Each kind has `Enabled`, `Color`, `Thickness` and `MinimalTime` in `Debug.Collider`. Colliders of a disabled kind are not drawn. Defaults:

  | Kind | Enabled | Color | Thickness | MinimalTime |
  |---|---|---|---|---|
  | `Body` | no | `LawnGreen` | 0.05 | 0.5 |
  | `Platform` | yes | `LawnGreen` | 0.05 | 0.5 |
  | `Hurtbox` | no | `LawnGreen` | 0.05 | 0.5 |
  | `Parrybox` | yes | `DodgerBlue` | 0.05 | 0.5 |
  | `Attack` | yes | `Red` | 0.05 | 0.5 |

- **ANM-61** When a collider of an enabled kind is destroyed less than `MinimalTime` after it was created, it leaves a trace of its border (ANM-53, with the kind's color and thickness) at its last world pose on the debug layer, for the rest of `MinimalTime`.
- **ANM-62** The debug window has one checkbox per collider kind, labelled with the kind, that edits its `Enabled`.

## Looks

- **ANM-70** `PlayerLook` has `Layer`, `AttackLayer`, and one `Clip?` per player state of CMB-22 (`Idle`, `Run`, `Jump`, `Fall`, `Blade`, `Fire`, `DownAttack`, `Bounce`), plus `Hit`. `EnemyLook` has `Layer`, `Idle` and `Hit`. Designer code creates both with an object initializer and passes them to `Spawn` (LVL-10, LVL-11).
- **ANM-71** The pose of the player is the clip of its current state, or `Idle` when that is null. The pose of the enemy is `Idle`. With a pose, the body is a sprite on `Layer`. Without one, the body is the shape of CMB-61 or CMB-72 on `Layer`.
- **ANM-72** The look selects the pose in every update of the game object pool, so after the state of the frame has been entered (LVL-04). Entering a state restarts its clip, even when the previous state had the same clip.
- **ANM-73** On ground the player's body turns to the platform's world rotation. In the air its rotation is 0. The body has `FlipX` while the facing is left. Let `x` be the platform tangent on ground and `UnitX` in the air. On the frame `BladeState` or `FireState` is entered, the facing is the sign of `dot(AttackPointer - position, x)`, and it stays for the rest of the state. In other states it is the sign of the last nonzero `Move`, the move input along `x`. Velocity does not change the facing, so recoil does not turn the body. A zero sign keeps the facing, and it is right at spawn.
- **ANM-74** When the hurtbox's `Hit` fires: with a `Hit` clip, the body sprite plays it as an override (ANM-47) that no job owns, so it ends only when the clip finishes or another override replaces it. Without one, the body color is `HitBlinkColor` for `HitDuration` (CMB-60), as the mask for a sprite.
- **ANM-75** Outside a blink, the enemy body color is `EnemyBoard.Tint` if set. Otherwise it is `Color` for the shape body and white for a sprite. The player body color is `Color` for the shape body and white for a sprite.
- **ANM-76** `Enemy.Body` is the enemy's body sprite, or null for a shape body. Behaviours may override its clip and set `FlipX` and `Speed`.
- **ANM-77** The fire trace (CMB-44) and the explosion (CMB-45) of the player are on the look's `AttackLayer`.

## Removed

- **ANM-80** There is no animations pool and no `Animation`, `AnimationSet` or `Animator` type: every visual is a component (ANM-40). `Visuals` and `Traces` in `GameplayAPI` replace `Animations`.

## Verification

- ANM-02 to ANM-04: automated tests with xUnit v3 on the command list of `Painter`, without a graphics device.
- ANM-21, ANM-44 to ANM-47: automated tests of frame selection and sprite time.
- ANM-23: the test itself.
- ANM-30 to ANM-34: automated tests of the hierarchy.
- ANM-50, ANM-51, ANM-54: automated tests inside jobs.
- ANM-01, ANM-05 to ANM-07, ANM-10, ANM-11, ANM-20, ANM-22, ANM-40 to ANM-43, ANM-52, ANM-53, ANM-55, ANM-60 to ANM-62, ANM-70 to ANM-77, ANM-80: manual check in the running game.

## Known gaps

- Poses come from the player state only. The movement phase (MOV) and the speed do not select clips or playback speed yet.
- All frames of a clip have the same duration.
- Engine does not turn or face the enemy body. Behaviours do it through `Enemy.Body` (ANM-76).
