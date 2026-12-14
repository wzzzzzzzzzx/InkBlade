using InkBlade.Combat;
using UnityEngine;

namespace InkBlade
{
    [CreateAssetMenu(fileName = "New Character", menuName = "InkBlade/Character Tuning")]
    public sealed class CharacterTuning : ScriptableObject
    {
        [SerializeField] private string displayName = "New Character";
        [SerializeField, Min(1)] private int maxHealth = 1000;
        [SerializeField, Min(0f)] private float attackMultiplier = 1f;

        internal CharacterDefinition CreateDefinition()
        {
            return new CharacterDefinition(displayName, maxHealth, attackMultiplier);
        }
    }
}
