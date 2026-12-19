using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace PathogenCommander.EngineTest
{
    /// <summary>
    /// One virus. It follows the commander, flies in an arc when fired, then looks for the
    /// nearest healthy cell and infects it. (Real rule: a virus can only make copies inside a host cell.)
    /// </summary>
    public class Unit : MonoBehaviour
    {
        public enum State { Following, Flying, Seeking, Idle, Wandering }

        public static readonly List<Unit> All = new List<Unit>();

        const float Gravity = 20f;
        const float InfectDistance = 2.2f;
        const float SeekRangeAfterLanding = 14f;
        static int nextSlot;

        public State Current { get; private set; } = State.Idle;
        public bool CanBeRecalled => Current != State.Flying;

        NavMeshAgent agent;
        HostCell target;
        float nextThink;
        int slot;
        Vector3 flyStart, flyVelocity;
        float flyTime, flyElapsed;

        void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            slot = nextSlot++;
            All.Add(this);
        }

        void OnDestroy() => All.Remove(this);

        void Update()
        {
            switch (Current)
            {
                case State.Flying: UpdateFlight(); break;
                case State.Following: UpdateFollowing(); break;
                case State.Seeking: UpdateSeeking(); break;
                case State.Wandering: UpdateWandering(); break;
            }
        }

        // ---------- orders ----------

        public void Follow()
        {
            if (Current == State.Flying) return;
            Current = State.Following;
            target = null;
            nextThink = 0f;
        }

        public void Hold()
        {
            if (Current == State.Flying) return;
            SetIdle();
        }

        public void Wander()
        {
            if (Current == State.Flying) return;
            Current = State.Wandering;
            nextThink = 0f;
            if (agent.isOnNavMesh) agent.SetDestination(EngineTestBootstrap.Instance.RandomFloorPoint());
        }

        public void SeekOrIdle()
        {
            nextThink = 0f;
            if (PickTarget(40f)) Current = State.Seeking;
            else SetIdle();
        }

        public void Launch(Vector3 start, Vector3 targetPoint)
        {
            agent.enabled = false;
            Current = State.Flying;
            target = null;
            flyStart = start;
            flyElapsed = 0f;
            flyTime = Mathf.Clamp(Vector3.Distance(start, targetPoint) / 28f, 0.25f, 1.4f);
            // Start speed that lands exactly on the target after flyTime under gravity.
            flyVelocity = (targetPoint - start) / flyTime + 0.5f * Gravity * flyTime * Vector3.up;
            transform.position = start;
        }

        // ---------- states ----------

        void UpdateFlight()
        {
            flyElapsed += Time.deltaTime;
            float t = Mathf.Min(flyElapsed, flyTime);
            transform.position = flyStart + flyVelocity * t + 0.5f * Gravity * t * t * Vector3.down;
            if (flyElapsed >= flyTime) Land();
        }

        void Land()
        {
            if (!EngineTestBootstrap.Instance.TryFloorPoint(transform.position, out var floor))
            {
                Destroy(gameObject); // landed somewhere it can't stand: lost
                return;
            }
            transform.position = floor;
            agent.enabled = true;
            nextThink = 0f;
            if (PickTarget(SeekRangeAfterLanding)) Current = State.Seeking;
            else SetIdle();
        }

        void UpdateFollowing()
        {
            if (Time.time < nextThink || !agent.isOnNavMesh) return;
            nextThink = Time.time + 0.25f + Random.value * 0.1f;
            agent.SetDestination(FollowPoint());
        }

        void UpdateSeeking()
        {
            if (target == null || target.Infected)
            {
                if (!PickTarget(40f)) { SetIdle(); return; }
                nextThink = 0f;
            }

            if ((transform.position - target.transform.position).sqrMagnitude < InfectDistance * InfectDistance)
            {
                target.Infect();
                Destroy(gameObject); // the virus enters the cell
                return;
            }

            if (Time.time < nextThink || !agent.isOnNavMesh) return;
            nextThink = Time.time + 0.5f;
            agent.SetDestination(target.FloorPoint);
        }

        void UpdateWandering()
        {
            if (Time.time < nextThink || !agent.isOnNavMesh) return;
            nextThink = Time.time + 0.5f;
            if (!agent.pathPending && agent.remainingDistance < 1.5f)
                agent.SetDestination(EngineTestBootstrap.Instance.RandomFloorPoint());
        }

        void SetIdle()
        {
            Current = State.Idle;
            target = null;
            if (agent.enabled && agent.isOnNavMesh) agent.ResetPath();
        }

        bool PickTarget(float range)
        {
            target = null;
            float best = range * range;
            Vector3 p = transform.position;
            foreach (var cell in HostCell.All)
            {
                if (cell.Infected) continue;
                float d = (cell.transform.position - p).sqrMagnitude;
                if (d < best) { best = d; target = cell; }
            }
            return target != null;
        }

        Vector3 FollowPoint()
        {
            var commander = FirstPersonCommander.Instance.transform;
            // Spread followers in a spiral behind the commander so they don't all stack up.
            int s = slot % 120;
            float angle = s * 2.39996f;
            float radius = 1.5f + 0.35f * Mathf.Sqrt(s);
            Vector3 offset = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * radius;
            return commander.position - commander.forward * 2.5f + offset;
        }

        // ---------- queries ----------

        public static Unit ClosestFollowing(Vector3 pos)
        {
            Unit best = null;
            float bestD = float.MaxValue;
            foreach (var u in All)
            {
                if (u.Current != State.Following) continue;
                float d = (u.transform.position - pos).sqrMagnitude;
                if (d < bestD) { bestD = d; best = u; }
            }
            return best;
        }

        public static int Count(State state)
        {
            int n = 0;
            foreach (var u in All) if (u.Current == state) n++;
            return n;
        }
    }
}
