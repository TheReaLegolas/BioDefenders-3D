using System.Collections.Generic;
using UnityEngine;

namespace PathogenCommander
{
    /// <summary>
    /// The one asset a match reads. It points at all the other settings assets.
    /// A route (flu, norovirus, ...) will get its own GameConfig.
    /// </summary>
    [CreateAssetMenu(menuName = "Pathogen Commander/Game config", fileName = "Game config")]
    public class GameConfig : ScriptableObject
    {
        public string routeId = "flu";
        public string routeName = "Droplet: flu";

        public CommanderSettings commander;
        public MatchRules rules;
        public WaveSettings waves;
        [Tooltip("The commander's weapons (optional: defaults are used when empty).")]
        public WeaponSettings weapons;
        [Tooltip("Ali's patient log (news ticker lines). Empty = built-in lines.")]
        public NewsSettings news;
        [Tooltip("Defense mode (design 14): your immune army, the shop and the flu waves. Empty = no defense mode.")]
        public DefenseSettings defense;
        [Tooltip("The moving airway of the new map (breathing, swallowing, vocal folds, heart). Empty = defaults.")]
        public AirwaySettings airway;
        [Tooltip("Step 5 polish: screen effects, floating specks, the body's background sound. Empty = defaults.")]
        public EffectsSettings effects;
        [Tooltip("Real sounds that replace the made-up placeholders: name each clip like a sound in SfxId (Rifle, Hit, Cough...).")]
        public AudioClip[] sounds;

        [Tooltip("The forms on keys 1-4, in order.")]
        public List<UnitDefinition> playerForms = new List<UnitDefinition>();
        [Tooltip("The mutation shop (Tab).")]
        public List<MutationDefinition> mutations = new List<MutationDefinition>();

        [Header("Boss (section 6.1, act 3)")]
        [Tooltip("Appears when the front reaches the last region, and guards it: the region can't be taken while it lives.")]
        public UnitDefinition boss;

        [Header("Placeholder materials (filled in by the setup menu)")]
        public Material unitMaterial;
        public Material cellMaterial;
        public Material infectedCellMaterial;
        public Material deadCellMaterial;
        [Tooltip("A healthy cell warned by interferon (can't be infected for a while).")]
        public Material warnedCellMaterial;
        [Tooltip("A see-through material (mucus strands, droplet clouds, NETs). Saved as an asset so the web build keeps its shader.")]
        public Material transparentMaterial;

        [Header("Acts (section 6.1)")]
        public string[] actNames = { "Getting in", "Spreading", "The body fights back" };
        public string[] actPlaces = { "The nose", "The throat", "The lungs" };
    }
}
