using Microsoft.Xna.Framework;
using nkast.Aether.Physics2D.Collision.Shapes;

namespace SolsDawn.Engine;

internal sealed class Body
{
    public readonly GameObject Object;
    public readonly ShapeVisual Shape;
    public readonly Sprite? Sprite;
    private readonly Clip? _hit;
    private float _blink;

    public Body(GameObject entity, float layer, Clip? firstClip, Shape shape, Clip? hit)
    {
        Object = GameplayAPI.CreateObject();
        Object.Parent = entity;
        Shape = new ShapeVisual(Object, shape, Color.White, layer, 0);
        if ((firstClip ?? hit) is { } clip)
            Sprite = new Sprite(Object, clip, layer);
        _hit = hit;
    }

    public void OnHit(float blinkDuration)
    {
        if (_hit is not null && Sprite is not null)
            Sprite.StartOverride(_hit);
        else
            _blink = blinkDuration;
    }

    public void Update(Clip? pose, bool restart, Color shapeColor, Color? tint, Color blinkColor)
    {
        if (_blink > 0)
            _blink -= GameplayAPI.DeltaTime;

        var spriteShown = Sprite is not null && (pose is not null || Sprite.IsOverridden);
        Shape.Visible = !spriteShown;
        if (Sprite is not null)
        {
            Sprite.Visible = spriteShown;
            if (pose is not null)
            {
                Sprite.Play(pose);
                if (restart)
                    Sprite.Restart();
            }
        }

        var color = _blink > 0 ? blinkColor : tint ?? (spriteShown ? Color.White : shapeColor);
        Shape.Color = color;
        if (Sprite is not null)
            Sprite.Color = color;
    }
}
