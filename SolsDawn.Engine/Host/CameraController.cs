using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using static SolsDawn.Engine.GameplayAPI;

namespace SolsDawn.Engine;

public class CameraCategoryAttribute : CategoryAttribute
{
    public override string GetTagsDescription() => "Camera";
}

internal class CameraModelAttribute : ModelAttribute
{
    public override bool Satisfies(CategoryAttribute slot) => slot is CameraCategoryAttribute;

    public override string GetTagsDescription() => "Camera";
}

internal class CameraAxisCategoryAttribute : CategoryAttribute
{
    public override string GetTagsDescription() => "Camera axis";
}

internal class CameraAxisModelAttribute : ModelAttribute
{
    public override bool Satisfies(CategoryAttribute slot) => slot is CameraAxisCategoryAttribute;

    public override string GetTagsDescription() => "Camera axis";
}

internal class CameraMovementCategoryAttribute : CategoryAttribute
{
    public override string GetTagsDescription() => "Camera movement";
}

internal class CameraMovementModelAttribute : ModelAttribute
{
    public override bool Satisfies(CategoryAttribute slot) => slot is CameraMovementCategoryAttribute;

    public override string GetTagsDescription() => "Camera movement";
}

internal class FocusPointsCategoryAttribute : CategoryAttribute
{
    public override string GetTagsDescription() => "Focus points";
}

internal class FocusPointsModelAttribute : ModelAttribute
{
    public override bool Satisfies(CategoryAttribute slot) => slot is FocusPointsCategoryAttribute;

    public override string GetTagsDescription() => "Focus points";
}

[CameraModel]
public record CameraSpecs
{
    [Inspect] public bool Debug;
    [Inspect(0.01f, 0.1f, 2f)] public float Zoom = 1f;
    [Inspect] public CameraActive Active = new();
    [Inspect] public CameraFocus Focus = new();
}

public class CameraActive
{
    [CameraAxisCategory]
    public CategorySlot<CameraAxis> X = new();

    [CameraAxisCategory]
    public CategorySlot<CameraAxis> Y = new();
}

public class CameraFocus
{
    [Inspect(1f, 0f, 1000f)] public int XMargin = 5;
    [Inspect(1f, 0f, 1000f)] public int YMargin = 5;

    [FocusPointsCategory, InspectAfter(typeof(WorldEditor), nameof(WorldEditor.DrawPlace))]
    public CategorySlot<FocusPointSet> Set = new();

    [Inspect, InspectAfter(typeof(WorldEditor), nameof(WorldEditor.DrawCurrent))]
    public FocusPointTemplate Template = new();
}

[FocusPointsModel]
public class FocusPointSet
{
    public List<FocusPoint> Points = [];
}

public class FocusPointTemplate
{
    [Inspect(0.1f, 0.1f, 100f)] public float RadiusX = 5f;
    [Inspect(0.1f, 0.1f, 100f)] public float RadiusY = 5f;
    [Inspect(1f, 0f, 100f)] public int Priority;
    [Inspect] public bool Enabled = true;
}

public class FocusPoint : FocusPointTemplate
{
    [Inspect] public Vector2 Position;
}

[CameraMovementModel]
public class MarginAdsr : IConstrainedModel
{
    [Inspect(1f, 0f, 1000f)]
    public int ControlledMargin = 10;

    [Inspect(1f, 0f, 1000f)]
    public int PeakMargin = 15;

    [AdsrCategory(AllowedAdsrState.Attack)]
    public CategorySlot<IAdsrModel> Attack = new();

    [AdsrCategory(AllowedAdsrState.Decay)]
    public CategorySlot<IAdsrModel> Decay = new();

    [AdsrCategory(AllowedAdsrState.Release)]
    public CategorySlot<IAdsrModel> Release = new();

    [TurnCategory]
    public CategorySlot<Dra> Turn = new();

