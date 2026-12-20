using System;
using System.Collections.Generic;
using UnityEngine;

namespace PathogenCommander
{
    [Serializable]
    public class WaveEntry
    {
        public UnitDefinition unit;
        [Tooltip("First day this unit appears. Innate cells: day 1. Killer T: day 5. Antibodies: day 6 (section 7.4).")]
        public int firstDay = 1;
        public int baseCount = 3;
        [Tooltip("Extra units per day after the first day.")]
        public float extraPerDay = 1f;
        public int maxCount = 40;
    }

    /// <summary>
    /// The body's waves (design doc sections 6.2 and 7.4): one wave per day,
    /// with a calm between waves for the shop and mutations. The body grows stronger every day.
    /// </summary>
    [CreateAssetMenu(menuName = "Pathogen Commander/Wave settings", fileName = "Wave settings")]
    public class WaveSettings : ScriptableObject
    {
        [Header("Timing")]
        [Tooltip("Calm before day 1, so the player can get going.")]
        public float firstCalmDuration = 30f;
        [Tooltip("The first calm lasts until the front reaches this area (0 = start at once). Norovirus: no immune cells " +
                 "attack on the hand, in the mouth or in the stomach, so the days start in the small intestine.")]
        public int wavesFromRegion;
        public float calmDuration = 20f;
        [Tooltip("A wave ends when all its immune cells are gone, or after this many seconds.")]
        public float maxWaveDuration = 90f;
        [Tooltip("Seconds between two immune cells appearing during a wave.")]
        public float spawnInterval = 0.45f;

        [Header("What each wave holds")]
        public List<WaveEntry> entries = new List<WaveEntry>();
        [Tooltip("Immune cells get this much more health per day (0.1 = +10% per day).")]
        public float healthGrowthPerDay = 0.15f;

        [Header("Vaccinated Ali (difficulty option, section 9.4)")]
        [Tooltip("Antibodies against the normal form, ready from day 1.")]
        public UnitDefinition vaccineAntibody;
        public int vaccineAntibodyCount = 4;

        [Header("Adaptive immunity and the dendritic cell (sections 7.4, 12.3)")]
        [Tooltip("Wave entries from this day on are adaptive (killer T, antibodies, plasma cells); catching a dendritic cell delays them.")]
        public int adaptiveFromDay = 5;
        [Tooltip("The dendritic cell (leave empty for none).")]
        public UnitDefinition dendriticUnit;
        public int dendriticFromDay = 2;
        [Tooltip("Days the adaptive cells come later for each dendritic cell you catch with a sample.")]
        public int delayPerCatch = 1;
        public int maxAdaptiveDelay = 3;

        [Header("Fever and medicine (section 9.1, 9.5)")]
        [Tooltip("Fever starts when the front reaches this act.")]
        public int feverFromAct = 3;
        [Tooltip("During fever, infected cells make viruses this much slower (0.6 = at 60% speed).")]
        public float feverFactorySpeed = 0.6f;
        public float feverStartTemperature = 38.3f;
        public float feverRisePerDay = 0.4f;
        public float feverMaxTemperature = 40f;
        [Tooltip("The doctor gives Ali antibiotics at the start of this day's calm (0 = never). On a virus route nothing happens.")]
        public int antibioticDay = 4;

        [Header("Cough (airway routes, section 9.1)")]
        public bool coughEnabled = true;
        public int coughFromDay = 2;
        public float coughCheckInterval = 10f;
        [Tooltip("Chance of a cough per check when the whole airway is infected. Scales down with less infection.")]
        public float coughMaxChance = 0.6f;
        [Tooltip("Part of the units in the field that a cough throws out.")]
        public float coughFraction = 0.15f;
    }
}
