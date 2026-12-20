using UnityEngine;

namespace PathogenCommander
{
    /// <summary>
    /// One choice in a microbe's mutation tree (design doc section 8.4).
    /// Bought with mutation points during the calm between waves.
    /// Effects add up across everything you own (see <see cref="MutationModifiers"/>), and apply to
    /// units and cells that already exist, so a choice is always noticeable (section 3.8).
    /// Every effect here must match real biology: list new ones in docs/biology_to_check.md.
    /// </summary>
    /// <summary>The columns of the mutation screen. Auto picks one from the effects.</summary>
    public enum MutationCategory { Auto, Copying, GettingThrough, Hiding, FightingBack, Weapons, Armour }

    [CreateAssetMenu(menuName = "Pathogen Commander/Mutation", fileName = "New mutation")]
    public class MutationDefinition : ScriptableObject
    {
        public string displayName = "Mutation";
        public string id = "mutation";
        [Tooltip("One short line on the card (about 6 words). Empty = the first sentence of the description.")]
        public string shortText = "";
        [Tooltip("The full explanation, shown when the mouse is over the card.")]
        [TextArea(2, 4)] public string description = "";
        public MutationCategory category = MutationCategory.Auto;
        [Tooltip("Picture on the card (optional; a placeholder for the category is drawn until there is art).")]
        public Texture2D icon;
        public int cost = 1;
        [Tooltip("Must be bought first (optional).")]
        public MutationDefinition requires;
        [Tooltip("Can't be owned together with this one (optional).")]
        public MutationDefinition excludes;

        [Header("Effects")]
        [Tooltip("Unlocks this weapon for the commander (section 8.6).")]
        public WeaponKind unlocksWeapon = WeaponKind.None;
        [Tooltip("Unlocks this form for firing (e.g. the mutant virus).")]
        public UnitDefinition unlocksForm;
        [Tooltip("Infected cells release viruses this much faster (0.25 = 25% faster).")]
        public float factorySpeedBonus;
        [Tooltip("The first virus leaves an infected cell this much sooner (0.5 = half the wait).")]
        public float firstReleaseBonus;
        [Tooltip("Extra viruses every infected cell releases before it bursts.")]
        public int extraReleases;
        [Tooltip("Extra viruses released by infected cells in deep-lung regions only.")]
        public int extraReleasesDeepLung;
        [Tooltip("Mucus pushes your units this much less (0.5 = half).")]
        public float mucusResistance;
        [Tooltip("Interferon warnings from infected cells are this much weaker (0.5 = half the radius and time).")]
        public float interferonBlock;
        [Tooltip("A macrophage that swallows one of your viruses takes this much damage.")]
        public float damageToPhagocytes;

        [Header("Armour (playtest 6)")]
        [Tooltip("Extra health for the commander.")]
        public float commanderHealthBonus;
        [Tooltip("Your viruses get this much more health (0.25 = +25%).")]
        public float unitHealthBonus;
        [Tooltip("Antibodies (and plasma cell shots) hurt you and your viruses this much less (0.4 = 40% less).")]
        public float antibodyShield;
        [Tooltip("Immune cells notice you and your viruses from this much closer (0.3 = 30% closer).")]
        public float stealth;
    }

    public static class MutationInfo
    {
        public static MutationCategory CategoryOf(MutationDefinition m)
        {
            if (m.category != MutationCategory.Auto) return m.category;
            if (m.unlocksWeapon != WeaponKind.None) return MutationCategory.Weapons;
            if (m.commanderHealthBonus > 0f || m.unitHealthBonus > 0f || m.antibodyShield > 0f || m.stealth > 0f) return MutationCategory.Armour;
            if (m.damageToPhagocytes > 0f) return MutationCategory.FightingBack;
            if (m.unlocksForm != null || m.interferonBlock > 0f) return MutationCategory.Hiding;
            if (m.mucusResistance > 0f || m.extraReleasesDeepLung > 0) return MutationCategory.GettingThrough;
            return MutationCategory.Copying;
        }

        public static string Short(MutationDefinition m)
        {
            if (!string.IsNullOrEmpty(m.shortText)) return m.shortText;
            var d = m.description ?? "";
            int dot = d.IndexOf(". ");
            return dot > 0 ? d.Substring(0, dot + 1) : d;
        }

        public static string Title(MutationCategory c) => c switch
        {
            MutationCategory.Copying => "Copying",
            MutationCategory.GettingThrough => "Getting through",
            MutationCategory.Hiding => "Hiding",
            MutationCategory.FightingBack => "Fighting back",
            MutationCategory.Weapons => "Weapons",
            MutationCategory.Armour => "Armour",
            _ => "Other",
        };

        public static string Subtitle(MutationCategory c) => c switch
        {
            MutationCategory.Copying => "make more viruses",
            MutationCategory.GettingThrough => "pass the body's barriers",
            MutationCategory.Hiding => "dodge the alarm and antibodies",
            MutationCategory.FightingBack => "hurt immune cells",
            MutationCategory.Weapons => "flu proteins in your arm",
            MutationCategory.Armour => "take more hits",
            _ => "",
        };

        public static Color ColorOf(MutationCategory c) => c switch
        {
            MutationCategory.Copying => new Color(0.95f, 0.45f, 0.75f),
            MutationCategory.GettingThrough => new Color(0.45f, 0.8f, 0.95f),
            MutationCategory.Hiding => new Color(0.6f, 0.95f, 0.5f),
            MutationCategory.FightingBack => new Color(1f, 0.6f, 0.3f),
            MutationCategory.Weapons => new Color(1f, 0.85f, 0.35f),
            MutationCategory.Armour => new Color(0.75f, 0.7f, 1f),
            _ => Color.gray,
        };
    }

    /// <summary>The sum of all owned mutations. Read through GameSession.Instance.Mods.</summary>
    public class MutationModifiers
    {
        public float factorySpeedBonus, firstReleaseBonus, mucusResistance, interferonBlock, damageToPhagocytes;
        public float commanderHealthBonus, unitHealthBonus, antibodyShield, stealth;
        public int extraReleases, extraReleasesDeepLung;

        public void Add(MutationDefinition m)
        {
            factorySpeedBonus += m.factorySpeedBonus;
            firstReleaseBonus += m.firstReleaseBonus;
            extraReleases += m.extraReleases;
            extraReleasesDeepLung += m.extraReleasesDeepLung;
            mucusResistance += m.mucusResistance;
            interferonBlock += m.interferonBlock;
            damageToPhagocytes += m.damageToPhagocytes;
            commanderHealthBonus += m.commanderHealthBonus;
            unitHealthBonus += m.unitHealthBonus;
            antibodyShield += m.antibodyShield;
            stealth += m.stealth;
        }

        /// <summary>Multiplier on antibody damage to the red team (glycan shield).</summary>
        public float AntibodyFactor => Mathf.Clamp(1f - antibodyShield, 0.1f, 1f);
        /// <summary>Multiplier on how far immune cells notice the red team (PA-X).</summary>
        public float NoticeFactor => Mathf.Clamp(1f - stealth, 0.3f, 1f);

        public float FactorySpeed => 1f + Mathf.Max(0f, factorySpeedBonus);
        public float FirstReleaseFactor => Mathf.Clamp(1f - firstReleaseBonus, 0.1f, 1f);
        public float MucusFactor => Mathf.Clamp01(1f - mucusResistance);
        public float InterferonFactor => Mathf.Clamp01(1f - interferonBlock);
    }
}