    internal float Calculate(float margin, Sign inputDir, float dt, ref MovementMemory memory) =>
        AdsrMath.Run(ControlledMargin, PeakMargin, Attack, Decay, Release, Turn, margin, inputDir, dt, ref memory);

    void IConstrainedModel.Constrain(string? editedField)
    {
        if (PeakMargin >= ControlledMargin)
            return;

        if (editedField == nameof(PeakMargin))
            ControlledMargin = PeakMargin;
        else
            PeakMargin = ControlledMargin;
    }
}

public abstract class CameraAxis
{
    [Inspect(1f, 0f, 1000f)] public int FinishMargin = 5;

    [CameraMovementCategory]
    public CategorySlot<MarginAdsr> Movement = new();
}

[CameraAxisModel]
[Default]
internal class Follow : CameraAxis;

[CameraAxisModel]
internal class Forward : CameraAxis
{
    [Inspect(1f, 0f, 50f)] public int Delta = 20;
}

internal struct CameraAxisState
{
    public float Margin;
    public MovementMemory Memory;
    public int Heading;
    public int Still;
}

internal static class CameraController
{
    private static Player? _player;
    private static Vector2 _previous;
    private static CameraAxisState _x;
    private static CameraAxisState _y;

    public static void Update(CameraSpecs specs, Player? player)
    {
        Camera.Zoom = specs.Zoom;
        if (player is null)
        {
            _player = null;
            return;
        }

        var p = player.Transform.Position;
        if (player != _player)
        {
            _player = player;
            _previous = p;
            _x = default;
            _y = default;
            Camera.Position = p;
        }

        var c = Camera.Position;
        var extent = Camera.WorldSize;
        var axes = new Vector2(
            Step(specs.Active.X.GetActiveInstance(), ref _x, c.X, p.X, p.X - _previous.X, extent.X, DeltaTime),
            Step(specs.Active.Y.GetActiveInstance(), ref _y, c.Y, p.Y, p.Y - _previous.Y, extent.Y, DeltaTime));
        var focus = specs.Focus;
        Camera.Position = Focus(focus.Set.GetActiveInstance(), new Vector2(focus.XMargin, focus.YMargin), c, axes, p, DeltaTime);
        _previous = p;
    }

    public static Vector2 Focus(FocusPointSet set, Vector2 margin, Vector2 c, Vector2 axes, Vector2 p, float dt)
    {
        FocusPoint? best = null;
        foreach (var f in set.Points)
        {
            if (!f.Enabled || !Inside(f, p))
                continue;
            if (best is null || f.Priority > best.Priority ||
                f.Priority == best.Priority && Vector2.DistanceSquared(f.Position, p) < Vector2.DistanceSquared(best.Position, p))
                best = f;
        }

        if (best is null)
            return axes;
        var target = (p + best.Position) / 2f;
        return c + margin * dt / 100f * (target - c);
    }

    public static bool Inside(FocusPoint f, Vector2 p)
    {
        var dx = (p.X - f.Position.X) / f.RadiusX;
        var dy = (p.Y - f.Position.Y) / f.RadiusY;
        return dx * dx + dy * dy <= 1f;
    }

    public static float Step(CameraAxis model, ref CameraAxisState s, float c, float p, float dp, float extent, float dt)
    {
        if (dp != 0f)
        {
            s.Heading = Math.Sign(dp);
            s.Still = 0;
        }
        else if (s.Still < 2)
        {
            s.Still++;
        }

        var input = s.Still < 2 ? s.Heading : 0;
        s.Margin = model.Movement.GetActiveInstance().Calculate(s.Margin, input, dt, ref s.Memory);
        if ((AdsrPhase)s.Memory.Phase == AdsrPhase.Idle)
            return Move(c, p, model.FinishMargin, dt);

        var target = model is Forward forward ? p + input * forward.Delta / 100f * extent : p;
        return Move(c, target, Math.Abs(s.Margin), dt);
    }

    private static float Move(float c, float p, float margin, float dt) => c + margin * dt / 100f * (p - c);
}
