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
            unit.Init(def, 1f);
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
                if (!(u is PathogenUnit p) || p.WithCommander || p.Current == PathogenUnit.State.Flying) continue;
                var to = p.transform.position - origin;
                float dist = to.magnitude;
                if (dist > range || dist < 0.01f) continue;
                if (Vector3.Dot(to / dist, forward) < cos) continue;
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
