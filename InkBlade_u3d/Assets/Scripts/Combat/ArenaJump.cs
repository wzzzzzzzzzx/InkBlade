using System;

namespace InkBlade.Combat
{
    public sealed class ArenaJump
    {
        public const int AscentFrames = 20;
        public const int DescentFrames = 16;
        public const int LandingFrames = 6;
        private const int TotalFrames = AscentFrames + DescentFrames;

        private readonly float peakHeight;
        private int elapsedFrames = TotalFrames;

        public ArenaJump(float peakHeight)
        {
            if (peakHeight <= 0f || float.IsNaN(peakHeight) || float.IsInfinity(peakHeight))
            {
                throw new ArgumentOutOfRangeException(nameof(peakHeight), "Jump height must be finite and positive.");
            }

            this.peakHeight = peakHeight;
        }

        public bool IsAirborne => elapsedFrames < TotalFrames;
        public int Frame => IsAirborne ? elapsedFrames : 0;

        public float Height
        {
            get
            {
                if (elapsedFrames <= AscentFrames)
                {
                    float remaining = 1f - (float)elapsedFrames / AscentFrames;
                    return peakHeight * (1f - remaining * remaining);
                }

                float falling = (float)(elapsedFrames - AscentFrames) / DescentFrames;
                return peakHeight * (1f - falling * falling);
            }
        }

        public bool TryStart()
        {
            if (IsAirborne)
            {
                return false;
            }

            elapsedFrames = 0;
            return true;
        }

        // A true result marks the single tick where height reaches the ground.
        public bool Tick()
        {
            if (!IsAirborne)
            {
                return false;
            }

            elapsedFrames++;
            return elapsedFrames == TotalFrames;
        }
    }
}
