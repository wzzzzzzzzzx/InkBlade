using System;

namespace InkBlade.Combat
{
    public sealed class LongswordInput : WeaponInput
    {
        public const int ComboWindowFrames = 30;
        public const int FirstChargeFrame = 30;
        public const int SecondChargeFrame = 60;
        public const int ThirdChargeFrame = 90;
        public static readonly ActionTiming ReverseSlash = GroundTiming(5, 3, 8);
        public static readonly ActionTiming HeavyChop = GroundTiming(8, 4, 12);
        public static readonly ActionTiming AirNormal = new ActionTiming(6, 4, 10);
        public static readonly ActionTiming ChargeRelease = new ActionTiming(7, 4, 13);
        public static readonly ActionTiming Parry = new ActionTiming(2, 10, 8);
        public static readonly ActionTiming Counter = new ActionTiming(5, 1, 8);

        public static readonly WeaponInputProfile Defaults = new WeaponInputProfile(WeaponKind.Longsword,
            ComboWindowFrames, new[] { ArenaNormalAttack.Timing, ReverseSlash, HeavyChop },
            new[] { FirstChargeFrame, SecondChargeFrame, ThirdChargeFrame },
            AirNormal, ChargeRelease, Parry, Counter);

        public LongswordInput(FighterActions actions, bool hasFollowups = true)
            : base(actions, hasFollowups ? Defaults : new WeaponInputProfile(WeaponKind.Longsword, ComboWindowFrames,
                new[] { ArenaNormalAttack.Timing }, new[] { FirstChargeFrame, SecondChargeFrame, ThirdChargeFrame },
                AirNormal, ChargeRelease, Parry, Counter))
        {
        }

        public static int GetChargeLevel(int heldFrames) => Defaults.ChargeLevel(heldFrames);
        public static ActionTiming TimingForStage(int stage) => Defaults.NormalTiming(stage >= 1 && stage <= 3 ? stage : 1);

        private static ActionTiming GroundTiming(int startup, int active, int recovery)
        {
            const int ticks = ArenaNormalAttack.TicksPerGroundPose;
            return new ActionTiming(startup * ticks, active * ticks, recovery * ticks);
        }
    }
}
