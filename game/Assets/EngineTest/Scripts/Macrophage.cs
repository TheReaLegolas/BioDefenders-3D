using UnityEngine;
using UnityEngine.AI;

namespace PathogenCommander.EngineTest
{
    /// <summary>
    /// Slow, big immune cell. Wanders, chases the nearest virus it can sense and swallows it
    /// (phagocytosis), then needs a moment to digest. It doesn't care which form a virus is:
    /// that's what makes it "innate" (general) immunity.
    /// </summary>
    public class Macrophage : MonoBehaviour
    {
        public static int Eaten;
        /// The benchmark pauses macrophages so they don't eat the units it is counting.
        public static bool Paused;

        public float senseRange = 14f;
        public float eatRange = 1.9f;
        public float digestTime = 0.6f;

        NavMeshAgent agent;
        Unit prey;
        float nextThink;
        float busyUntil;

        void Awake() => agent = GetComponent<NavMeshAgent>();

        void Update()
        {
            if (!agent.isOnNavMesh) return;
            agent.isStopped = Paused;
            if (Paused || Time.time < busyUntil) return;

            if (prey != null && prey.Current != Unit.State.Flying &&
                (prey.transform.position - transform.position).sqrMagnitude < eatRange * eatRange)
            {
                Destroy(prey.gameObject);
                prey = null;
                Eaten++;
                busyUntil = Time.time + digestTime;
                return;
            }

            if (Time.time < nextThink) return;
            nextThink = Time.time + 0.3f;

            prey = FindPrey();
            if (prey != null)
                agent.SetDestination(prey.transform.position);
            else if (!agent.pathPending && agent.remainingDistance < 2f)
                agent.SetDestination(EngineTestBootstrap.Instance.RandomFloorPointNear(transform.position, 25f));
        }

        Unit FindPrey()
        {
            Unit best = null;
            float bestD = senseRange * senseRange;
            Vector3 p = transform.position;
            foreach (var u in Unit.All)
            {
                if (u.Current == Unit.State.Flying) continue;
                float d = (u.transform.position - p).sqrMagnitude;
                if (d < bestD) { bestD = d; best = u; }
            }
            return best;
        }
    }
}
