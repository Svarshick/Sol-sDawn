using Microsoft.Xna.Framework;
using static SolsDawn.Engine.GameplayAPI;

namespace SolsDawn.Engine;

public record PlayerLook
{
    public float Layer;
    public float AttackLayer;
    public Clip? Idle;
    public Clip? Run;
    public Clip? Jump;
    public Clip? Fall;
    public Clip? Blade;
    public Clip? Fire;
    public Clip? DownAttack;
    public Clip? Bounce;
    public Clip? Hit;
}

internal sealed class PlayerBody : Component
{
    private readonly Player _player;
    private readonly PlayerLook _look;
    private readonly Body _body;
    private float _radius;
    private Job? _stateJob;
    private bool _left;

    public PlayerBody(Player player, PlayerLook look) : base(player.GameObject)
    {
        _player = player;
        _look = look;
        _radius = player.Board.Specs.GetActiveInstance().ColliderRadius;
        var first = look.Idle ?? look.Run ?? look.Jump ?? look.Fall ?? look.Blade ?? look.Fire ?? look.DownAttack ?? look.Bounce;
        _body = new Body(player.GameObject, look.Layer, first, Shapes.Circle(_radius), look.Hit);
    }

    public void OnHit() => _body.OnHit(_player.Board.Specs.GetActiveInstance().HitDuration);

    public override void Update()
    {
        var board = _player.Board;
        var specs = board.Specs.GetActiveInstance();
        if (specs.ColliderRadius != _radius)
        {
            _radius = specs.ColliderRadius;
            _body.Shape.Shape = Shapes.Circle(_radius);
        }

        var restart = _player.StateJob != _stateJob;
        _stateJob = _player.StateJob;
        _body.Update(Pose(), restart, specs.Color, null, specs.HitBlinkColor);

        var platform = board.CurrentPlatform;
        _body.Object.Transform.Rotation = platform?.Transform.WorldRotation ?? 0;
        Sign facing = 0;
        if (_player.State is BladeState or FireState)
        {
            if (restart)
            {
                var x = platform is not null ? PlatformWatch.Tangent(platform) : Vector2.UnitX;
                facing = Vector2.Dot(board.AttackPointer - _player.Transform.Position, x);
            }
        }
        else
            facing = board.Move;
        if (facing != 0)
            _left = facing < 0;
        if (_body.Sprite is not null)
            _body.Sprite.FlipX = _left;
    }

    private Clip? Pose() => _player.State switch
    {
        IdleState => _look.Idle,
        RunState => _look.Run,
        JumpState => _look.Jump,
        FallState => _look.Fall,
        BladeState => _look.Blade,
        FireState => _look.Fire,
        DownAttackState => _look.DownAttack,
        BounceState => _look.Bounce,
        _ => null
    } ?? _look.Idle;
}
