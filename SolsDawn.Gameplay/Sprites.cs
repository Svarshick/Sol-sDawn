namespace SolsDawn.Gameplay;

public static class Sprites
{
    private static readonly Vector2 DuckyPivot = new(30, 37);
    private const float DuckyPixelsPerUnit = 32;

    public static readonly Clip DuckyIdle = new("Ducky/idle") { Fps = 8, Pivot = DuckyPivot, PixelsPerUnit = DuckyPixelsPerUnit };
    public static readonly Clip DuckyWalk = new("Ducky/walk") { Fps = 10, Pivot = DuckyPivot, PixelsPerUnit = DuckyPixelsPerUnit };
    public static readonly Clip DuckyJump = new("Ducky/jump") { Fps = 12, Loop = false, Pivot = DuckyPivot, PixelsPerUnit = DuckyPixelsPerUnit };
    public static readonly Clip DuckyFall = new("Ducky/fall") { Pivot = DuckyPivot, PixelsPerUnit = DuckyPixelsPerUnit };
    public static readonly Clip DuckyBlade = new("Ducky/f_tilt") { Fps = 16, Loop = false, Pivot = DuckyPivot, PixelsPerUnit = DuckyPixelsPerUnit };
    public static readonly Clip DuckyFire = new("Ducky/f_smash") { Fps = 16, Loop = false, Pivot = DuckyPivot, PixelsPerUnit = DuckyPixelsPerUnit };
    public static readonly Clip DuckyDownAttack = new("Ducky/down_tilt") { Fps = 16, Loop = false, Pivot = DuckyPivot, PixelsPerUnit = DuckyPixelsPerUnit };
    public static readonly Clip DuckyBounce = new("Ducky/roll_1") { Fps = 12, Pivot = DuckyPivot, PixelsPerUnit = DuckyPixelsPerUnit };
    public static readonly Clip DuckyHit = new("Ducky/hit") { Fps = 8, Loop = false, Pivot = DuckyPivot, PixelsPerUnit = DuckyPixelsPerUnit };

    public static readonly PlayerLook Ducky = new()
    {
        Layer = Layers.Player,
        AttackLayer = Layers.PlayerAttack,
        Idle = DuckyIdle,
        Run = DuckyWalk,
        Jump = DuckyJump,
        Fall = DuckyFall,
        Blade = DuckyBlade,
        Fire = DuckyFire,
        DownAttack = DuckyDownAttack,
        Bounce = DuckyBounce,
        Hit = DuckyHit
    };

    public static readonly EnemyLook Enemy = new() { Layer = Layers.Enemy };
}
