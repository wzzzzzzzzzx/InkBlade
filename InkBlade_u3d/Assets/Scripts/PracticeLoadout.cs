using InkBlade.Combat;
using UnityEngine;

namespace InkBlade
{
    public sealed class PracticeLoadout : MonoBehaviour
    {
        [SerializeField] private CharacterTuning character;
        [SerializeField] private WeaponTuning weapon;

        public FighterLoadout Loadout { get; private set; }
        internal WeaponTuning EquippedWeapon => weapon;

        internal bool UsesWeapon(WeaponTuning tuning) => weapon == tuning;

        private void Awake()
        {
            if (character == null || weapon == null)
            {
                Debug.LogError("Assign a character and a weapon to Practice Loadout.", this);
                return;
            }

            Loadout = new FighterLoadout(character.CreateDefinition(), weapon.CreateDefinition());
        }
    }
}
