using UnityEngine;

namespace PathogenCommander
{
    /// <summary>
    /// A unit of the immune system (design doc section 9). What it does depends on its definition's behaviour:
    /// - Phagocyte (macrophage): swallows any pathogen it reaches, then digests for a moment.
    /// - Attacker (neutrophil): fast, short-lived, hits free pathogens and the commander.
    /// - KillerT: ignores free units and destroys infected cells (your factories).
    /// - Antibody: locks onto one form; hits it very hard and other forms only weakly (see Damage.Deal).
    /// With nothing in reach, it heads for the infection, because the body sends its cells where the trouble is.
    /// </summary>
    public class ImmuneCell : Unit
    {
        /// <summary>Antibodies only: the form they were made for. Null = follow the body's current lock.</summary>
        public UnitDefinition FixedAntibodyForm;
        /// <summary>True for cells that belong to the current wave (the wave ends when they are gone).</summary>
        public bool PartOfWave;
        /// <summary>Resident cells (e.g. alveolar macrophages) stay in their home region.</summary>
        public Region Home;
        Vector3 homePoint;

        IDamageable target;
        float busyUntil, nextThink, dieAt;

        public override void Init(UnitDefinition definition, float healthMultiplier)
        {
            base.Init(definition, healthMultiplier);
            dieAt = definition.lifetime > 0f ? Time.time + definition.lifetime * Random.Range(0.85f, 1.15f) : float.MaxValue;
            nextThink = Time.time + Random.value * 0.3f;
            homePoint = transform.position;
        }

        public UnitDefinition AntibodyForm => FixedAntibodyForm != null ? FixedAntibodyForm
            : (GameSession.Instance != null ? GameSession.Instance.AntibodyTarget : null);

        void Update()
        {
            if (!IsAlive) return;

            if (Time.time >= dieAt)
            {
                // Neutrophils are short-lived (section 9.1).
                Remove();
                Effects.Pop(transform.position, Definition.color * 0.6f, Definition.size * 0.7f);
                return;
            }

            if (knockback.sqrMagnitude > 0.01f)
            {
                if (AgentReady) agent.Move(knockback * Time.deltaTime);
                knockback = Vector3.MoveTowards(knockback, Vector3.zero, 40f * Time.deltaTime);
            }

            if (Time.time < busyUntil) { Stop(); return; }

            if (Time.time >= nextThink)
            {
                nextThink = Time.time + 0.3f;
                target = FindTarget();
                if (target != null) MoveTo(target.Position);
                else Roam();
            }

            if (target == null || !target.IsAlive) return;

            float reach = Definition.attackRange + (target is HostCell ? 0.8f : 0f);
            if ((target.Position - transform.position).sqrMagnitude > reach * reach) return;
            Attack(target);
        }

        IDamageable FindTarget()
        {
            // Decoy particles (gun 4) carry the same surface proteins, so every cell that goes for free viruses
            // goes for them first. Killer T cells don't: they look for infected cells.
            if (Definition.behavior != ImmuneBehavior.KillerT && GameSession.Instance != null)
            {
                var decoy = PathogenUnit.NearestDecoy(transform.position, GameSession.Instance.Weapons.decoyLureRadius);
                if (decoy != null && (Home == null || Home.Contains(decoy.Position))) return decoy;
            }
            var t = FindTargetAnywhere();
            // Residents only chase what is inside their home region.
            if (t != null && Home != null && !Home.Contains(t.Position)) return null;
            return t;
        }

        IDamageable FindTargetAnywhere()
        {
            var pos = transform.position;
            float r = Definition.aggroRadius;
            switch (Definition.behavior)
            {
                case ImmuneBehavior.KillerT:
                    // Killer T cells recognise infected cells, not free viruses.
                    return HostCell.NearestInfected(pos, r);

                case ImmuneBehavior.Antibody:
                {
                    var form = AntibodyForm;
                    IDamageable best = form != null ? Nearest<Unit>(Unit.Red, pos, r, u => u.Definition == form) : null;
                    // Nothing of their form nearby: they still stick to anything (weakly).
                    return best ?? Nearest<Unit>(Unit.Red, pos, r * 0.5f, NotFlying);
                }

                case ImmuneBehavior.Attacker:
                {
                    IDamageable unit = Nearest<Unit>(Unit.Red, pos, r, NotFlying);
                    var c = Commander.Instance;
                    if (Definition.commanderDamage > 0f && c != null && c.IsAlive)
                    {
                        float dc = (c.Position - pos).sqrMagnitude;
                        float du = unit != null ? (unit.Position - pos).sqrMagnitude : float.MaxValue;
                        if (dc < r * r && dc < du) return c;
                    }
                    return unit;
                }

                default: // Phagocyte
                    return Nearest<Unit>(Unit.Red, pos, r, NotFlying);
            }
        }

        static bool NotFlying(Unit u) => !(u is PathogenUnit p) || p.Current != PathogenUnit.State.Flying;

        void Attack(IDamageable t)
        {
            if (t is Commander)
            {
                Damage.Deal(t, new DamageInfo(Definition.damageType, Definition.commanderDamage, this));
            }
            else if (Definition.behavior == ImmuneBehavior.Antibody)
            {
                Damage.Deal(t, new DamageInfo(DamageType.Antibody, Definition.damage, this, AntibodyForm));
            }
            else
            {
                Damage.Deal(t, new DamageInfo(Definition.damageType, Definition.damage, this));
                // PB1-F2 mutation: the flu protein harms the immune cell that takes the virus in.
                var session = GameSession.Instance;
                if (Definition.behavior == ImmuneBehavior.Phagocyte && t is PathogenUnit && session != null
                    && session.Mods.damageToPhagocytes > 0f)
                    Damage.Deal(this, new DamageInfo(DamageType.Physical, session.Mods.damageToPhagocytes, t as Object));
            }

            busyUntil = Time.time + (Definition.behavior == ImmuneBehavior.Phagocyte ? Definition.digestTime : Definition.attackCooldown);
            if (!t.IsAlive) target = null;
        }

        /// <summary>Hit by the commander's melee: drop the target, stop for a moment, get pushed back.</summary>
        public void Stagger(float seconds, Vector3 push)
        {
            busyUntil = Mathf.Max(busyUntil, Time.time + seconds);
            nextThink = busyUntil;
            target = null;
            StaggeredUntil = busyUntil;
            knockback = push * 5f;   // slides about 'push' metres over a quarter second
        }

        Vector3 knockback;

        /// <summary>For the HUD/visuals: the cell is dazed until this time.</summary>
        public float StaggeredUntil { get; private set; }

        void Roam()
        {
            var pos = transform.position;
            if (Home != null)
            {
                // Residents patrol around where they live.
                if (!AgentReady || agent.remainingDistance < 1f)
                    MoveTo(homePoint + new Vector3(Random.Range(-5f, 5f), 0f, Random.Range(-5f, 5f)));
                return;
            }
            // Head for the nearest trouble anywhere: infected cells for killer T cells, pathogens for the rest.
            if (Definition.behavior == ImmuneBehavior.KillerT)
            {
                var cell = HostCell.NearestInfected(pos, 500f);
                if (cell != null) MoveTo(cell.Position);
                return;
            }
            var u = Nearest<Unit>(Unit.Red, pos, 500f, NotFlying);
            if (u != null) { MoveTo(u.Position); return; }
            var c = Commander.Instance;
            if (c != null && c.IsAlive) MoveTo(c.Position);
        }
    }
}
