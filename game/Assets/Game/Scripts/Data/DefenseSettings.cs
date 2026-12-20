using System.Collections.Generic;
using UnityEngine;

namespace PathogenCommander
{
    /// <summary>A kind of immune cell you can command in defense mode (keys 1-4), and what it costs in the shop.</summary>
    [System.Serializable]
    public class DefenseRecruit
    {
        public UnitDefinition unit;
        [Tooltip("How many come when you buy it once.")]
        public int count = 3;
        [Tooltip("Energy cost.")]
        public int cost = 4;
        [Tooltip("The first day it can be bought (adaptive cells take days: design 9.2).")]
        public int firstDay = 1;
        [Tooltip("Needs the lymph-node carry first (adaptive cells; built in part 4 of plan_step_4.md).")]
        public bool needsCarry;
    }

    /// <summary>Viruses that come in on one day.</summary>
    [System.Serializable]
    public class DefenseWaveEntry
    {
        public UnitDefinition virus;
        public int firstDay = 1;
        public int lastDay = 99;
        public int baseCount = 6;
        public float extraPerDay = 2f;
        public int maxCount = 30;
    }

    /// <summary>
    /// Defense mode (design 14, docs/plan_step_4.md): you command the immune system, flu comes in waves.
    /// Every number for defense lives here. Made and linked by the flu setup menu.
    /// </summary>
    [CreateAssetMenu(menuName = "Pathogen Commander/Defense settings", fileName = "Defense settings")]
    public class DefenseSettings : ScriptableObject
    {
        [Header("Your army (keys 1-4)")]
        public List<DefenseRecruit> army = new List<DefenseRecruit>();
        [Tooltip("Cells you start with: how many of army[0], army[1]...")]
        public int[] startingCounts = { 10, 2 };
        [Tooltip("New neutrophils from the blood at the start of every calm (innate cells are always on the way).")]
        public int freeNeutrophilsPerDay = 4;
        public float followLeash = 14f;
        public float throwCooldown = 0.35f;
        public float throwArcHeight = 3f;

        [Header("Energy (spent in the shop, Tab)")]
        public int startingEnergy = 10;
        public int energyPerWave = 8;
        [Tooltip("For each virus your cells destroy (adds up; whole points go to the bank).")]
        public float energyPerVirus = 0.25f;

        [Header("Days and waves")]
        public float firstCalmDuration = 25f;
        public float calmDuration = 20f;
        public float maxWaveDuration = 90f;
        public float spawnInterval = 0.5f;
        [Tooltip("The last day viruses come in from outside. After it, you win once no virus and no infected cell is left.")]
        public int lastWaveDay = 7;
        public List<DefenseWaveEntry> waves = new List<DefenseWaveEntry>();
        [Tooltip("Viruses get this much sturdier per day (0.1 = +10%).")]
        public float virusHealthPerDay = 0.05f;
        [Tooltip("From this day, part of each wave lands deeper in the airway: tiny droplets (aerosols) are breathed past the nose.")]
        public int deepLandingFromDay = 3;
        [Tooltip("The part of a wave that lands deeper (0.2 = 20%). 0 = everything comes in through the nose.")]
        [Range(0f, 1f)] public float deepLandingShare = 0.2f;

        [Header("Short-lived cells")]
        [Tooltip("Cells with a lifetime (neutrophils, antibodies) only age during waves, so cells bought in the calm still fight. They live about one wave (one day).")]
        public bool ageOnlyInWaves = true;

        [Header("Fever (F) and the antibiotic (shop)")]
        [Tooltip("While the fever is on, infected cells make viruses at this speed (0.6 = 60%).")]
        public float feverFactorySpeed = 0.6f;
        [Tooltip("Energy the fever costs per second (a fever costs the body a lot).")]
        public float feverEnergyPerSecond = 0.4f;
        public float feverTemperature = 39f;
        [Tooltip("What the antibiotic costs in the shop. It does nothing to flu: a teaching choice.")]
        public int antibioticCost = 3;

        [Header("Vaccine (pre-match option)")]
        [Tooltip("A vaccinated Ali starts with this many antibodies made for the normal flu form (memory from the flu shot).")]
        public int vaccineAntibodies = 8;

        [Header("Losing")]
        [Tooltip("Lose when the healthy part of the airway lining falls below this (0-1).")]
        public float loseHealthyBelow = 0.4f;
    }
}
