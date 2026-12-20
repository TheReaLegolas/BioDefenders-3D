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

        /// <summary>Makes this unit tougher (or weaker) from now on, e.g. a decoy particle or the M1 armour.</summary>
        public void ScaleHealth(float multiplier)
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
            Effects.Burst(transform.position, Definition.color, Definition.size);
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

        /// <summary>Extra size from the unit itself (an immune cell swelling before it attacks).</summary>
        protected virtual float ExtraScale => 1f;
        /// <summary>How the unit is moving, for the squash and stretch.</summary>
        protected virtual Vector3 AnimVelocity => agent != null && agent.enabled ? agent.velocity : Vector3.zero;

        float animPhase = -1f;
        Vector3 visualBasePos;

        protected virtual void LateUpdate()
        {
            // Procedural animation (game feel, section 3.4): cells wobble and bob, stretch the way they move,
            // and puff up when hit. Placeholder until real animated models.
            if (visual == null) return;
            if (animPhase < 0f) { animPhase = Random.value * 10f; visualBasePos = visual.localPosition; }
            var v = AnimVelocity;
            float speed = v.magnitude;
            float move01 = Mathf.Clamp01(speed / Mathf.Max(0.5f, Definition.moveSpeed));
            float wob = Mathf.Sin(Time.time * (5f + move01 * 9f) + animPhase);
            float stretch = 1f + 0.22f * Mathf.Clamp01(speed / 10f) + 0.08f * move01;
            float squash = 1f + wob * 0.07f * (0.4f + move01);
            float s = (Time.time < flashUntil ? 1.25f : 1f) * ExtraScale;
            float side = s / Mathf.Sqrt(stretch);
            visual.localScale = new Vector3(visualBaseScale.x * side, visualBaseScale.y * side * squash, visualBaseScale.z * s * stretch);
            if (speed > 0.3f) visual.rotation = Quaternion.LookRotation(v);
            visual.localPosition = visualBasePos + Vector3.up * Mathf.Abs(wob) * Definition.size * 0.08f * (0.3f + move01);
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
