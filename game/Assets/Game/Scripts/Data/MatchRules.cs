using UnityEngine;

namespace PathogenCommander
{
    /// <summary>Rules of a match: army, regions, factories, combat (design doc sections 7 and 8).</summary>
    [CreateAssetMenu(menuName = "Pathogen Commander/Match rules", fileName = "Match rules")]
    public class MatchRules : ScriptableObject
    {
        [Header("Army (section 8.1)")]
        public int startingUnits = 20;
        [Tooltip("Factories stop releasing when the army is this big. The engine test ran 1000 at 60 fps; 400 leaves room for effects.")]
        public int armyCap = 400;
        [Tooltip("When a mutation unlocks a new form, this many of it join you at once (copies made with the new mutation). "
               + "After that, more come from cells you infect with that form: a cell copies the virus that got into it.")]
        public int newFormStarterUnits = 8;
        [Tooltip("Your units move away from an immune cell that gets this close (metres). 0 = never.")]
        public float fleeRadius = 4.5f;
        [Tooltip("How far they run before going back to what they were doing.")]
        public float fleeDistance = 5f;
        [Tooltip("Speed boost while running away (1 = normal).")]
        public float fleeSpeedMultiplier = 1.35f;

        [Header("Factories (infected cells, section 8.2)")]
        public float factoryFirstRelease = 2.5f;
        public float factoryReleaseInterval = 4f;
        [Tooltip("New viruses one infected cell releases before it bursts and dies.")]
        public int factoryReleaseCount = 5;

        [Header("Reinforcements from areas you hold")]
        [Tooltip("The infection keeps going in areas you've taken: every this many seconds, new viruses come from there and walk to you.")]
        public float reinforcementInterval = 10f;
        [Tooltip("Viruses per captured area each time.")]
        public int reinforcementsPerCapturedRegion = 1;
        [Tooltip("Reinforcements only come while your army is smaller than this, so they're a safety net, not an endless army.")]
        public int reinforcementArmyLimit = 80;
        [Tooltip("A \"get through\" area never asks for more viruses than you have left (norovirus: nothing copies before the gut).")]
        public bool crossNeedsAtMostWholeArmy;

        [Header("Regions (section 7)")]
        [Tooltip("Part of a region's cells that must be infected for 100% control.")]
        [Range(0.1f, 1f)] public float infectFractionToCapture = 0.75f;
        [Tooltip("A foothold of at least this much control, falling to 0, loses the region.")]
        [Range(0f, 1f)] public float footholdThreshold = 0.10f;
        [Tooltip("A captured region is lost below this control.")]
        [Range(0f, 1f)] public float capturedLossThreshold = 0.30f;
        [Tooltip("Seconds a cell destroyed by a killer T cell takes to grow back as a healthy cell (0 = never).")]
        public float cellRegrowTime = 40f;

        [Header("Interferon (section 9.1)")]
        [Tooltip("A newly infected cell warns healthy cells within this distance.")]
        public float interferonRadius = 6f;
        [Tooltip("Warned cells can't be infected for this many seconds.")]
        public float interferonDuration = 15f;

        [Header("Mutation points (section 8.4)")]
        public int pointsPerRegionCaptured = 2;
        [Tooltip("0 since playtest 6: points come from what you do, not from waiting.")]
        public int pointsPerWaveSurvived = 0;
        [Tooltip("Mutation points for each cell you infect (they add up: 0.2 = 1 point per 5 cells).")]
        public float pointsPerCellInfected = 0.2f;

        [Header("Combat")]
        [Tooltip("Antibodies hit the form they were made for very hard, others only this much (section 9.2).")]
        public float antibodyOffTargetMultiplier = 0.1f;
        [Tooltip("Antibodies lock onto the form fired most in the last this-many shots.")]
        public int antibodyLockWindow = 30;
    }
}
