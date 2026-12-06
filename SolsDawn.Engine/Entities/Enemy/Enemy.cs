using Microsoft.Xna.Framework;
using Collider = SolsDawn.Engine.Collider;
using static SolsDawn.Engine.GameplayAPI;

namespace SolsDawn.Engine;

public class Enemy : Entity<EnemyBoard>
{
    public readonly Hurtbox Hurtbox;
    private readonly EnemyBody _body;
    private (float Width, float Height) _bodySize;

    internal Enemy(GameObject go, EnemyBoard board, EnemyLook look)
        : base(go, null, board, BodyShape(board.Specs.GetActiveInstance()), Layer.Enemy)
    {
        var hurtboxObject = CreateObject();
        hurtboxObject.Parent = go;
        Hurtbox = new Hurtbox(hurtboxObject, BodyShape(board.Specs.GetActiveInstance()), Side.Enemy);
        _body = new EnemyBody(this, look);
        Hurtbox.Hit.OnFire(_body.OnHit);
        var specs = board.Specs.GetActiveInstance();
        _bodySize = (specs.Width, specs.Height);
    }

    public override void Update()
    {
        var specs = Board.Specs.GetActiveInstance();
        if ((specs.Width, specs.Height) == _bodySize)
            return;
        _bodySize = (specs.Width, specs.Height);
        Collider.Shape = BodyShape(specs);
        Hurtbox.Collider.Shape = BodyShape(specs);
    }

    internal static nkast.Aether.Physics2D.Collision.Shapes.Shape BodyShape(EnemySpecs specs) =>
        Shapes.Rectangle(specs.Width, specs.Height);

    public Sprite? Body => _body.Sprite;

    internal Job? Behaviour;

    public override void OnDestroyImmediate()
    {
        base.OnDestroyImmediate();
        Behaviour?.Kill();
    }
}

public class EnemyCategoryAttribute : CategoryAttribute
{
    public override string GetTagsDescription() => "Entity: Enemy";
}

internal class EnemyModelAttribute : ModelAttribute
{
    public override bool Satisfies(CategoryAttribute slot) => slot is EnemyCategoryAttribute;

    public override string GetTagsDescription() => "Entity: Enemy";
}

public record EnemyBoard
{
    public required CategorySlot<EnemySpecs> Specs;
    public Color? Tint;
}

[EnemyModel]
public record EnemySpecs
{
    [Inspect] public Color Color = Color.DarkRed;
    [Inspect(0.05f, 0.1f, 20f)] public float Width = 1.5f;
    [Inspect(0.05f, 0.1f, 20f)] public float Height = 2.5f;
    [Inspect(0.01f, 0f, 5f)] public float HitDuration = 0.2f;
    [Inspect] public Color HitBlinkColor = Color.White;
    [Inspect(0.05f, 0f, 10f)] public float AttackGap = 1f;

    [Inspect(0.05f, 0f, 10f)] public float BladeTelegraphDuration = 1f;
    [Inspect] public Color BladeTelegraphColor = Color.Yellow;
    [Inspect(0.05f, 0.1f, 20f)] public float BladeLength = 4f;
    [Inspect(0.05f, 0.1f, 20f)] public float BladeWidth = 0.6f;
    [Inspect(0.01f, 0f, 5f)] public float BladeAttackDuration = 0.3f;
    [Inspect] public Color BladeAttackColor = Color.Red;
    [Inspect(0.05f, 0f, 10f)] public float BladeParriedDuration = 1f;
    [Inspect] public Color BladeParriedColor = Color.LightBlue;

    [Inspect(0.05f, 0f, 10f)] public float FireTelegraphDuration = 1.5f;
    [Inspect(0.05f, 0f, 10f)] public float FireAimingDuration = 1f;
    [Inspect] public Color FireTelegraphColor = Color.Orange;
    [Inspect(0.5f, 0.1f, 200f)] public float FireDistance = 20f;
    [Inspect(0.01f, 0.01f, 10f)] public float FireWidth = 0.3f;
    [Inspect(0.01f, 0f, 5f)] public float FireTraceDuration = 0.4f;
    [Inspect] public Color FireTraceColor = Color.Red;
    [Inspect(0.05f, 0f, 10f)] public float FireParriedDuration = 1f;
    [Inspect] public Color FireParriedColor = Color.LightBlue;
}
