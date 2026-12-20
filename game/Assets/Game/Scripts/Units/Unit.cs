using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace PathogenCommander
{
    /// <summary>
    /// Base for every unit on either team: tags, health, movement on the NavMesh, death.
    /// The red army uses <see cref="PathogenUnit"/>, the immune system uses <see cref="ImmuneCell"/>.
    /// Units have no colliders (cheap with hundreds of them); everything finds them through the lists below.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public abstract class Unit : MonoBehaviour, IDamageable
    {
        public static readonly List<Unit> Red = new List<Unit>();
        public static readonly List<Unit> Blue = new List<Unit>();

        public UnitDefinition Definition { get; private set; }
        public Team Team => Definition.team;
        public bool IsAlive { get; private set; }
        public Vector3 Position => transform.position;
        public float Health { get; private set; }
        public float MaxHealth { get; private set; }
        /// <summary>Time.time of the last hit, for the "under attack" arrow on the HUD.</summary>
        public float LastHurtTime { get; private set; } = -999f;

        protected NavMeshAgent agent;
        protected Transform visual;
        float flashUntil;
        Vector3 visualBaseScale;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Red.Clear(); Blue.Clear(); }

        public virtual void Init(UnitDefinition definition, float healthMultiplier)
        {
            Definition = definition;
            MaxHealth = definition.maxHealth * Mathf.Max(0.01f, healthMultiplier);
            Health = MaxHealth;
            IsAlive = true;

            agent = GetComponent<NavMeshAgent>();
            agent.speed = definition.moveSpeed;
            agent.acceleration = definition.moveSpeed * 4f;
            agent.angularSpeed = 720f;
            agent.radius = Mathf.Max(0.15f, definition.size * 0.4f);
            agent.height = definition.size;
            agent.stoppingDistance = 0.2f;
            agent.autoBraking = false;
            // Low-quality avoidance keeps hundreds of units cheap; they may overlap a little.
            agent.obstacleAvoidanceType = ObstacleAvoidanceType.LowQualityObstacleAvoidance;
            agent.avoidancePriority = Random.Range(30, 70);

            visual = UnitVisuals.Create(definition, transform);
            visualBaseScale = visual.localScale;

            (Team == Team.Red ? Red : Blue).Add(this);
        }

        /// <summary>Makes this unit tougher (or weaker) from now on, e.g. a decoy particle.</summary>
        protected void ScaleHealth(float multiplier)
        {
            MaxHealth *= multiplier;
            Health *= multiplier;
        }

        public float ResistanceMultiplier(in DamageInfo hit) => Definition.MultiplierFor(hit.type);

        public bool TakeDamage(float amount, in DamageInfo hit)
        {
            if (!IsAlive) return false;
            Health -= amount;
            LastHurtTime = Time.time;
            flashUntil = Time.time + 0.12f;
            if (Health <= 0f)
            {
                Die(hit.type);
                return true;
            }
            return false;
        }

        /// <summary>Killed by the immune system (or the commander). Publishes UnitDied.</summary>
        public void Die(DamageType cause)
        {
            if (!IsAlive) return;
            IsAlive = false;
            Unregister();
            EventBus.Publish(new UnitDied { unit = this, cause = cause });
            Effects.Pop(transform.position, Definition.color, Definition.size);
            Destroy(gameObject);
        }

        /// <summary>Leaves the game without dying (e.g. a virus entering a cell, a cough throwing it out).</summary>
        public void Remove()
        {
            if (!IsAlive) return;
            IsAlive = false;
            Unregister();
            Destroy(gameObject);
        }

        void Unregister() => (Team == Team.Red ? Red : Blue).Remove(this);

        protected virtual void OnDestroy()
        {
            if (IsAlive) { IsAlive = false; Unregister(); }
        }

        protected virtual void LateUpdate()
        {
            // Hit flash: a quick squash so hits are visible (game feel, section 3.4).
            if (visual == null) return;
            visual.localScale = Time.time < flashUntil ? visualBaseScale * 1.25f : visualBaseScale;
        }

        protected bool AgentReady => agent != null && agent.enabled && agent.isOnNavMesh;

        protected void MoveTo(Vector3 destination)
        {
            if (!AgentReady) return;
            agent.isStopped = false;
            agent.SetDestination(destination);
        }

        protected void Stop()
        {
            if (AgentReady) agent.isStopped = true;
        }

        public void SetSpeedMultiplier(float m)
        {
            if (agent != null) agent.speed = Definition.moveSpeed * m;
        }

        /// <summary>Move the unit to a new place on the NavMesh (retreat, recall).</summary>
        public bool WarpTo(Vector3 position)
        {
            if (!NavMesh.SamplePosition(position, out var hit, 4f, NavMesh.AllAreas)) return false;
            // Put the unit on the NavMesh before switching its agent on; switching it on in mid-air
            // makes Unity warn "Failed to create agent because it is not close enough to the NavMesh".
            transform.position = hit.position;
            if (!agent.enabled) agent.enabled = true;
            else agent.Warp(hit.position);
            return true;
        }

        /// <summary>Nearest living unit in a list within a radius, optionally filtered.</summary>
        public static T Nearest<T>(List<Unit> list, Vector3 from, float radius, System.Func<T, bool> filter = null) where T : Unit
        {
            T best = null;
            float bestSq = radius * radius;
            for (int i = 0; i < list.Count; i++)
            {
                if (!(list[i] is T u) || !u.IsAlive) continue;
                float d = (u.transform.position - from).sqrMagnitude;
                if (d >= bestSq) continue;
                if (filter != null && !filter(u)) continue;
                bestSq = d;
                best = u;
            }
            return best;
        }
    }
}
