using System;
using System.Numerics;

namespace InkBlade.Combat
{
    public sealed class ArenaMovement
    {
        private readonly Vector2 minimum;
        private readonly Vector2 maximum;
        private readonly float speed;

        public ArenaMovement(Vector2 start, Vector2 minimum, Vector2 maximum, float speed)
        {
            if (minimum.X > maximum.X || minimum.Y > maximum.Y)
            {
                throw new ArgumentException("Arena minimum must not exceed its maximum.", nameof(minimum));
            }

            if (speed < 0f || float.IsNaN(speed) || float.IsInfinity(speed))
            {
                throw new ArgumentOutOfRangeException(nameof(speed), "Movement speed must be finite and non-negative.");
            }

            this.minimum = minimum;
            this.maximum = maximum;
            this.speed = speed;
            Position = Clamp(start);
        }

        public Vector2 Position { get; private set; }
        public bool FacesLeft { get; private set; }

        public void Step(Vector2 direction, float elapsedSeconds)
        {
            if (direction.LengthSquared() > 1f)
            {
                direction = Vector2.Normalize(direction);
            }

            FaceHorizontally(direction.X);
            ApplyDisplacement(direction * speed * elapsedSeconds);
        }

        public void FaceHorizontally(float horizontal)
        {
            if (horizontal != 0f)
            {
                FacesLeft = horizontal < 0f;
            }
        }

        public void ApplyDisplacement(Vector2 displacement)
        {
            Position = Clamp(Position + displacement);
        }

        public bool Contains(Vector2 point)
        {
            return point.X >= minimum.X && point.X <= maximum.X &&
                point.Y >= minimum.Y && point.Y <= maximum.Y;
        }

        public Vector2 Clamp(Vector2 point)
        {
            return Vector2.Min(Vector2.Max(point, minimum), maximum);
        }
    }
}
