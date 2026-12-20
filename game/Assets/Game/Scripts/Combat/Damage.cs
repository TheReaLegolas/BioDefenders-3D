using UnityEngine;

namespace PathogenCommander
{
    /// <summary>One hit: how much, what kind, and (for antibodies) which form it was made for.</summary>
    public struct DamageInfo
    {
        public DamageType type;
        public float amount;
        /// <summary>Antibody hits only: the form these antibodies recognise.</summary>
        public UnitDefinition antibodyForm;
        /// <summary>Who hit (may be null for global events like fever).</summary>
        public Object source;

        public DamageInfo(DamageType type, float amount, Object source = null, UnitDefinition antibodyForm = null)
        {
            this.type = type;
            this.amount = amount;
            this.source = source;
            this.antibodyForm = antibodyForm;
        }
    }

    /// <summary>Anything that can be hurt: units, the commander, body cells.</summary>
    public interface IDamageable
    {
        Team Team { get; }
        bool IsAlive { get; }
        Vector3 Position { get; }
        /// <summary>The target's own resistance to this hit (0 = immune). The shared rules are added by Damage.Deal.</summary>
        float ResistanceMultiplier(in DamageInfo hit);
        /// <summary>Apply damage that has already been scaled. Returns true if this hit killed it.</summary>
        bool TakeDamage(float amount, in DamageInfo hit);
    }

    /// <summary>
    /// THE shared damage function (design doc section 15, contract 1).
    /// Every attack in the game goes through Damage.Deal, so every rule about
    /// "what hurts what" lives in one place and is easy to check against real biology.
    /// </summary>
    public static class Damage
    {
        /// <summary>Returns the damage actually dealt (after resistances).</summary>
        public static float Deal(IDamageable target, DamageInfo hit)
        {
            if (target == null || !target.IsAlive || hit.amount <= 0f) return 0f;

            float multiplier = target.ResistanceMultiplier(hit);

            // Antibodies are specific (section 9.2): they hit the form they were made for very hard
            // and every other form only weakly. This is why the mutant virus gets past them.
            if (hit.type == DamageType.Antibody && target is Unit unit && hit.antibodyForm != null
                && unit.Definition != hit.antibodyForm)
            {
                var rules = GameSession.Instance != null ? GameSession.Instance.Config.rules : null;
                multiplier *= rules != null ? rules.antibodyOffTargetMultiplier : 0.1f;
            }

            // Glycan shield (armour): sugar chains on the virus surface hide it from antibodies.
            if (hit.type == DamageType.Antibody && target.Team == Team.Red && GameSession.Instance != null)
                multiplier *= GameSession.Instance.Mods.AntibodyFactor;

            float final = hit.amount * multiplier;
            if (final <= 0f) return 0f;
            target.TakeDamage(final, hit);
            return final;
        }
    }
}
