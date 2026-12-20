using UnityEngine;
using UnityEngine.AI;

namespace PathogenCommander
{
    /// <summary>
    /// A unit of the player's army (design doc section 8.1).
    /// Follows the commander, flies when fired, then finds its own target:
    /// viruses look for a healthy body cell to infect; in a "cross" region they head for the far side.
    /// </summary>
    public class PathogenUnit : Unit
    {
        /// <summary>Waiting: just released by a cell; stays there until the commander recalls it.
        /// Decoy: a defective particle fired by gun 4; it sits still and lures immune cells until it falls apart.</summary>
        public enum State { Following, Flying, Seeking, Holding, Idle, Waiting, Decoy }

        public State Current { get; private set; } = State.Following;
        public bool WithCommander => Current == State.Following;
        public bool IsDecoy => Current == State.Decoy;
        /// <summary>Position in the swarm around the commander (set by Army).</summary>
        public int SlotIndex;

        HostCell targetCell;
        Vector3 flightFrom, flightTo, holdPoint;
        float flightStart, flightDuration, flightArc;
        float nextThink;

        // A shot from one of the commander's guns (section 8.6): straight flight, hits immune cells on the way.
        GunSettings shotGun;
        Vector3 shotDir;
        float shotTravelled;
        int pierceLeft;
        System.Collections.Generic.List<Unit> alreadyHit;   // made on the first shot only (hundreds of units)
        bool becomeDecoy;
        TrailRenderer trail;

        protected override Vector3 AnimVelocity
        {
            get
            {
                if (Current != State.Flying) return base.AnimVelocity;
                if (shotGun != null) return shotDir * shotGun.speed;
                return (flightTo - flightFrom) / Mathf.Max(0.1f, flightDuration);
            }
        }

