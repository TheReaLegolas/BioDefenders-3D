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
        [Tooltip("The gut routes' moving parts (hand washing, stomach, vomiting). Empty = defaults.")]
        public GutSettings gut;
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

        [Header("Route words (step 6: the text that changes per route; the defaults are flu's)")]
        [Tooltip("The microbe in running text: \"Your flu infected...\", \"Flu is a virus.\"")]
        public string microbeName = "flu";
        [Tooltip("The ticker line when a normal match starts.")]
        public string startLine = "Ali feels fine. For now.";
        [Tooltip("The start screen's prevention box (logged as 'vaccinated'). Empty = no box.")]
        public string preventionToggle = "Ali got his flu shot this year (harder)";
        [Tooltip("The ticker line when the match starts with the prevention box ticked.")]
        public string preventionStartLine = "Ali got his flu shot this year. His antibodies are ready.";
        [Tooltip("A radio line when a normal match starts (empty = none).")]
        public string introRadio = "";
        [Tooltip("The body's throw-out event (cough, diarrhea). {n} = how many units. Shown in the ticker.")]
        public string expelLine = "*COUGH* Ali coughs. {n} viruses fly out of the airway.";
        public string expelSoftLine = "*cough* Ali clears his throat.";
        [Tooltip("The encyclopedia card the throw-out event opens.")]
        public string expelCardId = "event:cough";
        [Tooltip("Doctor's report: the end of the first line after a win.")]
        public string doctorWinEnd = "Ali will spend the next days in bed.";
        [Tooltip("Doctor's report: the last line when no mutation fact fits, with / without the prevention box.")]
        public string doctorPreventionLine = "Ali had his flu shot, so his antibodies were ready early. A vaccine trains the body before the real virus comes.";
        public string doctorRecoveryLine = "Most healthy people get over flu in less than two weeks. The flu vaccine lowers the chance of getting sick at all.";
        [Tooltip("Doctor's report: where you got to when no area is logged.")]
        public string doctorPlace = "airway";
        [Tooltip("Which drawing the body map in the corner uses.")]
        public BodyMapStyle bodyMap = BodyMapStyle.Airway;
        [Tooltip("Reinforcements only from captured areas that have body cells (norovirus: nothing copies on the hand or in the stomach).")]
        public bool reinforcementsOnlyFromCells;
    }

    /// <summary>The drawing behind the body map: the airway (flu) or the gut with a hand (norovirus, salmonella).</summary>
    public enum BodyMapStyle { Airway, Gut }
}
