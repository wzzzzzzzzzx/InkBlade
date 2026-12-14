using System;

namespace InkBlade.Combat
{
    public sealed class FighterLoadout
    {
        public FighterLoadout(CharacterDefinition character, WeaponDefinition weapon)
        {
            Character = character ?? throw new ArgumentNullException(nameof(character));
            Weapon = weapon ?? throw new ArgumentNullException(nameof(weapon));
        }

        public CharacterDefinition Character { get; }
        public WeaponDefinition Weapon { get; }
    }
}
