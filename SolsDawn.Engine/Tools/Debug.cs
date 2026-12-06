using Microsoft.Xna.Framework;

namespace SolsDawn.Engine;

internal enum ColliderKind
{
    Body,
    Platform,
    Hurtbox,
    Parrybox,
    Attack
}

internal static class Debug
{
    public static class Collider
    {
        public sealed class Style(Color color)
        {
            public bool Enabled = true;
            public Color Color = color;
            public float Thickness = 0.05f;
            public float MinimalTime = 0.5f;
        }

        public static readonly Style Body = new(Color.LawnGreen) { Enabled = false };
        public static readonly Style Platform = new(Color.LawnGreen);
        public static readonly Style Hurtbox = new(Color.LawnGreen) { Enabled = false };
        public static readonly Style Parrybox = new(Color.DodgerBlue);
        public static readonly Style Attack = new(Color.Red);

        public static Style Of(ColliderKind kind) => kind switch
        {
            ColliderKind.Body => Body,
            ColliderKind.Platform => Platform,
            ColliderKind.Hurtbox => Hurtbox,
            ColliderKind.Parrybox => Parrybox,
            ColliderKind.Attack => Attack,
            _ => throw Log.Physics.FatalException($"Unknown collider kind {kind}")
        };
    }
}
