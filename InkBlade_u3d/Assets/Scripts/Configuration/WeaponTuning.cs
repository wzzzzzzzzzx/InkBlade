using System;
using InkBlade.Combat;
using UnityEngine;

namespace InkBlade
{
    [CreateAssetMenu(fileName = "New Weapon", menuName = "InkBlade/Weapon Tuning")]
    public sealed class WeaponTuning : ScriptableObject
    {
        [Serializable]
        internal struct PoseKey
        {
            [Min(0)] public int tick;
            public Sprite sprite;

            public static Sprite Sample(PoseKey[] keys, int tick)
            {
                if (keys == null) return null;
                for (int index = keys.Length - 1; index >= 0; index--)
                {
                    if (keys[index].tick <= tick && keys[index].sprite != null) return keys[index].sprite;
                }

                return null;
            }
        }

        [Serializable]
        internal sealed class Move
        {
            [Min(0)] public int startup;
            [Min(1)] public int active;
            [Min(0)] public int recovery;
            [Min(0f), Tooltip("Zero uses the Practice Attack reach.")]
            public float reach;
            [Min(-1f), Tooltip("Minus one uses the Practice Attack depth tolerance.")]
            public float depth = -1f;
            [Min(0f)] public float push = 0.18f;
            [Min(-1f), Tooltip("Minus one uses the corresponding longsword advance on Practice Attack.")]
            public float advance;
            public bool around = false;
            [Tooltip("Choose by ascending zero-based animation tick.")]
            public PoseKey[] poses = Array.Empty<PoseKey>();

            public Move(int startup, int active, int recovery, float reach = 0f, float push = 0.18f, float advance = 0f)
            {
                this.startup = startup;
                this.active = active;
                this.recovery = recovery;
                this.reach = reach;
                this.push = push;
                this.advance = advance;
            }

            public ActionTiming Timing => new ActionTiming(startup, active, recovery);
            public Sprite PoseAt(int frame) => PoseKey.Sample(poses, frame - 1);
        }

        [Serializable]
        internal struct ChargeTier
        {
            [Min(1)] public int holdFrames;
            [Min(0f)] public float weaponMultiplier;
            [Min(0)] public int armorLayers;
            [Min(0f)] public float push;
            [Min(0f)] public float launch;

            public ChargeTier(int threshold, float multiplier, int armor, float push, float launch = 0f)
            {
                holdFrames = threshold;
                weaponMultiplier = multiplier;
                armorLayers = armor;
                this.push = push;
                this.launch = launch;
            }
        }

        [SerializeField] private string displayName = "New Weapon";
        [SerializeField, Min(0f)] private float firstNormalAttackMultiplier = 1f;
        [SerializeField] private bool useCombatProfile;
        [SerializeField] private WeaponKind kind;
        [SerializeField, Min(1)] private int comboWindow = 30;
        [SerializeField] private Move[] normals =
        {
            new Move(10, 6, 20, advance: -1f), new Move(10, 6, 16, advance: -1f),
            new Move(16, 8, 24, push: 0.45f, advance: -1f)
        };
        [SerializeField, Tooltip("Damage multipliers for the second and following normal attacks.")]
        private float[] followupMultipliers = { 1f, 1.5f };
        [SerializeField] private Move airNormal = new Move(6, 4, 10);
        [SerializeField] private Move parry = new Move(2, 10, 8);
        [SerializeField] private Move counter = new Move(5, 1, 8, 2.10f, 0.35f);
        [SerializeField, Min(0f)] private float counterMultiplier = 1.2f;
        [SerializeField] private Move chargeRelease = new Move(7, 4, 13);
        [SerializeField] private ChargeTier[] chargeTiers =
        {
            new ChargeTier(30, 1.5f, 1, 0.45f),
            new ChargeTier(60, 2.0f, 2, 0.60f),
            new ChargeTier(90, 3.0f, 3, 0.75f, 0.90f)
        };
        [SerializeField, Range(0f, 1f)] private float chargeMoveScale = 0.5f;
        [SerializeField] private Sprite readyPose;
        [SerializeField] private PoseKey[] chargingPoses = Array.Empty<PoseKey>();

        internal bool UseCombatProfile => useCombatProfile;
        internal WeaponKind Kind => kind;
        internal int NormalCount => normals.Length;
        internal Move AirNormal => airNormal;
        internal Move Parry => parry;
        internal Move Counter => counter;
        internal Move ChargeRelease => chargeRelease;
        internal float CounterMultiplier => counterMultiplier;
        internal float ChargeMoveScale => chargeMoveScale;
        internal Sprite ReadyPose => readyPose;
        internal Move Normal(int stage) => normals[stage - 1];
        internal ChargeTier Tier(int tier) => chargeTiers[tier - 1];
        internal float NormalMultiplier(int stage) => stage == 1 ? firstNormalAttackMultiplier : followupMultipliers[stage - 2];
        internal Sprite ChargingPose(int heldFrames) => PoseKey.Sample(chargingPoses, heldFrames);

        internal WeaponDefinition CreateDefinition() => new WeaponDefinition(displayName, firstNormalAttackMultiplier);

        internal WeaponInputProfile CreateInputProfile(int normalCount)
        {
            if (normals.Length == 0 || followupMultipliers.Length != normals.Length - 1 || chargeTiers.Length != 3)
                throw new InvalidOperationException("Assign a multiplier for each follow-up and three charge tiers.");

            var timings = new ActionTiming[normalCount];
            for (int index = 0; index < normalCount; index++)
                timings[index] = normals[index].Timing;

            return new WeaponInputProfile(kind, comboWindow, timings, Array.ConvertAll(chargeTiers, tier => tier.holdFrames),
                airNormal.Timing, chargeRelease.Timing, parry.Timing, counter.Timing);
        }
    }
}
