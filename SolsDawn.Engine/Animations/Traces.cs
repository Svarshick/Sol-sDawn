using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Microsoft.Xna.Framework;

namespace SolsDawn.Engine;

internal static class TraceOwner
{
    private static readonly ConditionalWeakTable<GameObject, Job> Owners = new();

    public static void Register(GameObject go, Job owner) => Owners.AddOrUpdate(go, owner);

    public static GameObject? Create(Vector2 position, float rotation, float duration)
    {
        if (duration <= 0 || LevelRunner.LevelJob is not { IsEnded: false } level)
            return null;

        using (JobContext.Use(level))
        {
            var go = GameplayAPI.CreateObject(position, rotation);
            new Fade(go, duration);
            return go;
        }
    }

    public static void Hand(GameObject go, float duration)
    {
        if (duration <= 0)
            return;

        if (LevelRunner.LevelJob is not { IsEnded: false } level)
        {
            go.Destroy();
            return;
        }

        go.Detach();
        HandOver(go, level);
        new Fade(go, duration);
    }

    private static void HandOver(GameObject go, Job level)
    {
        if (Owners.TryGetValue(go, out var owner) && owner != level)
        {
            if (!owner.IsEnded)
                owner.UntrackResource(go);
            level.TrackResource(go);
            Owners.AddOrUpdate(go, level);
        }

        foreach (var child in go.Children)
            HandOver(child, level);
    }
}

internal sealed class Fade(GameObject go, float duration) : Component(go)
{
    private readonly List<(Visual Visual, byte Alpha)> _visuals = new();
    private float _elapsed;
    private bool _collected;

    public override void Update()
    {
        if (!_collected)
        {
            Collect(GameObject);
            _collected = true;
        }

        _elapsed += GameplayAPI.DeltaTime;
        if (_elapsed >= duration)
        {
            GameObject.Destroy();
            return;
        }

        var left = 1 - _elapsed / duration;
        foreach (var (visual, alpha) in _visuals)
        {
            var c = visual.Color;
            visual.Color = new Color(c.R, c.G, c.B, (byte)(alpha * left));
        }
    }

    private void Collect(GameObject go)
    {
        if (go.TryGetComponent<Sprite>(out var sprite))
            _visuals.Add((sprite, sprite.Color.A));
        if (go.TryGetComponent<ShapeVisual>(out var shape))
            _visuals.Add((shape, shape.Color.A));
        foreach (var child in go.Children)
            Collect(child);
    }
}
