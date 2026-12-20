using UnityEngine;
using UnityEngine.AI;

namespace PathogenCommander
{
    /// <summary>
    /// The player's army as a whole: spawning units, the swarm around the commander,
    /// orders (recall, hold/follow) and the counts shown on the HUD (section 5, "army size").
    /// </summary>
    public static class Army
    {
        static int nextSlot;
        public static bool Holding { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { nextSlot = 0; Holding = false; }

        public static void Reset() { nextSlot = 0; Holding = false; }

        public static int Total => Unit.Red.Count;

        public static int WithCommander
        {
            get
            {
                int n = 0;
                foreach (var u in Unit.Red) if (u is PathogenUnit p && p.WithCommander) n++;
                return n;
            }
        }

        public static int Count(UnitDefinition def, bool onlyWithCommander)
        {
            int n = 0;
            foreach (var u in Unit.Red)
                if (u.Definition == def && (!onlyWithCommander || (u is PathogenUnit p && p.WithCommander))) n++;
            return n;
        }

        public static bool AtCap
        {
            get
            {
                var s = GameSession.Instance;
                return s != null && Total >= s.Config.rules.armyCap;
            }
        }

        public static PathogenUnit Spawn(UnitDefinition def, Vector3 position, Transform parent = null)
        {
            if (!NavMesh.SamplePosition(position, out var hit, 4f, NavMesh.AllAreas)) return null;
            var go = new GameObject(def.displayName);
            go.transform.SetParent(parent != null ? parent : GameSession.UnitRoot, false);
            go.transform.position = hit.position;
            go.AddComponent<NavMeshAgent>();
            var unit = go.AddComponent<PathogenUnit>();
            // M1 matrix (armour): a sturdier particle.
            var session = GameSession.Instance;
            unit.Init(def, 1f + (session != null ? Mathf.Max(0f, session.Mods.unitHealthBonus) : 0f));
            unit.SlotIndex = nextSlot++;
            return unit;
        }

        // ---------- The swarm around the commander ----------

        /// <summary>A spiral of slots behind the commander, so the swarm doesn't pile up on one point.</summary>
        public static Vector3 FollowPoint(Commander c, int slot)
        {
            var s = c.Settings;
            var back = -c.FlatForward * s.followDistance;
            return c.transform.position + back + SlotOffset(slot, s.followSpread);
        }

        public static Vector3 SlotOffset(int slot, float spacing)
        {
            // Golden-angle spiral: even spacing for any number of units.
            int i = slot % 400;
            float r = spacing * 0.35f * Mathf.Sqrt(i + 1);
            float a = i * 2.39996f;
            return new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
        }

        // ---------- Orders ----------

        /// <summary>The following unit of this form closest to a point (the next one to fire).</summary>
        public static PathogenUnit ClosestWithCommander(UnitDefinition def, Vector3 from)
        {
            PathogenUnit best = null;
            float bestSq = float.MaxValue;
            foreach (var u in Unit.Red)
            {
                if (!(u is PathogenUnit p) || !p.WithCommander || p.Definition != def) continue;
                float d = (p.transform.position - from).sqrMagnitude;
                if (d < bestSq) { bestSq = d; best = p; }
            }
            return best;
        }

        /// <summary>Right click: pull units in a cone in front of the commander back to them.</summary>
        public static int Recall(Vector3 origin, Vector3 forward, float range, float halfAngle)
        {
            int n = 0;
            float cos = Mathf.Cos(halfAngle * Mathf.Deg2Rad);
            foreach (var u in Unit.Red)
            {
                if (!(u is PathogenUnit p) || p.WithCommander || p.Current == PathogenUnit.State.Flying || p.IsDecoy) continue;
                var to = p.transform.position - origin;
                float dist = to.magnitude;
                if (dist > range || dist < 0.01f) continue;
                if (Vector3.Dot(to / dist, forward) < cos) continue;
                p.Follow();
                n++;
            }
            return n;
        }

        static NavMeshPath reachPath;

        /// <summary>
        /// Where a unit fired from 'from' toward 'target' can land: on the floor, and somewhere it can walk back
        /// to the commander from (not on a wall top, not behind a wall or a closed gate, not in the sky).
        /// Steps back along the shot until such a spot is found.
        /// </summary>
        public static bool ResolveLanding(Vector3 from, Vector3 target, out Vector3 landing)
        {
            landing = from;
            if (!NavMesh.SamplePosition(from, out var start, 4f, NavMesh.AllAreas)) return false;
            if (Reachable(start.position, target, 2.5f, out landing)) return true;

            var back = from - target; back.y = 0f;
            float dist = back.magnitude;
            if (dist < 0.01f) return false;
            back /= dist;
            for (float d = 1.5f; d <= dist; d += 1.5f)
            {
                var p = target + back * d;
                p.y = start.position.y;   // the commander's floor height: never aim at the sky
                if (Reachable(start.position, p, 3f, out landing)) return true;
            }
            landing = start.position;
            return true;
        }

        static bool Reachable(Vector3 start, Vector3 point, float radius, out Vector3 landing)
        {
            landing = point;
            if (!NavMesh.SamplePosition(point, out var hit, radius, NavMesh.AllAreas)) return false;
            reachPath ??= new NavMeshPath();
            if (!NavMesh.CalculatePath(start, hit.position, NavMesh.AllAreas, reachPath)
                || reachPath.status != NavMeshPathStatus.PathComplete) return false;
            landing = hit.position;
            return true;
        }

        /// <summary>E: call back every unit of yours within range, wherever you are looking.</summary>
        public static int RecallAll(Vector3 origin, float range)
        {
            int n = 0;
            float sq = range * range;
            foreach (var u in Unit.Red)
            {
                if (!(u is PathogenUnit p) || p.WithCommander || p.Current == PathogenUnit.State.Flying || p.IsDecoy) continue;
                if ((p.transform.position - origin).sqrMagnitude > sq) continue;
                p.Follow();
                n++;
            }
            return n;
        }

        /// <summary>G: the army holds this spot, or follows again.</summary>
        public static void ToggleHold(Vector3 point)
        {
            Holding = !Holding;
            foreach (var u in Unit.Red)
            {
                if (!(u is PathogenUnit p)) continue;
                if (Holding) p.Hold(point);
                else if (p.Current == PathogenUnit.State.Holding) p.Follow();
            }
        }

        /// <summary>Automatic retreat (section 7.3): every unit goes back with the commander.</summary>
        public static void RetreatTo(Vector3 point)
        {
            Holding = false;
            foreach (var u in Unit.Red.ToArray())
            {
                if (!(u is PathogenUnit p)) continue;
                if (!p.WarpTo(point + SlotOffset(p.SlotIndex, 2f))) { p.Remove(); continue; }
                p.Follow(evenIfFlying: true);
            }
        }
    }
}
