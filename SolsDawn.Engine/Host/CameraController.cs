using System;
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

[CameraModel]
public record CameraSpecs
{
    [Inspect(0.01f, 0.1f, 2f)] public float Zoom = 1f;
    [Inspect(1f, 0f, 100f)] public int IdleCatchupX = 5;
    [Inspect(1f, 0f, 100f)] public int IdleCatchupY = 5;

    [CameraAxisCategory]
    public CategorySlot<CameraAxis> X = new();

    [CameraAxisCategory]
    public CategorySlot<CameraAxis> Y = new();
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
        Camera.Position = new Vector2(
            Step(specs.X.GetActiveInstance(), specs.IdleCatchupX, ref _x, c.X, p.X, p.X - _previous.X, extent.X),
            Step(specs.Y.GetActiveInstance(), specs.IdleCatchupY, ref _y, c.Y, p.Y, p.Y - _previous.Y, extent.Y));
        _previous = p;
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
