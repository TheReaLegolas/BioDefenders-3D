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
        /// <summary>Waiting: just released by a cell; stays there until the commander recalls it.</summary>
        public enum State { Following, Flying, Seeking, Holding, Idle, Waiting }

        public State Current { get; private set; } = State.Following;
        public bool WithCommander => Current == State.Following;
        /// <summary>Position in the swarm around the commander (set by Army).</summary>
        public int SlotIndex;

        HostCell targetCell;
        Vector3 flightFrom, flightTo, holdPoint;
        float flightStart, flightDuration, flightArc;
        float nextThink;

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
            flightFrom = transform.position + Vector3.up;
            flightTo = to;
            flightArc = arcHeight;
            float distance = Vector3.Distance(flightFrom, flightTo);
            flightDuration = Mathf.Clamp(distance / 28f, 0.2f, 1.6f);
            flightStart = Time.time;
            if (agent.enabled) agent.enabled = false;
        }

        // ---------- Behaviour ----------

        void Update()
        {
            if (!IsAlive) return;

            if (Current == State.Flying) { Fly(); return; }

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

        void Land()
        {
            // Land only where the unit can walk back to you from. Over a wall or behind a closed gate,
            // step back along the shot until there is such a spot, else drop next to the commander.
            bool landed = false;
            var back = flightFrom - flightTo; back.y = 0f;
            float dist = back.magnitude;
            for (float d = 0f; d <= dist && !landed; d += 1.5f)
                landed = TryLandReachable(flightTo + (dist > 0.01f ? back / dist * d : Vector3.zero));
            if (!landed)
            {
                var c = Commander.Instance;
                if (c == null || !WarpTo(c.transform.position)) { Remove(); return; }
            }
            Current = State.Seeking;
            nextThink = 0f;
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
            if (rules.fleeRadius <= 0f) return false;
            if (targetCell != null && (targetCell.Position - transform.position).sqrMagnitude
                < Definition.infectRange * Definition.infectRange * 4f) return false;

            var pos = transform.position;
            var threat = Nearest<ImmuneCell>(Blue, pos, rules.fleeRadius, IsThreat);
            if (threat == null) return false;
            var away = pos - threat.transform.position; away.y = 0f;
            if (away.sqrMagnitude < 0.01f) away = Random.insideUnitSphere;
            away.y = 0f;
            var to = pos + away.normalized * rules.fleeDistance;
            if (NavMesh.SamplePosition(to, out var hit, 2f, NavMesh.AllAreas)) MoveTo(hit.position);
            else
            {
                // Cornered against a wall: run sideways instead.
                var side = Vector3.Cross(Vector3.up, away.normalized) * (SlotIndex % 2 == 0 ? 1f : -1f);
                if (NavMesh.SamplePosition(pos + side * rules.fleeDistance, out hit, 2f, NavMesh.AllAreas)) MoveTo(hit.position);
            }
            return true;
        }

        static bool IsThreat(ImmuneCell c)
        {
            // Killer T cells only go for infected cells, and a dazed cell can't do anything for now.
            return c.Definition.behavior != ImmuneBehavior.KillerT && Time.time >= c.StaggeredUntil;
        }

        static NavMeshPath reachPath;

        bool TryLandReachable(Vector3 point)
        {
            if (!NavMesh.SamplePosition(point, out var hit, 2.5f, NavMesh.AllAreas)) return false;
            var c = Commander.Instance;
            if (c != null && NavMesh.SamplePosition(c.transform.position, out var from, 4f, NavMesh.AllAreas))
            {
                reachPath ??= new NavMeshPath();
                if (!NavMesh.CalculatePath(from.position, hit.position, NavMesh.AllAreas, reachPath)
                    || reachPath.status != NavMeshPathStatus.PathComplete) return false;
            }
            return WarpTo(hit.position);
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

            Current = State.Idle;
            Stop();
        }
    }
}
