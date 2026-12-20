using System.Collections.Generic;
using UnityEditor;

namespace PathogenCommander.EditorTools
{
    /// <summary>
    /// The longer teaching texts (design doc section 13), in one place so the biology teacher can read them together.
    /// The setup menus call this; it only fills texts that are still empty, so the team's edits in the Inspector stay.
    /// Every fact here is listed in docs/biology_to_check.md (facts 65-73 and 93-99).
    /// </summary>
    public static class TeachingTexts
    {
        /// <summary>Unit formId → the "field notes" card shown in the calm and in the encyclopedia.</summary>
        static readonly Dictionary<string, string> UnitLong = new Dictionary<string, string>
        {
            ["flu_normal"] =
                "The influenza (flu) virus is a tiny particle: its genes (8 pieces of RNA) wrapped in a fatty envelope studded with two proteins, " +
                "hemagglutinin (HA) and neuraminidase (NA). On its own it can't do anything. It has to get into a cell, which then makes the copies.",
            ["flu_mutant"] =
                "A flu virus whose surface proteins changed a little, through small mistakes when its genes were copied. " +
                "Antibodies made for the old shape fit it badly, so it can slip past them. This is called antigenic drift.",
            ["flu_drifted"] =
                "More small changes piled up: a shape the body's antibodies barely know. Flu drifts like this every year, " +
                "which is why you can catch flu again and why the flu vaccine is updated every year.",
            ["neutrophil"] =
                "Neutrophils are the most common white blood cells in the blood, and the first to arrive when tissue sends out alarm signals. " +
                "They swallow microbes, release granules full of killing chemicals, and can throw out a web of their own DNA (a NET) that traps microbes. " +
                "They live only a short time: dead neutrophils are a big part of pus.",
            ["macrophage"] =
                "Macrophages (\"big eaters\") grow from monocytes that leave the blood and settle in the tissue. " +
                "They swallow viruses, bacteria and dead cells whole and digest them: this is phagocytosis. " +
                "They also send out signals (cytokines) that call more immune cells to the place of infection.",
            ["alveolar_macrophage"] =
                "Alveolar macrophages live in the air sacs (alveoli) of the lungs. They are already there before any infection, " +
                "cleaning up dust, microbes and dead cells from the air you breathe in. In flu, they are among the first cells to fight the virus deep in the lungs.",
            ["boss_alveolar_macrophage"] =
                "A real alveolar macrophage is only about 20 micrometres across (a fiftieth of a millimetre): the giant is a game boss. " +
                "But what it does is real. Alveolar macrophages swallow viruses in the air sacs and release signals that call neutrophils into the lungs.",
            ["killer_t"] =
                "Killer T cells (CD8 T cells) are part of adaptive immunity: in a first infection they only arrive after the body has learned the virus, several days in. " +
                "They don't attack free viruses. An infected cell shows pieces of the virus on its surface; the killer T cell recognises them and makes that cell destroy itself, " +
                "so it can't make any more viruses.",
            ["antibody"] =
                "Antibodies are Y-shaped proteins made by plasma cells. Each kind fits one shape, such as a spot on the virus's hemagglutinin. " +
                "They stick to viruses so they can't get into cells, and mark them for other immune cells to eat. " +
                "That is why a virus whose shape has changed can escape antibodies made for the old shape.",
            ["plasma_cell"] =
                "When a B cell meets the shape its antibody fits, it multiplies, and many of its copies become plasma cells. " +
                "A plasma cell is an antibody factory that can release thousands of antibodies every second. " +
                "Getting there takes days, which is why antibodies come late in a first infection.",
            ["mast_cell"] =
                "Mast cells sit in tissue close to the surface, like the lining of the airway. They are packed with granules of histamine and other signals. " +
                "When they release them, small blood vessels leak and the tissue swells, so more immune cells and fluid can get in. " +
                "Mast cells are also the cells behind allergy symptoms.",
            ["dendritic_cell"] =
                "Dendritic cells are the messengers between the fast, general defence and the slower, targeted one. " +
                "They pick up pieces of the virus in the airway and travel to a lymph node, where they show the pieces to T cells. " +
                "Only then can killer T cells and antibodies against this virus be made. A real body has very many of them, so catching one would only slow it down a little.",
        };

        /// <summary>Defense mode's short cards (design 14), from the immune system's side. Facts 100-108 in biology_to_check.md.</summary>
        static readonly Dictionary<string, string> DefenseShort = new Dictionary<string, string>
        {
            ["flu_normal"] = "Flu virus. It wants to get into a cell: inside, the cell makes hundreds of new viruses. Stop it before it gets in.",
            ["flu_mutant"] = "Changed flu. Its surface is a little different, so antibodies made for the normal flu fit it badly.",
            ["flu_drifted"] = "Drifted flu. Even more changes: antibodies barely know it. Killer T cells and the innate cells still work.",
            ["neutrophil"] = "Your neutrophils. Fast and many, they attack viruses at once, but they don't live long. New ones come from the blood every day.",
            ["macrophage"] = "Your macrophages. Slow, but they swallow viruses whole and keep going.",
            ["alveolar_macrophage"] = "Alveolar macrophages. They live in the air sacs and guard them on their own.",
            ["killer_t"] = "Your killer T cells. They find infected cells and destroy them, so those cells stop making viruses. The body loses those cells for a while.",
            ["antibody"] = "Your antibodies. They grab one shape of virus very hard. A flu that changed its shape slips past.",
        };

        [MenuItem("Pathogen Commander/Teaching/Fill in empty teaching texts", priority = 40)]
        public static void FillAll()
        {
            int n = FillUnitCards();
            AssetDatabase.SaveAssets();
            UnityEngine.Debug.Log($"[Teaching] Filled {n} empty field-notes texts.");
        }

        /// <summary>Fills longCardText on every unit asset that has none yet. Returns how many it filled.</summary>
        public static int FillUnitCards()
        {
            int filled = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:UnitDefinition"))
            {
                var u = AssetDatabase.LoadAssetAtPath<UnitDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                if (u == null) continue;
                bool changed = false;
                if (string.IsNullOrEmpty(u.longCardText) && UnitLong.TryGetValue(u.formId, out var text)) { u.longCardText = text; changed = true; filled++; }
                if (string.IsNullOrEmpty(u.defenseCardText) && DefenseShort.TryGetValue(u.formId, out var shortText)) { u.defenseCardText = shortText; changed = true; filled++; }
                if (changed) EditorUtility.SetDirty(u);
            }
            return filled;
        }
    }
}
