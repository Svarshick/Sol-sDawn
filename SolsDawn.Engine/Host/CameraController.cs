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
    [Inspect] public CameraIdle Idle = new();
    [Inspect] public CameraActive Active = new();
    [Inspect] public CameraFocus Focus = new();
}

public class CameraIdle
{
    [Inspect(1f, 0f, 100f)] public int XCatchup = 5;
    [Inspect(1f, 0f, 100f)] public int YCatchup = 5;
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
    [Inspect(1f, 0f, 100f)] public int XCatchup = 5;
    [Inspect(1f, 0f, 100f)] public int YCatchup = 5;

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

public abstract class CameraAxis
{
    [Inspect(1f, 0f, 50f)] public int Margin = 15;
    [Inspect(1f, 0f, 100f)] public int Catchup = 10;
}

[CameraAxisModel]
[Default]
internal class Follow : CameraAxis;

[CameraAxisModel]
internal class Forward : CameraAxis
{
    [Inspect(1f, 0f, 50f)] public int Lead = 20;
}

internal struct CameraAxisState
{
    public bool Active;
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
            Step(specs.Active.X.GetActiveInstance(), specs.Idle.XCatchup, ref _x, c.X, p.X, p.X - _previous.X, extent.X),
            Step(specs.Active.Y.GetActiveInstance(), specs.Idle.YCatchup, ref _y, c.Y, p.Y, p.Y - _previous.Y, extent.Y));
        var focus = specs.Focus;
        Camera.Position = Focus(focus.Set.GetActiveInstance(), new Vector2(focus.XCatchup, focus.YCatchup), c, axes, p);
        _previous = p;
    }

    public static Vector2 Focus(FocusPointSet set, Vector2 catchup, Vector2 c, Vector2 axes, Vector2 p)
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
        return c + catchup / 100f * (target - c);
    }

    public static bool Inside(FocusPoint f, Vector2 p)
    {
        var dx = (p.X - f.Position.X) / f.RadiusX;
        var dy = (p.Y - f.Position.Y) / f.RadiusY;
        return dx * dx + dy * dy <= 1f;
    }

    public static float Step(CameraAxis model, int idleCatchup, ref CameraAxisState s, float c, float p, float dp, float extent)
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

        var outside = Math.Abs(p - c) > model.Margin / 100f * extent;
        var target = p;
        if (model is Forward forward)
        {
            s.Active = s.Still < 2 && (s.Active || outside);
            if (s.Active)
                target += s.Heading * forward.Lead / 100f * extent;
        }
        else
        {
            s.Active = outside;
        }

        var catchup = s.Active ? model.Catchup : idleCatchup;
        return c + catchup / 100f * (target - c);
    }
}