        void SetTrail(bool on, Color color)
        {
            if (on && trail == null)
            {
                trail = gameObject.AddComponent<TrailRenderer>();
                trail.time = 0.12f;
                trail.widthMultiplier = Definition.size * 0.45f;
                trail.widthCurve = AnimationCurve.Linear(0f, 1f, 1f, 0f);
                trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            if (trail == null) return;
            if (on) { trail.sharedMaterial = UnitVisuals.MaterialFor(color); trail.Clear(); }
            trail.emitting = on;
        }
        float decoyUntil, nextDecoyPing;

        public override void Init(UnitDefinition definition, float healthMultiplier)
        {
            base.Init(definition, healthMultiplier);
            nextThink = Time.time + Random.value * 0.3f;
        }

        // ---------- Orders ----------

        public void Follow(bool evenIfFlying = false)
        {
            if (Current == State.Flying && !evenIfFlying) return;
            Current = State.Following;
            targetCell = null;
        }

        public void Hold(Vector3 point)
        {
            if (Current != State.Following) return;
            Current = State.Holding;
            holdPoint = point;
        }

        /// <summary>Defense mode: the virus acts on its own, looking for cells to infect.</summary>
        public void StartSeeking()
        {
            Current = State.Idle;
            targetCell = null;
        }

        /// <summary>Freshly released by an infected cell: wait here to be collected (recall).</summary>
        public void Wait()
        {
            Current = State.Waiting;
            Stop();
        }

        /// <summary>Fire this unit in an arc to a point (left click).</summary>
        public void Launch(Vector3 to, float arcHeight)
        {
            Current = State.Flying;
            targetCell = null;
            shotGun = null;
            flightFrom = transform.position + Vector3.up;
            flightTo = to;
            flightArc = arcHeight;
            float distance = Vector3.Distance(flightFrom, flightTo);
            flightDuration = Mathf.Clamp(distance / 28f, 0.2f, 1.6f);
            flightStart = Time.time;
            if (agent.enabled) agent.enabled = false;
        }

        /// <summary>
        /// Fired by a gun: flies straight along dir. An immune cell it touches gets infected (damaged);
        /// a miss lands where it stops and goes looking for a body cell.
        /// </summary>
        public void Shoot(Vector3 from, Vector3 dir, GunSettings gun)
        {
            Current = State.Flying;
            targetCell = null;
            shotGun = gun;
            shotDir = dir.normalized;
            shotTravelled = 0f;
            pierceLeft = gun.pierce;
            if (alreadyHit == null) alreadyHit = new System.Collections.Generic.List<Unit>(); else alreadyHit.Clear();
            transform.position = from;
            flightFrom = from;
            flightTo = from;
            if (agent.enabled) agent.enabled = false;
            SetTrail(true, gun.color);
        }

        /// <summary>Gun 4: lob a defective particle that becomes a decoy where it lands.</summary>
        public void LaunchDecoy(Vector3 to, float arcHeight)
        {
            Launch(to, arcHeight);
            becomeDecoy = true;
        }

        // ---------- Behaviour ----------

        void Update()
        {
            if (!IsAlive) return;

            if (Current == State.Flying) { if (shotGun != null) FlyShot(); else Fly(); return; }
            if (Current == State.Decoy) { DecoyUpdate(); return; }

            MucusZone.PushAgent(agent);

            if (Time.time < nextThink) return;
            nextThink = Time.time + 0.25f;

            if (Flee()) return;

            switch (Current)
            {
                case State.Following:
                    var c = Commander.Instance;
                    if (c != null && c.IsAlive) MoveTo(Army.FollowPoint(c, SlotIndex));
                    break;
                case State.Holding:
                    MoveTo(holdPoint + Army.SlotOffset(SlotIndex, 2f));
                    break;
                case State.Seeking:
                case State.Idle:
                    Seek();
                    break;
            }
        }

        void Fly()
        {
            float t = (Time.time - flightStart) / flightDuration;
            if (t >= 1f) { Land(); return; }
            var p = Vector3.Lerp(flightFrom, flightTo, t);
            p.y += Mathf.Sin(t * Mathf.PI) * flightArc;
            if (NoseHair.All.Count > 0 && NoseHair.Catches(p))
            {
                Effects.Pop(p, Definition.color, Definition.size);
                Remove();
                return;
            }
            var last = transform.position;
            // Hit a wall on the way: drop down on this side of it instead of flying through.
            if (Physics.Linecast(last, p, out var wall, ~0, QueryTriggerInteraction.Ignore)
                && !(wall.collider is CharacterController) && wall.normal.y < 0.5f)
            {
                transform.position = wall.point + wall.normal * 0.6f;
                flightTo = transform.position;
                Land();
                return;
            }
            transform.position = p;
        }

        void FlyShot()
        {
            var g = shotGun;
            var from = transform.position;
            float step = g.speed * Time.deltaTime;
            bool end = false;
            if (shotTravelled + step >= g.range) { step = Mathf.Max(0f, g.range - shotTravelled); end = true; }
            var to = from + shotDir * step;

            if (NoseHair.All.Count > 0 && NoseHair.Catches(to))
            {
                Effects.Pop(to, Definition.color, Definition.size);
                Remove();
                return;
            }
            // Walls stop it; it drops down in front of the wall.
            if (Physics.Linecast(from, to, out var wall, ~0, QueryTriggerInteraction.Ignore) && !(wall.collider is CharacterController))
            {
                to = wall.point + wall.normal * 0.6f;
                end = true;
            }

            // Immune cells along the way (units have no colliders, so check the segment by hand).
            for (int i = Blue.Count - 1; i >= 0; i--)
            {
                if (i >= Blue.Count) continue;   // a hit can remove more than one
                var u = Blue[i];
                if (!u.IsAlive || alreadyHit.Contains(u)) continue;
                float r = u.Definition.size * 0.5f + 0.35f;
                var centre = u.transform.position + Vector3.up * u.Definition.size * 0.5f;
                if (DistanceToSegment(centre, from, to) > r) continue;
                alreadyHit.Add(u);
                // The virus gets into the immune cell and infects it: flu really can infect immune cells.
                if (g.damage > 0f)
                {
                    Damage.Deal(u, new DamageInfo(DamageType.Infection, g.damage, this));
                    Effects.Hit(!u.IsAlive);
                    Effects.Sparks(centre, g.color, 4, 5f, 0.12f);
                }
                Effects.Pop(centre, g.color, 0.5f);
                if (pierceLeft-- <= 0) { Remove(); return; }
            }

            transform.position = to;
            shotTravelled += step;
            if (end)
            {
                // Out of range in mid-air: drop to the floor below.
                if (Physics.Raycast(to, Vector3.down, out var floor, 40f, ~0, QueryTriggerInteraction.Ignore)
                    && !(floor.collider is CharacterController)) to = floor.point;
                flightFrom = to;
                flightTo = to;
                shotGun = null;
                Land();
            }
        }

        static float DistanceToSegment(Vector3 p, Vector3 a, Vector3 b)
        {
            var ab = b - a;
            float len2 = ab.sqrMagnitude;
            if (len2 < 0.0001f) return Vector3.Distance(p, a);
            float t = Mathf.Clamp01(Vector3.Dot(p - a, ab) / len2);
            return Vector3.Distance(p, a + ab * t);
        }

        void Land()
        {
            shotGun = null;
            SetTrail(false, Color.white);
            if (!Army.ResolveLanding(flightFrom, flightTo, out var spot) || !WarpTo(spot))
            {
                var c = Commander.Instance;
                if (c == null || !WarpTo(c.transform.position)) { Remove(); return; }
            }
            if (becomeDecoy)
            {
                becomeDecoy = false;
                var w = GameSession.Instance != null ? GameSession.Instance.Weapons : null;
                Current = State.Decoy;
                decoyUntil = Time.time + (w != null ? w.decoyLifetime : 10f);
                if (w != null) ScaleHealth(w.decoyHealthMultiplier);
                Stop();
                return;
            }
            Current = State.Seeking;
            nextThink = 0f;
        }

        /// <summary>Decoys sit still, pulse so you can see them, and fall apart after a while.</summary>
        void DecoyUpdate()
        {
            if (Time.time >= decoyUntil)
            {
                Effects.Pop(transform.position, Definition.color * 0.6f, Definition.size);
                Remove();
                return;
            }
            if (Time.time >= nextDecoyPing)
            {
                nextDecoyPing = Time.time + 1.2f;
                Effects.Pop(transform.position, new Color(0.75f, 1f, 0.45f), Definition.size * 0.8f);
            }
        }

        /// <summary>The nearest decoy within radius, for immune cells (they chase decoys first).</summary>
        public static PathogenUnit NearestDecoy(Vector3 pos, float radius)
        {
            PathogenUnit best = null;
            float bestSq = radius * radius;
            foreach (var u in Red)
            {
                if (!(u is PathogenUnit p) || p.Current != State.Decoy) continue;
                float d = (p.transform.position - pos).sqrMagnitude;
                if (d < bestSq) { bestSq = d; best = p; }
            }
            return best;
        }

        /// <summary>
        /// Run from an immune cell that comes too close (one that can eat or hit free units).
        /// A unit about to get into its cell doesn't stop for it. Returns true while running.
        /// </summary>
        bool Flee()
        {
            var session = GameSession.Instance;
            if (session == null) return false;
            var rules = session.Config.rules;
            float r = rules.fleeRadius;
            if (r <= 0f || !AgentReady) { EndFlee(); return false; }
            if (targetCell != null && (targetCell.Position - transform.position).sqrMagnitude
                < Definition.infectRange * Definition.infectRange * 4f) { EndFlee(); return false; }

            // Add up the push from every threat nearby, closer ones pushing harder.
            var pos = transform.position;
            Vector3 push = Vector3.zero;
            bool any = false;
            foreach (var u in Blue)
            {
                if (!(u is ImmuneCell cell) || !IsThreat(cell)) continue;
                var v = pos - cell.transform.position; v.y = 0f;
                float d = v.magnitude;
                if (d > r) continue;
                any = true;
                push += (d > 0.01f ? v / d : Random.insideUnitSphere) * (1.2f - d / r);
            }
            if (!any) { EndFlee(); return false; }
            push.y = 0f;
            var pushDir = push.sqrMagnitude > 0.0001f ? push.normalized : Vector3.zero;

            // Try 12 directions; prefer away from the threats, toward the commander, with room to run,
            // and not ending up next to another immune cell. This also gets units out of corners.
            var c = Commander.Instance;
            var toCommander = Vector3.zero;
            if (c != null && c.IsAlive && !DefenseMode.Active) { toCommander = c.transform.position - pos; toCommander.y = 0f; toCommander.Normalize(); }
            float best = float.MinValue;
            Vector3 bestEnd = pos;
            for (int i = 0; i < 12; i++)
            {
                float a = i * Mathf.PI / 6f;
                var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                float reach = rules.fleeDistance;
                if (NavMesh.Raycast(pos, pos + dir * rules.fleeDistance, out var hit, NavMesh.AllAreas)) reach = hit.distance;
                if (reach < 0.8f) continue;
                var end = pos + dir * reach;
                float score = Vector3.Dot(dir, pushDir) * 2f + Vector3.Dot(dir, toCommander) * 0.7f + reach / rules.fleeDistance;
                foreach (var u in Blue)
                {
                    if (!(u is ImmuneCell cell) || !IsThreat(cell)) continue;
                    var e = end - cell.transform.position; e.y = 0f;
                    float d = e.magnitude;
                    if (d < r) score -= 2.5f * (1f - d / r);
                }
                if (score > best) { best = score; bestEnd = end; }
            }
            if (best == float.MinValue) { EndFlee(); return false; }
            fleeing = true;
            SetSpeedMultiplier(rules.fleeSpeedMultiplier);
            MoveTo(bestEnd);
            return true;
        }

        bool fleeing;
        void EndFlee()
        {
            if (!fleeing) return;
            fleeing = false;
            SetSpeedMultiplier(1f);
        }

        static bool IsThreat(ImmuneCell c)
        {
            // Killer T cells only go for infected cells, and a dazed cell can't do anything for now.
            return c.Definition.behavior != ImmuneBehavior.KillerT && c.Definition.behavior != ImmuneBehavior.Carrier
                && Time.time >= c.StaggeredUntil;
        }

        void Seek()
        {
            if (Definition.infectsCells)
            {
                if (targetCell == null || !targetCell.IsInfectable)
                    targetCell = HostCell.NearestHealthy(transform.position, Definition.seekRadius);

                if (targetCell != null)
                {
                    Current = State.Seeking;
                    if ((targetCell.Position - transform.position).sqrMagnitude <= Definition.infectRange * Definition.infectRange)
                    {
                        // Viruses only multiply inside a host cell (section 8.2): the virus enters the cell
                        // and the cell becomes a factory for new viruses of this same form.
                        if (targetCell.Infect(Definition)) { Remove(); return; }
                        targetCell = null;
                        return;
                    }
                    MoveTo(targetCell.Position);
                    return;
                }
            }

            // Nothing to infect here. In a "cross" region, walk on to the far side.
            var region = Region.At(transform.position);
            if (region != null && region.kind == RegionKind.Cross && region.crossGoal != null && region.State != RegionState.Captured)
            {
                Current = State.Seeking;
                MoveTo(region.crossGoal.position + Army.SlotOffset(SlotIndex, 2.5f));
                return;
            }

            // Defense mode: nothing to infect here, so walk deeper into the airway.
            if (DefenseMode.Active)
            {
                Current = State.Seeking;
                MoveTo(DefenseMode.Instance.DeeperPoint(transform.position, SlotIndex));
                return;
            }

            Current = State.Idle;
            Stop();
        }
    }
}
