using UnityEngine;

namespace PathogenCommander
{
    /// <summary>
    /// One choice in a microbe's mutation tree (design doc section 8.4).
    /// Bought with mutation points during the calm between waves.
    /// Core systems only support "unlock a form"; more effects come with the flu route.
    /// </summary>
    [CreateAssetMenu(menuName = "Pathogen Commander/Mutation", fileName = "New mutation")]
    public class MutationDefinition : ScriptableObject
    {
        public string displayName = "Mutation";
        public string id = "mutation";
        [TextArea(2, 4)] public string description = "";
        public int cost = 1;
        [Tooltip("Must be bought first (optional).")]
        public MutationDefinition requires;

        [Header("Effects")]
        [Tooltip("Unlocks this form for firing (e.g. the mutant virus).")]
        public UnitDefinition unlocksForm;
    }
}
