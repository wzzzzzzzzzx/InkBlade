using System;
using System.Numerics;

namespace InkBlade.Combat
{
    // X is horizontal, Y is the ground depth, and height is independent of ground position.
    public readonly struct CombatBox
    {
        public CombatBox(Vector2 minimum, Vector2 maximum, float bottom, float top)
        {
            Minimum = minimum;
            Maximum = maximum;
            Bottom = bottom;
            Top = top;
        }

        public Vector2 Minimum { get; }
        public Vector2 Maximum { get; }
        public float Bottom { get; }
        public float Top { get; }

        public bool Overlaps(CombatBox other)
        {
            return Minimum.X <= other.Maximum.X && Maximum.X >= other.Minimum.X &&
                Minimum.Y <= other.Maximum.Y && Maximum.Y >= other.Minimum.Y &&
                Bottom <= other.Top && Top >= other.Bottom;
        }

        public static CombatBox Hurtbox(Vector2 feet, float height, float halfWidth, float halfDepth, float bodyHeight)
        {
            Vector2 radius = new Vector2(halfWidth, halfDepth);
            return new CombatBox(feet - radius, feet + radius, height, height + bodyHeight);
        }

        public static CombatBox Forward(Vector2 feet, bool facesLeft, float reach, float depth, float bottom, float top)
        {
            float far = feet.X + (facesLeft ? -reach : reach);
            return new CombatBox(new Vector2(Math.Min(feet.X, far), feet.Y - depth),
                new Vector2(Math.Max(feet.X, far), feet.Y + depth), bottom, top);
        }
    }
}
