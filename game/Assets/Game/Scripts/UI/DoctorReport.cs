using System.Collections.Generic;

namespace PathogenCommander
{
    /// <summary>
    /// The doctor's report on the end screen (design doc section 13): "What really happened in this match?" in 3 lines.
    /// 1. How far the infection got. 2. What the body did. 3. One real flu fact tied to how you played.
    /// Facts are listed in docs/biology_to_check.md (83-92).
    /// </summary>
    public static class DoctorReport
    {
        /// <summary>A real-world fact for each flu mutation (id → line). The last one you bought is used.</summary>
        static readonly Dictionary<string, string> MutationFacts = new Dictionary<string, string>
        {
            ["mutant_virus"] = "Real flu keeps changing its surface shape (antigenic drift). That's why the flu vaccine is updated every year.",
            ["second_drift"] = "Real flu keeps changing its surface shape (antigenic drift). That's why the flu vaccine is updated every year.",
            ["ns1"] = "Real flu uses NS1 too: blocking the interferon alarm buys the virus time before the body reacts.",
            ["neuraminidase"] = "Flu medicines such as oseltamivir block neuraminidase, so new viruses stay stuck on the cell they came from.",
            ["quick_release"] = "Flu medicines such as oseltamivir block neuraminidase, so new viruses stay stuck on the cell they came from.",
            ["pb1_f2"] = "PB1-F2 is a real flu protein that can kill immune cells. Some studies link it to more severe illness.",
            ["faster_copying"] = "A flu-infected cell starts releasing new viruses within hours. That's one reason flu can hit so suddenly.",
            ["burst_copying"] = "A flu-infected cell starts releasing new viruses within hours. That's one reason flu can hit so suddenly.",
            ["deep_lung_grip"] = "Human flu mostly grabs receptors in the nose and throat. Bird flu prefers receptors deep in the lungs: it makes people sicker, but spreads between people less easily.",
            ["armour_m1"] = "M1 is the most common protein in a flu particle: it holds the particle's shape from the inside.",
            ["armour_glycan"] = "Over the years, real flu has added sugar chains to its hemagglutinin, one of the ways it hides from antibodies.",
            // Norovirus (step 6, facts 131-134).
            ["noro_variant"] = "A new norovirus variant spreads around the world every few years. That's one reason you can catch norovirus again and again.",
            ["noro_fast"] = "Norovirus works fast: people usually get sick 12 to 48 hours after swallowing it.",
            ["noro_bile"] = "Scientists found that some norovirus strains need bile to grow in lab-grown gut tissue. That's part of why it took decades to grow it in a lab at all.",
            ["noro_hbga"] = "Norovirus grabs sugars called HBGAs on gut cells. Some people don't make these sugars in their gut and resist many norovirus strains.",
            ["noro_ifn"] = "Norovirus proteins can slow down what an infected cell sends out, which may also weaken its alarm signals.",
            ["noro_capsid"] = "Norovirus can survive on surfaces for days to weeks, and many cleaning sprays don't kill it. Bleach does.",
            ["noro_p2"] = "The P2 tip of the norovirus shell is where antibodies grab, and it's the part that changes most between variants.",
            ["armour_pax"] = "With PA-X, real flu shuts down the infected cell's own protein making, which weakens the cell's alarm.",
        };

        public static string[] Lines(MatchRecord r)
        {
            if (r == null) return new string[0];
            var cfg = GameSession.Instance != null ? GameSession.Instance.Config : null;
            string microbe = cfg != null ? cfg.microbeName : "flu";
            string place = string.IsNullOrEmpty(r.furthestRegion) ? (cfg != null ? cfg.doctorPlace : "airway") : r.furthestRegion.ToLowerInvariant();
            string cells = r.cellsInfected == 1 ? "1 cell" : $"{r.cellsInfected} cells";

            string first = r.result == "win"
                ? $"Your {microbe} infected {cells} and reached the {place}. {(cfg != null ? cfg.doctorWinEnd : "")}"
                : r.result == "loss"
                    ? $"Your {microbe} infected {cells} and got as far as the {place} before Ali's body cleared it."
                    : $"Your {microbe} infected {cells} and got as far as the {place}.";

            string second;
            if (r.factoriesDestroyedByKillerT > 0 && r.dendriticCellsEscaped > 0)
                second = $"Dendritic cells reached the lymph node {Times(r.dendriticCellsEscaped)}, and the killer T cells that came next destroyed {r.factoriesDestroyedByKillerT} infected cells.";
            else if (r.factoriesDestroyedByKillerT > 0)
                second = $"Killer T cells destroyed {r.factoriesDestroyedByKillerT} infected cells: the targeted defence had learned your shape.";
            else if (r.antibioticEventSeen)
                second = "The doctor gave antibiotics, and nothing happened to you: antibiotics kill bacteria, not viruses.";
            else if (r.dendriticCellsCaught > 0)
                second = $"You caught {Times(r.dendriticCellsCaught, "dendritic cell")} before the lymph node, so the body learned your shape later.";
            else
                second = "Mostly the fast, general defence fought you (neutrophils and macrophages). The targeted defence hadn't arrived yet.";

            string third = null;
            for (int i = r.mutationsBought.Count - 1; i >= 0 && third == null; i--)
                MutationFacts.TryGetValue(r.mutationsBought[i], out third);
            if (third == null)
                third = cfg == null ? "" : r.vaccinated ? cfg.doctorPreventionLine : cfg.doctorRecoveryLine;

            return new[] { first, second, third };
        }

        static string Times(int n) => n == 1 ? "once" : $"{n} times";
        static string Times(int n, string what) => n == 1 ? $"1 {what}" : $"{n} {what}s";
    }
}
