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

internal class CameraFinishCategoryAttribute : CategoryAttribute
{
    public override string GetTagsDescription() => "Camera finish";
}

internal class CameraFinishModelAttribute : ModelAttribute
{
    public override bool Satisfies(CategoryAttribute slot) => slot is CameraFinishCategoryAttribute;

    public override string GetTagsDescription() => "Camera finish";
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

[CameraFinishModel]
public class MarginAds
{
    [Inspect(1f, 0f, 1000f)]
    public int PeakMargin = 5;

    [AdsrCategory(AllowedAdsrState.Attack)]
    public CategorySlot<IAdsrModel> Attack = new();

    [AdsrCategory(AllowedAdsrState.Decay)]
    public CategorySlot<IAdsrModel> Decay = new();

    internal float Calculate(float margin, float dt, ref MovementMemory memory)
    {
        var p = PeakMargin;
        var speed = AdsrMath.Normalize(margin, p);
        var phase = AdsrMath.Select((AdsrPhase)memory.Phase, speed, 1, 1, p, p);
        var e = AdsrMath.Enter(ref memory, phase, speed);
        memory.Phase = (int)phase;
        return phase switch
        {
            AdsrPhase.Attack => Attack.GetActiveInstance().Calculate(dt, speed, e, 0f, p),
            AdsrPhase.Decay => Decay.GetActiveInstance().Calculate(dt, speed, e, p, p),
            _ => speed
        };
    }
}

public abstract class CameraAxis
{
    [CameraFinishCategory]
    public CategorySlot<MarginAds> Finish = new();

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
    public float Finish;
    public MovementMemory FinishMemory;
    public int Heading;
    public int Still;
    public float Applied;
    public float Target;
}

internal static class CameraController
{
    private static Player? _player;
    private static Vector2 _previous;
    private static CameraAxisState _x;
    private static CameraAxisState _y;

    public static FrameInfo Frame { get; private set; }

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
        var set = focus.Set.GetActiveInstance();
        var point = Choose(set, p);
        var margin = new Vector2(focus.XMargin, focus.YMargin);
        Camera.Position = Focus(point, margin, c, axes, p, DeltaTime);
        _previous = p;
        Frame = Info(_x, _y, set, point, margin, c, p, extent);
    }

    public static FrameInfo Info(CameraAxisState x, CameraAxisState y, FocusPointSet set, FocusPoint? point, Vector2 margin, Vector2 c, Vector2 p, Vector2 extent)
    {
        var applied = point is null ? new Vector2(x.Applied, y.Applied) : margin;
        var offset = c - (point is null ? new Vector2(x.Target, y.Target) : FocusTarget(point, p));
        return new FrameInfo
        {
            MarginX = applied.X * Math.Sign(offset.X),
            MarginY = applied.Y * Math.Sign(offset.Y),
            OffsetX = offset.X,
            OffsetY = offset.Y,
            ExtentX = extent.X,
            ExtentY = extent.Y,
            CameraX = MovementPhase.Of(x.Memory, x.Margin),
            CameraY = MovementPhase.Of(y.Memory, y.Margin),
            Focus = point is null ? null : set.Points.IndexOf(point)
        };
    }

    public static Vector2 Focus(FocusPoint? point, Vector2 margin, Vector2 c, Vector2 axes, Vector2 p, float dt) =>
        point is null ? axes : c + margin * dt / 100f * (FocusTarget(point, p) - c);

    private static Vector2 FocusTarget(FocusPoint point, Vector2 p) => (p + point.Position) / 2f;

    public static FocusPoint? Choose(FocusPointSet set, Vector2 p)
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

        return best;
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
        {
            s.Finish = model.Finish.GetActiveInstance().Calculate(s.Finish, dt, ref s.FinishMemory);
            s.Applied = s.Finish;
            s.Target = p;
        }
        else
        {
            s.Finish = 0f;
            s.FinishMemory = default;
            s.Applied = Math.Abs(s.Margin);
            s.Target = model is Forward forward ? p + input * forward.Delta / 100f * extent : p;
        }

        return Move(c, s.Target, s.Applied, dt);
    }

    private static float Move(float c, float p, float margin, float dt) => c + margin * dt / 100f * (p - c);
}
