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

        // ---------- Defense mode: a cell on your side (DefenseMode, design 14) ----------

        /// <summary>Your cell in defense mode: follows the commander, fights viruses near you, never attacks you.</summary>
        public bool Allied;
        public int SlotIndex;
        public bool IsFollowing => Allied && !holding && !flying;
        public bool IsFlying => flying;
        bool holding, flying;
        Vector3 holdPoint, flightFrom, flightTo;
        float flightStart, flightDuration, flightArc;

        public void FollowCommander() { holding = false; target = null; }
        public void HoldAt(Vector3 point) { holding = true; holdPoint = point; target = null; }

        /// <summary>Thrown by the commander (left click): flies in an arc, then guards the spot where it lands.</summary>
        public void Launch(Vector3 to, float arcHeight)
        {
            flying = true;
            target = null;
            flightFrom = transform.position + Vector3.up;
            flightTo = to;
            flightArc = arcHeight;
            flightDuration = Mathf.Clamp(Vector3.Distance(flightFrom, flightTo) / 24f, 0.25f, 1.4f);
            flightStart = Time.time;
            if (agent.enabled) agent.enabled = false;
        }

        void FlyUpdate()
        {
            float t = (Time.time - flightStart) / flightDuration;
            if (t >= 1f)
            {
                flying = false;
                if (!WarpTo(flightTo)) WarpTo(flightFrom);
                HoldAt(transform.position);
                Effects.Pop(transform.position, Definition.color, Definition.size * 0.8f);
                nextThink = Time.time;
                return;
            }
            var p = Vector3.Lerp(flightFrom, flightTo, t);
            p.y += Mathf.Sin(t * Mathf.PI) * flightArc;
            transform.position = p;
        }

        protected override Vector3 AnimVelocity => flying ? (flightTo - flightFrom) / Mathf.Max(0.1f, flightDuration) : base.AnimVelocity;

        void AlliedUpdate()
        {
            if (Time.time >= nextThink)
            {
                nextThink = Time.time + 0.3f;
                target = FindAlliedTarget();
                var c = Commander.Instance;
                if (target != null) MoveTo(target.Position);
                else if (holding) MoveTo(holdPoint + Army.SlotOffset(SlotIndex, 1.5f));
                else if (c != null) MoveTo(Army.FollowPoint(c, SlotIndex));
                if (Definition.attack == EnemyAttack.Assassin)
                    SetSpeedMultiplier(target is HostCell ? Definition.dashMultiplier : 1f);
            }
            if (target == null || !target.IsAlive) return;
            float reach = Definition.attackRange + (target is HostCell ? 0.8f : 0f);
            if ((target.Position - transform.position).sqrMagnitude > reach * reach) return;
            Attack(target);
        }

        /// <summary>The nearest thing to fight, but only near where it was told to be (you, or its post).</summary>
        IDamageable FindAlliedTarget()
        {
            var pos = transform.position;
            var c = Commander.Instance;
            var anchor = holding || Home != null ? holdPoint : (c != null ? c.Position : pos);
            float leash = DefenseMode.Leash, leashSq = leash * leash;
            float r = Definition.aggroRadius;
            bool Near(Vector3 p) => (p - anchor).sqrMagnitude < leashSq;
            switch (Definition.behavior)
            {
                case ImmuneBehavior.KillerT:
                {
                    // Killer T cells destroy infected cells: the body sacrifices its own cells to stop the virus factories.
                    var cell = HostCell.NearestInfected(pos, r);
                    return cell != null && Near(cell.Position) ? cell : null;
                }
                case ImmuneBehavior.Antibody:
                {
                    var form = AntibodyForm;
                    IDamageable best = form != null ? Nearest<Unit>(Unit.Red, pos, r, u => u.Definition == form && Near(u.Position)) : null;
                    return best ?? Nearest<Unit>(Unit.Red, pos, r * 0.5f, u => NotFlying(u) && Near(u.Position));
                }
                case ImmuneBehavior.Carrier:
                    return null;
                default:
                    return Nearest<Unit>(Unit.Red, pos, r, u => NotFlying(u) && Near(u.Position));
            }
        }

        public override void Init(UnitDefinition definition, float healthMultiplier)
        {
            base.Init(definition, healthMultiplier);
            dieAt = definition.lifetime > 0f ? Time.time + definition.lifetime * Random.Range(0.85f, 1.15f) : float.MaxValue;
            nextThink = Time.time + Random.value * 0.3f;
            homePoint = transform.position;
        }

        /// <summary>Seconds until a short-lived cell dies (infinity for long-lived cells). Used by the self-test.</summary>
        public float LifeLeft => dieAt == float.MaxValue ? float.PositiveInfinity : dieAt - Time.time;

        public UnitDefinition AntibodyForm => FixedAntibodyForm != null ? FixedAntibodyForm
            : (GameSession.Instance != null ? GameSession.Instance.AntibodyTarget : null);

        void Update()
        {
            if (!IsAlive) return;

            // Defense: short-lived cells only age during waves (DefenseSettings.ageOnlyInWaves).
            if (Allied && dieAt < float.MaxValue && DefenseMode.AgingPaused) dieAt += Time.deltaTime;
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

            if (flying) { FlyUpdate(); return; }
            if (Time.time < busyUntil) { Stop(); return; }
            if (Allied) { AlliedUpdate(); return; }

            if (Definition.behavior == ImmuneBehavior.Carrier) { CarrierUpdate(); return; }
            Summon();
            if (UpdateAttack()) return;

            if (Time.time >= nextThink)
            {
                nextThink = Time.time + 0.3f;
                target = FindTarget();
                if (target != null) MoveTo(Definition.behavior == ImmuneBehavior.Shooter ? KeepDistancePoint(target.Position) : target.Position);
                else Roam();
                // Killer T: dash at an infected cell it has found (assassin).
                if (Definition.attack == EnemyAttack.Assassin)
                    SetSpeedMultiplier(target is HostCell ? Definition.dashMultiplier : 1f);
            }

            if (target == null || !target.IsAlive || Definition.behavior == ImmuneBehavior.Shooter) return;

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
            // PA-X (armour) makes infected tissue quieter: immune cells notice you from closer.
            float r = Definition.aggroRadius * Notice;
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

                case ImmuneBehavior.Shooter:
                {
                    var c = Commander.Instance;
                    if (c != null && c.IsAlive && (c.Position - pos).sqrMagnitude < r * r) return c;
                    return Nearest<Unit>(Unit.Red, pos, r, NotFlying);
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

        // ---------- Dendritic cell: the carry mechanic (section 12.3) ----------

        public bool CarryingSample { get; private set; }
        Vector3 exitPoint;
        float nextCarrierThink, nextTrail;

        void CarrierUpdate()
        {
            if (!CarryingSample)
            {
                // Look for a piece of the virus: a free virus or an infected cell.
                if (Time.time < nextCarrierThink) return;
                nextCarrierThink = Time.time + 0.3f;
                var pos = transform.position;
                Vector3? sample = null;
                var u = Nearest<Unit>(Unit.Red, pos, Definition.aggroRadius, NotFlying);
                if (u != null) sample = u.Position;
                var cell = HostCell.NearestInfected(pos, Definition.aggroRadius);
                if (cell != null && (sample == null || (cell.Position - pos).sqrMagnitude < (sample.Value - pos).sqrMagnitude)) sample = cell.Position;
                if (sample == null) { Roam(); return; }
                if ((sample.Value - pos).WithY(0f).magnitude <= Definition.attackRange + 0.8f)
                {
                    CarryingSample = true;
                    exitPoint = BodyEvents.LymphExit(pos);
                    SetSpeedMultiplier(1.25f);
                    Effects.Pop(sample.Value, new Color(1f, 0.85f, 1f), 0.8f);
                    if (BodyEvents.Instance != null) BodyEvents.Instance.SampleTaken(this);
                    MoveTo(exitPoint);
                    return;
                }
                MoveTo(sample.Value);
                return;
            }

            // Run for the lymph node, leaving a glowing trail so you can follow it.
            if (Time.time >= nextTrail) { nextTrail = Time.time + 0.25f; Effects.Pop(transform.position, new Color(1f, 0.85f, 1f), 0.35f); }
            if (Time.time >= nextCarrierThink) { nextCarrierThink = Time.time + 0.5f; MoveTo(exitPoint); }
            if ((exitPoint - transform.position).WithY(0f).sqrMagnitude < 4f)
            {
                CarryingSample = false;
                if (BodyEvents.Instance != null) BodyEvents.Instance.SampleDelivered();
                Remove();
            }
        }

        // ---------- Bosses call for help ----------

        float nextSummon;

        void Summon()
        {
            var d = Definition;
            if (d.summonUnit == null || d.summonCount <= 0) return;
            if (nextSummon == 0f) nextSummon = Time.time + d.summonInterval * 0.5f;
            if (Time.time < nextSummon) return;
            var c = Commander.Instance;
            if (c == null || !c.IsAlive || (c.Position - transform.position).sqrMagnitude > d.aggroRadius * d.aggroRadius * 4f) return;
            nextSummon = Time.time + d.summonInterval;
            var waves = GameSession.Instance != null ? GameSession.Instance.Waves : null;
            if (waves == null) return;
            // Macrophages release signals (cytokines) that call neutrophils to the spot.
            for (int i = 0; i < d.summonCount; i++)
            {
                var off = Random.insideUnitSphere.WithY(0f).normalized * (d.size * 0.7f + 1.5f);
                var n = waves.SpawnImmune(d.summonUnit, transform.position + off);
                if (n != null) Effects.Pop(n.transform.position, d.summonUnit.color, 1f);
            }
            Radio.Say($"The {d.displayName.ToLower()} is calling neutrophils!");
        }

        static float Notice => GameSession.Instance != null ? GameSession.Instance.Mods.NoticeFactor : 1f;

        // ---------- Fighting the commander (playtest 6) ----------

        float nextAttackAt, windupEnds, grabEnds;
        bool winding, grabbing;
        Vector3 aimPoint;
        LineRenderer aimLine;

        /// <summary>0-1 while winding up an attack (for the swell animation and the HUD).</summary>
        public float Charge01 => winding ? Mathf.Clamp01(1f - (windupEnds - Time.time) / Mathf.Max(0.05f, Definition.attackWindup)) : 0f;

        protected override float ExtraScale => grabbing ? 1.18f : winding ? 1f + 0.3f * Charge01 + 0.04f * Mathf.Sin(Time.time * 40f) : 1f;

        Vector3 Muzzle => transform.position + Vector3.up * Definition.size * 0.7f;
        static Vector3 Chest(Commander c) => c.transform.position + Vector3.up * c.Settings.eyeHeight * 0.65f;

        /// <summary>Shooters stay at about two thirds of their reach, backing off when you get close.</summary>
        Vector3 KeepDistancePoint(Vector3 enemy)
        {
            var from = (transform.position - enemy).WithY(0f);
            float want = Definition.attackReach * 0.65f;
            if (from.sqrMagnitude < 0.01f) from = Random.insideUnitSphere.WithY(0f);
            return enemy + from.normalized * want;
        }

        /// <summary>Wind up, aim and attack the commander. Returns true while busy with it (standing still).</summary>
        bool UpdateAttack()
        {
            var d = Definition;
            if (d.attack == EnemyAttack.None || d.attack == EnemyAttack.Assassin) return false;
            var c = Commander.Instance;
            if (c == null || !c.IsAlive) { CancelAttack(); return false; }

            if (grabbing)
            {
                if (!c.IsGrabbed || Time.time >= grabEnds) { grabbing = false; c.Release(this); nextAttackAt = Time.time + d.attackRecharge; return false; }
                // Trying to swallow you: damage every second you are held.
                Damage.Deal(c, new DamageInfo(DamageType.Phagocytosis, d.shotDamage * Time.deltaTime, this));
                Stop();
                return true;
            }

            if (winding)
            {
                // The plasma cell follows you for most of the aim, then locks: move at the end to dodge.
                if (Charge01 < 0.75f) aimPoint = Chest(c);
                if (aimLine != null) { aimLine.SetPosition(0, Muzzle); aimLine.SetPosition(1, aimPoint); }
                if (Time.time >= windupEnds) { winding = false; ShowAim(false); FireAttack(c); nextAttackAt = Time.time + d.attackRecharge; }
                Stop();
                return true;
            }

            if (Time.time < nextAttackAt) return false;
            if (Home != null && !Home.Contains(c.Position)) return false;
            float reach = d.attackReach * (d.attack == EnemyAttack.Grab ? 1f : Notice);
            var to = Chest(c) - Muzzle;
            if (to.sqrMagnitude > reach * reach) return false;
            // Needs to see you (walls block the shot).
            if (Physics.Linecast(Muzzle, Chest(c), out var hit, ~0, QueryTriggerInteraction.Ignore) && !(hit.collider is CharacterController))
                return false;

            winding = true;
            windupEnds = Time.time + d.attackWindup;
            // A rising warning tone where the attack comes from, so you can hear it behind you too.
            Sfx.PlayAt(SfxId.Windup, transform.position, 0.45f, d.attack == EnemyAttack.AntibodySniper ? 1.3f : 1f, 0.15f);
            aimPoint = Chest(c);
            if (d.attack == EnemyAttack.AntibodySniper) ShowAim(true);
            Stop();
            return true;
        }

        void FireAttack(Commander c)
        {
            var d = Definition;
            var from = Muzzle;
            switch (d.attack)
            {
                case EnemyAttack.GranuleBurst:
                    if (Random.value < d.netChance)
                    {
                        // A NET thrown at your feet.
                        var feet = c.transform.position;
                        float t = Mathf.Clamp(Vector3.Distance(from, feet) / 14f, 0.4f, 1.1f);
                        ImmuneShot.Fire(ImmuneShot.Kind.Net, from, ImmuneShot.LobVelocity(from, feet, t), true, d, this);
                        break;
                    }
                    var dir = (aimPoint - from).normalized;
                    for (int i = 0; i < Mathf.Max(1, d.shotCount); i++)
                    {
                        var spread = Quaternion.Euler(Random.Range(-d.shotSpread, d.shotSpread) * 0.6f, Random.Range(-d.shotSpread, d.shotSpread), 0f);
                        ImmuneShot.Fire(ImmuneShot.Kind.Granule, from, Quaternion.LookRotation(dir) * spread * Vector3.forward * d.shotSpeed, false, d, this);
                    }
                    break;
                case EnemyAttack.AntibodySniper:
                    ImmuneShot.Fire(ImmuneShot.Kind.Antibody, from, (aimPoint - from).normalized * d.shotSpeed, false, d, this);
                    break;
                case EnemyAttack.HistamineBlast:
                {
                    // Lobbed where you are now: keep moving.
                    var at = c.transform.position + Vector3.up * 0.2f;
                    float t = Mathf.Clamp(Vector3.Distance(from, at) / d.shotSpeed, 0.5f, 1.4f);
                    ImmuneShot.Fire(ImmuneShot.Kind.Histamine, from, ImmuneShot.LobVelocity(from, at, t), true, d, this);
                    break;
                }
                case EnemyAttack.Grab:
                    if ((c.Position - transform.position).WithY(0f).magnitude <= d.attackReach + 0.5f)
                    {
                        grabbing = true;
                        grabEnds = Time.time + d.grabSeconds;
                        c.Grab(this, d.grabSeconds);
                        Radio.Say("A macrophage grabbed you! Hit it (Q) to break free.");
                    }
                    break;
            }
            Effects.Pop(from, ImmuneShot.ColorOf(d.attack == EnemyAttack.AntibodySniper ? ImmuneShot.Kind.Antibody
                : d.attack == EnemyAttack.HistamineBlast ? ImmuneShot.Kind.Histamine : ImmuneShot.Kind.Granule), d.size * 0.4f);
        }

        void ShowAim(bool on)
        {
            if (on && aimLine == null) aimLine = AimLine.Create(transform, ImmuneShot.ColorOf(ImmuneShot.Kind.Antibody));
            if (aimLine != null) aimLine.enabled = on;
        }

        void CancelAttack()
        {
            winding = false;
            ShowAim(false);
            if (grabbing)
            {
                grabbing = false;
                if (Commander.Instance != null) Commander.Instance.Release(this);
            }
        }

        protected override void OnDestroy()
        {
            if (grabbing && Commander.Instance != null) Commander.Instance.Release(this);
            base.OnDestroy();
        }

        /// <summary>Hit by the commander's melee: drop the target, stop for a moment, get pushed back.</summary>
        public void Stagger(float seconds, Vector3 push)
        {
            // A hit interrupts an attack and makes a grabbing macrophage let go.
            if (winding || grabbing) nextAttackAt = Time.time + Definition.attackRecharge * 0.5f;
            CancelAttack();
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
