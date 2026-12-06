using System.Collections.Generic;
using Microsoft.Xna.Framework;
using nkast.Aether.Physics2D.Collision;
using nkast.Aether.Physics2D.Collision.Shapes;
using nkast.Aether.Physics2D.Common;
using nkast.Aether.Physics2D.Dynamics;

namespace SolsDawn.Engine;

internal static class Physics
{
    private static readonly List<Collider> Colliders = new();
    private static readonly List<Collider> CollidersToAdd = new();
    private static int _activeCasts;

    internal static void Add(Collider collider) => CollidersToAdd.Add(collider);

    internal static void DrawOverlay(Painter painter)
    {
        Draw(Colliders);
        Draw(CollidersToAdd);
        return;

        void Draw(List<Collider> colliders)
        {
            foreach (var collider in colliders)
            {
                if (collider.IsDestroyed)
                    continue;
                var style = Debug.Collider.Of(collider.Kind);
                if (style.Enabled)
                    painter.BorderShape(Painter.DebugLayer, collider.Shape, collider.Transform.WorldPosition, collider.Transform.WorldRotation, style.Color, style.Thickness);
            }
        }
    }

    private static void Sync()
    {
        if (_activeCasts > 0)
            return;

        int alive = 0;
        for (int i = 0; i < Colliders.Count; i++)
        {
            if (!Colliders[i].IsDestroyed)
                Colliders[alive++] = Colliders[i];
        }
        Colliders.RemoveRange(alive, Colliders.Count - alive);

        foreach (var collider in CollidersToAdd)
        {
            if (!collider.IsDestroyed)
                Colliders.Add(collider);
        }
        CollidersToAdd.Clear();
    }

    public static CircleCastResult CircleCast(
        Vector2 from,
        Vector2 to,
        float radius,
        Category layers,
        CircleCastFilter? filter = null)
    {
        var bestHit = new CircleCastResult { Hit = false, Fraction = 1f };

        AABB movementBounds;
        Vector2.Min(ref from, ref to, out movementBounds.LowerBound);
        Vector2.Max(ref from, ref to, out movementBounds.UpperBound);
        movementBounds.LowerBound -= new Vector2(radius, radius);
        movementBounds.UpperBound += new Vector2(radius, radius);

        var toiInput = new TOIInput
        {
            ProxyA = new DistanceProxy(new CircleShape(radius, 1f), 0),
            SweepA = new Sweep { C0 = from, C = to },
            TMax = 1
        };

        Sync();
        _activeCasts++;
        try
        {
            foreach (var collider in Colliders)
            {
                if (collider.IsDestroyed || (collider.Layer & layers) == Category.None)
                    continue;

                var pose = collider.Pose;
                var position = collider.Transform.WorldPosition;
                var rotation = collider.Transform.WorldRotation;
                toiInput.SweepB = new Sweep { C0 = position, C = position, A0 = rotation, A = rotation };

                var shape = collider.Shape;
                for (int childIndex = 0; childIndex < shape.ChildCount; childIndex++)
                {
                    shape.ComputeAABB(out var aabb, ref pose, childIndex);
                    if (!AABB.TestOverlap(ref movementBounds, ref aabb))
                        continue;

                    toiInput.ProxyB = new DistanceProxy(shape, childIndex);
                    TimeOfImpact.CalculateTimeOfImpact(out var toiOutput, ref toiInput);
                    if (toiOutput.State == TOIOutputState.Touching && toiOutput.T < bestHit.Fraction)
                    {
                        if (filter?.Invoke(from, to, radius, toiOutput.T, collider) == false)
                            continue;
                        bestHit.Hit = true;
                        bestHit.Fraction = toiOutput.T;
                        bestHit.Collider = collider;
                    }
                }
            }
        }
        finally
        {
            _activeCasts--;
        }

        return bestHit;
    }
}

internal delegate bool CircleCastFilter(Vector2 from, Vector2 to, float radius, float fraction, Collider other);

internal struct CircleCastResult
{
    public bool Hit;
    public float Fraction;
    public Collider Collider;
}

internal sealed class Collider : Component
{
    public Shape Shape;
    public readonly Category Layer;
    public readonly ColliderKind Kind;

    private readonly double _activationTime;

    public Collider(GameObject go, Shape shape, Category layer, ColliderKind kind) : base(go)
    {
        Shape = shape;
        Layer = layer;
        Kind = kind;
        _activationTime = Time.TotalGameTime.TotalSeconds;
        Physics.Add(this);
    }

    public nkast.Aether.Physics2D.Common.Transform Pose => new(Transform.WorldPosition, Transform.WorldRotation);

    public override void OnDestroyImmediate()
    {
        var style = Debug.Collider.Of(Kind);
        if (!style.Enabled)
            return;

        var remaining = (float)(_activationTime + style.MinimalTime - Time.TotalGameTime.TotalSeconds);
        if (remaining > 0)
            GameplayAPI.Traces.Shape(Shape, Transform.WorldPosition, Transform.WorldRotation, remaining, style.Color, Painter.DebugLayer, style.Thickness);
    }
}
