using System;

namespace InkBlade.Combat
{
    public enum StrikeKind { Normal, Charged, Counter }
    public enum ContactKind { None, Hit, Armored, Evaded, Parried }

    public readonly struct CombatStrike
    {
        public CombatStrike(float damage, StrikeKind kind = StrikeKind.Normal, float push = 0f, float launch = 0f)
        {
            if (!(damage >= 0f) || float.IsInfinity(damage)) throw new ArgumentOutOfRangeException(nameof(damage));
            if (!(push >= 0f) || float.IsInfinity(push)) throw new ArgumentOutOfRangeException(nameof(push));
            if (!(launch >= 0f) || float.IsInfinity(launch)) throw new ArgumentOutOfRangeException(nameof(launch));
            Damage = damage;
            Kind = kind;
            Push = push;
            Launch = launch;
        }

        public float Damage { get; }
        public StrikeKind Kind { get; }
        public float Push { get; }
        public float Launch { get; }
    }

    public readonly struct CombatContact
    {
        public CombatContact(ContactKind kind, float damage = 0f)
        {
            Kind = kind;
            Damage = damage;
        }

        public ContactKind Kind { get; }
        public float Damage { get; }
        public bool ConsumesStrike => Kind == ContactKind.Hit || Kind == ContactKind.Armored || Kind == ContactKind.Parried;
    }
}
