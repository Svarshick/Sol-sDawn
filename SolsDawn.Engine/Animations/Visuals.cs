using System;
using Microsoft.Xna.Framework;
using nkast.Aether.Physics2D.Collision.Shapes;

namespace SolsDawn.Engine;

public abstract class Visual : Component
{
    public float Layer;
    public Color Color;
    public bool Visible = true;

    private protected Visual(GameObject go, float layer, Color color) : base(go)
    {
        Layer = layer;
        Color = color;
    }

    public sealed override void Draw()
    {
        if (Visible)
            Record(GameplayAPI.Painter);
    }

    private protected abstract void Record(Painter painter);
}

public sealed class ShapeVisual : Visual
{
    public Shape Shape;
    public float Thickness;

    internal ShapeVisual(GameObject go, Shape shape, Color color, float layer, float thickness) : base(go, layer, color)
    {
        Shape = shape;
        Thickness = thickness;
    }

    private protected override void Record(Painter painter)
    {
        var position = Transform.WorldPosition;
        var rotation = Transform.WorldRotation;
        if (Thickness > 0)
            painter.BorderShape(Layer, Shape, position, rotation, Color, Thickness);
        else
            painter.FillShape(Layer, Shape, position, rotation, Color);
    }
}

public sealed class Sprite : Visual
{
    public Clip Clip { get; private set; }
    public bool FlipX;
    public readonly EventStream Finished;

    private float _speed = 1;
    private float _time;
    private bool _finished;
    private SpriteOverride? _override;

    internal Sprite(GameObject go, Clip clip, float layer) : base(go, layer, Color.White)
    {
        Clip = clip;
        Finished = new EventStream(GameplayAPI.CurrentJob);
    }

    public float Speed
    {
        get => _speed;
        set => _speed = Math.Max(0, value);
    }

    internal bool IsOverridden => _override is not null;

    internal (Clip Clip, float Time) Shown => _override is { } o ? (o.Clip, o.Time) : (Clip, _time);

    public void Play(Clip clip)
    {
        if (ReferenceEquals(clip, Clip))
            return;
        Clip = clip;
        Restart();
    }

    public void Restart()
    {
        _time = 0;
        _finished = false;
    }

    public void Override(Clip clip)
    {
        var job = GameplayAPI.CurrentJob;
        job.TrackResource(StartOverride(clip, job));
    }

    internal SpriteOverride StartOverride(Clip clip, Job? owner = null)
    {
        _override?.Dispose();
        _override = new SpriteOverride(this, clip, owner);
        return _override;
    }

    internal void EndOverride(SpriteOverride ended)
    {
        if (_override == ended)
            _override = null;
    }

    public override void Update()
    {
        var delta = GameplayAPI.DeltaTime * _speed;
        if (_override is { } o)
        {
            o.Time += delta;
            if (!o.Clip.Loop && o.Time >= o.Clip.Duration)
            {
                o.Dispose();
                Finished.Fire();
            }
            return;
        }

        _time += delta;
        if (!Clip.Loop && !_finished && _time >= Clip.Duration)
        {
            _finished = true;
            Finished.Fire();
        }
    }

    public override void OnDestroyImmediate()
    {
        _override?.Dispose();
        Finished.Cancel();
    }

    private protected override void Record(Painter painter)
    {
        var (clip, time) = Shown;
        painter.DrawTexture(Layer, clip.Texture, clip.Local(FlipX) * Transform.WorldMatrix, clip.Source(clip.FrameAt(time)), Color);
    }
}

internal sealed class SpriteOverride(Sprite sprite, Clip clip, Job? owner) : IDisposable
{
    public readonly Clip Clip = clip;
    public float Time;
    private bool _ended;

    public void Dispose()
    {
        if (_ended)
            return;
        _ended = true;
        sprite.EndOverride(this);
        if (owner is { IsEnded: false })
            owner.UntrackResource(this);
    }
}
