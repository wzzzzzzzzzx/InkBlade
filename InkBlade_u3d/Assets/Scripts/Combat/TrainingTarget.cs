using System;

namespace InkBlade.Combat
{
    public sealed class TrainingTarget
    {
        public const int MaxEnergy = 100;
        public const int EnergyOnHit = 8;
        public const int EnergyOnDamageTaken = 5;
        public const int PassiveEnergyPerSecond = 2;
        public const int UltimateEnergyCost = 100;
        public const int PushFrames = 6;
        public const int LaunchFrames = 24;
        private const float ParryPush = 0.60f;
        // Keeping sixty units per point makes the 60 Hz passive gain exact.
        private const int EnergyUnitsPerPoint = 60;
        private const int MaxEnergyUnits = MaxEnergy * EnergyUnitsPerPoint;
        private const int UltimateCostUnits = UltimateEnergyCost * EnergyUnitsPerPoint;
        private readonly int hitstunFrames;
        private readonly float damageTakenMultiplier;
        private readonly ActionTiming counterTiming;
        private long chargeVersion = -1;
        private int grantedArmorLayers;
        private int armorLayers;
        private int pushRemaining;
        private float pushPerFrame;
        private float launchPeak;
        private int launchFrame;
        private int energyUnits;

        public TrainingTarget(int maxHealth, int hitstunFrames = 15, FighterActions actions = null,
            float damageTakenMultiplier = 1f, ActionTiming counterTiming = default)
        {
            if (maxHealth <= 0) throw new ArgumentOutOfRangeException(nameof(maxHealth));
            if (hitstunFrames <= 0) throw new ArgumentOutOfRangeException(nameof(hitstunFrames));
            if (!(damageTakenMultiplier >= 0f && damageTakenMultiplier <= 1f))
                throw new ArgumentOutOfRangeException(nameof(damageTakenMultiplier));

            MaxHealth = maxHealth;
            Health = maxHealth;
            this.hitstunFrames = hitstunFrames;
            this.damageTakenMultiplier = damageTakenMultiplier;
            this.counterTiming = counterTiming.Total > 0 ? counterTiming : LongswordInput.Counter;
            Actions = actions ?? new FighterActions();
        }

        public int MaxHealth { get; }
        public float Health { get; private set; }
        public float Energy => energyUnits / (float)EnergyUnitsPerPoint;
        public FighterActions Actions { get; }
        public int ArmorLayers => IsCharging ? armorLayers : 0;
        public float ReactionHeight { get; private set; }
        public bool IsInvulnerable { get; set; }
        public bool CanReceiveHit => Health > 0f && !Actions.IsTerminal;

        private bool IsCharging => Actions.State == FighterAction.Charging || Actions.State == FighterAction.ChargeRelease;

        // A threshold grants only its increase in armor capacity. Releasing the charge carries over remaining layers.
        public void SyncChargeArmor(int layers)
        {
            if (!IsCharging)
            {
                chargeVersion = -1;
                grantedArmorLayers = 0;
                armorLayers = 0;
                return;
            }

            if (Actions.State == FighterAction.Charging && chargeVersion != Actions.Version)
            {
                chargeVersion = Actions.Version;
                grantedArmorLayers = 0;
                armorLayers = 0;
            }

            if (layers > grantedArmorLayers)
            {
                armorLayers += layers - grantedArmorLayers;
                grantedArmorLayers = layers;
            }
        }

        public float AdvanceReaction()
        {
            if (launchFrame < LaunchFrames)
            {
                float elapsed = ++launchFrame / (float)LaunchFrames;
                ReactionHeight = launchPeak * 4f * elapsed * (1f - elapsed);
            }

            if (pushRemaining == 0) return 0f;
            pushRemaining--;
            return pushPerFrame;
        }

        // The arena calls this once per combat tick.
        public void AdvanceEnergy()
        {
            if (CanReceiveHit) AddEnergyUnits(PassiveEnergyPerSecond);
        }

        public bool TryStartUltimate(ActionTiming timing)
        {
            if (!CanReceiveHit || energyUnits < UltimateCostUnits ||
                !Actions.TryStart(FighterAction.Ultimate, timing))
            {
                return false;
            }

            energyUnits -= UltimateCostUnits;
            return true;
        }

        public void ResetForNextRound()
        {
            Health = MaxHealth;
            energyUnits = 0;
            Actions.ResetForNextRound();
            SyncChargeArmor(0);
            IsInvulnerable = false;
            ClearReaction();
        }

        public CombatContact Receive(CombatStrike strike, TrainingTarget source, bool facesLeft)
        {
            if (!CanReceiveHit) return default;
            if (IsInvulnerable) return new CombatContact(ContactKind.Evaded);

            float direction = facesLeft ? -1f : 1f;
            if (strike.Kind == StrikeKind.Charged && Actions.TryStart(FighterAction.ParryCounter, counterTiming))
            {
                if (source != null && source.CanReceiveHit)
                    source.Stagger(-direction * ParryPush, 0f);
                return new CombatContact(ContactKind.Parried);
            }

            float before = Health;
            Health = Math.Max(0f, before - strike.Damage * damageTakenMultiplier);
            float dealt = before - Health;
            if (dealt > 0f)
            {
                AddEnergyUnits(EnergyOnDamageTaken * EnergyUnitsPerPoint);
                if (source != null && source != this && source.CanReceiveHit)
                    source.AddEnergyUnits(EnergyOnHit * EnergyUnitsPerPoint);
            }

            if (Health <= 0f)
            {
                ClearReaction();
                Actions.ApplyHit(hitstunFrames, true);
                SyncChargeArmor(0);
            }
            else if (dealt > 0f && strike.Kind == StrikeKind.Normal && ArmorLayers > 0)
            {
                armorLayers--;
                return new CombatContact(ContactKind.Armored, dealt);
            }
            else if (dealt > 0f)
            {
                Stagger(direction * strike.Push, strike.Launch);
            }

            return new CombatContact(ContactKind.Hit, dealt);
        }

        private void AddEnergyUnits(int amount)
        {
            energyUnits = Math.Min(MaxEnergyUnits, energyUnits + amount);
        }

        private void Stagger(float push, float launch)
        {
            Actions.ApplyHit(launch > 0f ? Math.Max(hitstunFrames, LaunchFrames) : hitstunFrames, false);
            SyncChargeArmor(0);
            pushPerFrame = push / PushFrames;
            pushRemaining = PushFrames;
            if (launch <= 0f) return;
            launchPeak = launch;
            launchFrame = 0;
            ReactionHeight = 0f;
        }

        private void ClearReaction()
        {
            pushRemaining = 0;
            launchPeak = 0f;
            launchFrame = LaunchFrames;
            ReactionHeight = 0f;
        }
    }
}
