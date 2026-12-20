using System;
using System.Collections.Generic;
using UnityEngine;

namespace PathogenCommander
{
    public enum ImmuneBehavior
    {
        /// <summary>Not an immune cell (a pathogen unit).</summary>
        None,
        /// <summary>Macrophage: swallows any pathogen it reaches, then digests for a moment.</summary>
        Phagocyte,
        /// <summary>Neutrophil: fast, short-lived, attacks free pathogens (and the commander).</summary>
        Attacker,
        /// <summary>Killer T cell: ignores free units and destroys infected cells (your factories).</summary>
        KillerT,
        /// <summary>Antibodies: lock onto one form; hit it very hard, others weakly.</summary>
        Antibody,
        /// <summary>Keeps its distance from the commander and only fights with its attack (plasma cell, mast cell).</summary>
        Shooter,
        /// <summary>Dendritic cell: grabs a piece of the virus and runs to the lymph node (section 12.3). Catch it!</summary>
        Carrier,
    }

    /// <summary>
    /// How an immune cell fights the commander, shooter style (playtest 6). Each one is based on what the real cell does.
    /// </summary>
    public enum EnemyAttack
    {
        None,
        /// <summary>Neutrophil: a short-range burst of granules (shotgun), and sometimes a NET that slows you.</summary>
        GranuleBurst,
        /// <summary>Plasma cell: aims (a line shows it), then fires a fast antibody shot from far away (sniper).</summary>
        AntibodySniper,
        /// <summary>Mast cell: lobs a histamine blob that bursts where it lands and throws you back (grenade).</summary>
        HistamineBlast,
        /// <summary>Macrophage: grabs you and holds you while it tries to swallow you (tank). Hit it to get free.</summary>
        Grab,
        /// <summary>Killer T cell: dashes to an infected cell and kills it fast (assassin of your factories).</summary>
        Assassin,
    }

    [Serializable]
    public struct DamageMultiplier
    {
        public DamageType type;
        [Tooltip("0 = immune, 1 = normal, 2 = double damage.")]
        public float multiplier;
    }

    /// <summary>
    /// Everything about one kind of unit, as data (design doc section 15, contract 5).
    /// One asset per form: "Flu virus", "Mutant flu virus", "Macrophage", ...
    /// Create more with Assets → Create → Pathogen Commander → Unit.
    /// </summary>
    [CreateAssetMenu(menuName = "Pathogen Commander/Unit", fileName = "New unit")]
    public class UnitDefinition : ScriptableObject
    {
        [Header("Identity (unit tags, contract 2)")]
        public string displayName = "Unit";
        [Tooltip("Short id used in logs and for antibody matching, e.g. \"flu_normal\".")]
        public string formId = "unit";
        public Team team = Team.Red;
        public MicrobeType microbeType = MicrobeType.Virus;

        [Header("Look (placeholder until real models)")]
        public Color color = Color.white;
        public float size = 0.6f;
        [Tooltip("Optional model. If empty, a coloured sphere is used.")]
        public GameObject modelPrefab;

        [Header("Body")]
        public float maxHealth = 10f;
        public float moveSpeed = 6f;
        [Tooltip("How much each damage type hurts this unit. Types not listed do normal damage.")]
        public List<DamageMultiplier> damageMultipliers = new List<DamageMultiplier>();

        [Header("Pathogen (red team)")]
        [Tooltip("Viruses: can infect a healthy body cell, which then releases new units of this same form.")]
        public bool infectsCells = true;
        [Tooltip("How far a landed unit looks for a cell to infect.")]
        public float seekRadius = 14f;
        public float infectRange = 2.2f;
        [Tooltip("Shown on the HUD and in the shop.")]
        public bool startsUnlocked = true;
        [Tooltip("Shown when the player selects a locked form.")]
        public string lockedReason = "Locked.";

        [Header("Immune cell (blue team)")]
        public ImmuneBehavior behavior = ImmuneBehavior.None;
        public DamageType damageType = DamageType.Physical;
        public float damage = 5f;
        public float attackRange = 1.9f;
        public float attackCooldown = 0.8f;
        [Tooltip("How far it notices targets.")]
        public float aggroRadius = 14f;
        [Tooltip("Phagocytes: seconds spent digesting after a meal.")]
        public float digestTime = 0.6f;
        [Tooltip("Seconds before it dies on its own. 0 = lives until killed. (Neutrophils are short-lived.)")]
        public float lifetime = 0f;
        [Tooltip("Damage dealt to the commander per hit (0 = ignores the commander).")]
        public float commanderDamage = 0f;
        [Tooltip("Bosses aren't one-shot by the PB1-F2 slam.")]
        public bool isBoss;
        [Tooltip("Mutation points for killing this immune cell (they add up; 1 point = 1).")]
        public float pointsOnKill = 0.25f;

        [Header("Fighting the commander (playtest 6)")]
        public EnemyAttack attack = EnemyAttack.None;
        [Tooltip("How close the commander must be for the attack.")]
        public float attackReach = 12f;
        [Tooltip("Seconds of warning (glow, aim line) before the attack.")]
        public float attackWindup = 0.5f;
        [Tooltip("Seconds between attacks.")]
        public float attackRecharge = 3f;
        [Tooltip("Damage of one shot / the blast / per second while grabbing.")]
        public float shotDamage = 6f;
        public float shotSpeed = 25f;
        [Tooltip("Shots per attack (granule burst).")]
        public int shotCount = 1;
        [Tooltip("Spread of the shots, in degrees.")]
        public float shotSpread = 0f;
        [Tooltip("Histamine blast: radius and how hard it throws you.")]
        public float blastRadius = 4f;
        public float blastKnockback = 12f;
        [Tooltip("Neutrophil NET: chance per attack to throw a net instead, its radius, seconds, and how much it slows (0.4 = 40% speed).")]
        public float netChance = 0f;
        public float netRadius = 3.5f;
        public float netDuration = 6f;
        public float netSlow = 0.4f;
        [Tooltip("Macrophage grab: seconds it holds you.")]
        public float grabSeconds = 2f;
        [Tooltip("Killer T: speed while dashing to an infected cell (x normal).")]
        public float dashMultiplier = 2.2f;
        [Tooltip("Bosses: calls in these cells from time to time (macrophages send signals that bring neutrophils).")]
        public UnitDefinition summonUnit;
        public int summonCount = 3;
        public float summonInterval = 14f;
        [HideInInspector] public int dataVersion;

        [Header("Teaching")]
        [Tooltip("1-2 sentences shown in a corner the first time this unit appears. Never pauses the game.")]
        [TextArea(2, 4)] public string cardText = "";
        [Tooltip("2-4 sentences: what the cell really is and does. Shown during the next calm after you first meet it, and in the encyclopedia.")]
        [TextArea(3, 6)] public string longCardText = "";
        [Tooltip("Defense mode's short card (1-2 sentences), from the immune system's side. Filled by the setup menu where empty.")]
        [TextArea(2, 4)] public string defenseCardText = "";

        public float MultiplierFor(DamageType type)
        {
            foreach (var m in damageMultipliers)
                if (m.type == type) return m.multiplier;
            return 1f;
        }
    }
}
