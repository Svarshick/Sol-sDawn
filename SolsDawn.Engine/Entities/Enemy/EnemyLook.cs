using static SolsDawn.Engine.GameplayAPI;

namespace SolsDawn.Engine;

public record EnemyLook
{
    public float Layer;
    public Clip? Idle;
    public Clip? Hit;
}

internal sealed class EnemyBody : Component
{
    private readonly Enemy _enemy;
    private readonly EnemyLook _look;
    private readonly Body _body;
    private (float Width, float Height) _size;

    public EnemyBody(Enemy enemy, EnemyLook look) : base(enemy.GameObject)
    {
        _enemy = enemy;
        _look = look;
        var specs = enemy.Board.Specs.GetActiveInstance();
        _size = (specs.Width, specs.Height);
        _body = new Body(enemy.GameObject, look.Layer, look.Idle, Enemy.BodyShape(specs), look.Hit);
    }

    public Sprite? Sprite => _body.Sprite;

    public void OnHit() => _body.OnHit(_enemy.Board.Specs.GetActiveInstance().HitDuration);

    public override void Update()
    {
        var specs = _enemy.Board.Specs.GetActiveInstance();
        if ((specs.Width, specs.Height) != _size)
        {
            _size = (specs.Width, specs.Height);
            _body.Shape.Shape = Enemy.BodyShape(specs);
        }

        _body.Update(_look.Idle, false, specs.Color, _enemy.Board.Tint, specs.HitBlinkColor);
    }
}
