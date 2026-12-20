using System;
using System.Collections.Generic;

namespace PathogenCommander
{
    [Serializable]
    public class FormCount
    {
        public string form;
        public int fired;
    }

    /// <summary>
    /// Everything logged about one match, for the TÜBİTAK analysis (design doc section 16).
    /// No names: only the participant code. Defense-mode fields come with defense mode.
    /// </summary>
    [Serializable]
    public class MatchRecord
    {
        public string participantCode;
        public int matchNumber;
        public string startedAt;      // ISO 8601, local time of the computer
        public bool coop;             // co-op matches are left out of the analysis (section 14.1)
        public string mode = "attack";
        public string route;
        public bool vaccinated;
        public string gameVersion;

        public string result;         // win / loss / sepsis / quit
        public string resultReason;
        public float durationSeconds;
        public int wavesSurvived;
        public int dayReached;

        public int regionsCaptured;
        public int regionsLost;
        public int retreats;
        public string furthestRegion;

        public List<FormCount> formsFired = new List<FormCount>();
        public int unitsFiredTotal;
        public bool mutantUsedAgainstVaccinated;
        public List<string> mutationsBought = new List<string>();

        public int cellsInfected;
        public int factoriesDestroyedByKillerT;
        public int unitsLostToImmuneSystem;
        public int coughs;
        public int commanderDeaths;

        public int dendriticCellsCaught;   // attack mode, the carry mechanic (section 12.3)
        public int dendriticCellsEscaped;
        public bool antibioticEventSeen;
        public bool bossDefeated;
        public int cardsShown;
        public int calmCardsShown;          // step 2.3: the longer cards in the calm
        public int encyclopediaCardsOpened; // step 2.3 (section 16)
        public string defeatCause;
        public List<string> achievementsEarned = new List<string>();   // new this match (section 13.5)
        public bool newRecord;
        public string gunsFired = "";       // trigger pulls per gun, e.g. "rifle=120;shotgun=8" (balance)
        public string specialsUsed = "";    // e.g. "hook=14;budding=3"          // step 2.3: what the body beat you with most (killer_t, phagocytosis, antibody, physical...)
        public bool sepsisRouteFound;

        // Defense mode (design 14). Empty (0) in attack matches.
        public int virusesKilled;
        public int energySpent;
        public int healthyEndPercent;     // how much of the airway lining was healthy at the end
        public int healthyLowestPercent;  // the lowest it got during the match
        public int carryDay;              // the day the first sample reached the lymph node (0 = never)
        public int samplesCarried;        // virus forms carried to the lymph node
        public int feverSeconds;
        public bool antibioticUsed;
        public string gunsOpen;           // attack: the guns open at the end, e.g. "1;2;4" (8.6 unlocks)
        public int fpsAverage;            // frames per second over the match (roadmap #18)
        public int fpsLow;                // the "1% low": how slow the slowest frames were
        public string graphics;           // the Graphics setting: Low / Medium / High
        public int handWashes;            // norovirus: times Ali washed his hands while you were on them
        public int washedOff;             // norovirus: viruses the washing took off
        public int vomits;                // norovirus: times Ali threw up
    }

    [Serializable]
    public class MatchRecordList
    {
        public List<MatchRecord> matches = new List<MatchRecord>();
    }
}
