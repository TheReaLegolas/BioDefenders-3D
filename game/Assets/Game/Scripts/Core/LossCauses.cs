using System.Collections.Generic;
using UnityEngine;

namespace PathogenCommander
{
    /// <summary>
    /// Counts what the body used to beat you, so a loss ends with a one-sentence reason that teaches
    /// (design doc section 13, "Defeat line"). GameSession adds the sentence to the loss reason.
    /// </summary>
    [RequireComponent(typeof(GameSession))]
    public class LossCauses : MonoBehaviour
    {
        public static LossCauses Instance { get; private set; }

        readonly Dictionary<DamageType, int> virusesLost = new Dictionary<DamageType, int>();
        int factoriesLostToKillerT;

        /// <summary>The main cause, for the match record: "killer_t", "phagocytosis", "antibody", "physical"... or "".</summary>
        public string MainCauseId { get; private set; } = "";

        void Awake() => Instance = this;
        void OnDestroy() { if (Instance == this) Instance = null; }

        void OnEnable()
        {
            EventBus.Subscribe<UnitDied>(OnUnitDied);
            EventBus.Subscribe<CellDestroyed>(OnCellDestroyed);
        }

        void OnDisable()
        {
            EventBus.Unsubscribe<UnitDied>(OnUnitDied);
            EventBus.Unsubscribe<CellDestroyed>(OnCellDestroyed);
        }

        void OnUnitDied(UnitDied e)
        {
            if (e.unit == null || e.unit.Team != Team.Red) return;
            virusesLost.TryGetValue(e.cause, out int n);
            virusesLost[e.cause] = n + 1;
        }

        void OnCellDestroyed(CellDestroyed e)
        {
            if (e.cause == DamageType.KillerT) factoriesLostToKillerT++;
        }

        /// <summary>
        /// One sentence on why the body won, with the biology behind it, or "" if nothing stands out.
        /// Losing factories to killer T cells counts extra: each infected cell would have made many viruses.
        /// </summary>
        public string Sentence()
        {
            DamageType top = DamageType.Physical;
            int topCount = 0;
            foreach (var kv in virusesLost)
                if (kv.Value > topCount && kv.Key != DamageType.Infection) { top = kv.Key; topCount = kv.Value; }

            if (factoriesLostToKillerT > 0 && factoriesLostToKillerT * 5 >= topCount)
            {
                MainCauseId = "killer_t";
                return "Killer T cells destroyed your factories: infected cells are their targets.";
            }
            if (topCount == 0) { MainCauseId = ""; return ""; }
            MainCauseId = top.ToString().ToLowerInvariant();
            return top switch
            {
                DamageType.Phagocytosis => "Macrophages swallowed most of your viruses: eating microbes whole (phagocytosis) is their job.",
                DamageType.Antibody => "Antibodies got most of your viruses: they stick to the virus's surface so it can't get into a cell.",
                DamageType.KillerT => "Killer T cells destroyed your factories: infected cells are their targets.",
                DamageType.Physical => "Neutrophils and their granules wore your army down: they are the first to arrive, and they come in huge numbers.",
                _ => "",
            };
        }
    }
}
