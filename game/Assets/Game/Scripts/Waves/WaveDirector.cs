using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace PathogenCommander
{
    /// <summary>
    /// The body's answer in waves (design doc sections 6.2, 7.4 and 9).
    /// Day 1 starts with a calm. Then each day: a wave of immune cells, then a calm for the shop.
    /// The body grows stronger every day; adaptive cells only appear from the day set in Wave settings
    /// (killer T from day 5, antibodies from day 6, because adaptive immunity takes days to develop).
    /// Also runs the cough: the more of the airway is infected, the more often Ali coughs.
    /// </summary>
    public class WaveDirector : MonoBehaviour
    {
        public int Day { get; private set; }
        public float PhaseEndsAt { get; private set; }
        public int WaveRemaining => waveAlive.Count + toSpawn.Count;
        public int WavesSurvived { get; private set; }
        /// <summary>Days the adaptive cells come later, from dendritic cells you caught (section 12.3).</summary>
        public int AdaptiveDelay { get; private set; }

        public void DelayAdaptive(int days) => AdaptiveDelay = Mathf.Clamp(AdaptiveDelay + days, 0, settings.maxAdaptiveDelay);

        /// <summary>The first day an entry appears, after any delay from caught dendritic cells.</summary>
        public int FirstDayOf(WaveEntry e) => e.firstDay >= settings.adaptiveFromDay ? e.firstDay + AdaptiveDelay : e.firstDay;

        GameSession session;
        WaveSettings settings;
        readonly List<ImmuneCell> waveAlive = new List<ImmuneCell>();
        readonly Queue<(UnitDefinition def, bool vaccine)> toSpawn = new Queue<(UnitDefinition, bool)>();
        readonly HashSet<UnitDefinition> seenBefore = new HashSet<UnitDefinition>();
        float nextSpawn, nextCoughCheck;

        void Awake() => session = GetComponent<GameSession>();

        public void Begin()
        {
            settings = session.Config.waves;
            Day = 1;
            EventBus.Publish(new DayStarted { day = Day });
            StartCalm(settings.firstCalmDuration);
        }

        void StartCalm(float duration)
        {
            session.Phase = MatchPhase.Calm;
            PhaseEndsAt = Time.time + duration;
            EventBus.Publish(new CalmStarted { day = Day, duration = duration });
        }

        /// <summary>Debug key (editor only): end the wave now, as if it pulled back.</summary>
        public void DebugEndWave() { if (session.Phase == MatchPhase.Wave) EndWave(true); }

        /// <summary>Skip the rest of the calm (the "ready" button in the shop).</summary>
        public void StartWaveNow()
        {
            if (session.Phase == MatchPhase.Calm) PhaseEndsAt = Time.time;
        }

        void Update()
        {
            if (session.Phase == MatchPhase.Calm)
            {
                // The body hasn't noticed you yet (the hand, the mouth, the stomach): the first calm waits.
                if (Day == 1 && session.FrontIndex < settings.wavesFromRegion)
                    PhaseEndsAt = Mathf.Max(PhaseEndsAt, Time.time + settings.firstCalmDuration);
                else if (Time.time >= PhaseEndsAt) StartWave();
            }
            else if (session.Phase == MatchPhase.Wave)
            {
                SpawnFromQueue();
                waveAlive.RemoveAll(c => c == null || !c.IsAlive);
                if (toSpawn.Count == 0 && waveAlive.Count == 0) EndWave(false);
                else if (Time.time >= PhaseEndsAt) EndWave(true);
                Cough();
            }
        }

        // ---------- Waves ----------

        void StartWave()
        {
            session.Phase = MatchPhase.Wave;
            PhaseEndsAt = Time.time + settings.maxWaveDuration;
            toSpawn.Clear();

            var list = new List<(UnitDefinition, bool)>();
            foreach (var e in settings.entries)
            {
                int first = FirstDayOf(e);
                if (e.unit == null || Day < first) continue;
                int n = Mathf.Min(e.maxCount, e.baseCount + Mathf.FloorToInt(e.extraPerDay * (Day - first)));
                for (int i = 0; i < n; i++) list.Add((e.unit, false));
            }
            // Vaccinated Ali: antibodies against the normal form are there from day one (section 9.4).
            if (session.Vaccinated && settings.vaccineAntibody != null)
                for (int i = 0; i < settings.vaccineAntibodyCount + Day - 1; i++) list.Add((settings.vaccineAntibody, true));

            // Mix the kinds so a wave doesn't arrive in blocks.
            for (int i = list.Count - 1; i > 0; i--) { int j = Random.Range(0, i + 1); (list[i], list[j]) = (list[j], list[i]); }
            foreach (var x in list) toSpawn.Enqueue(x);

            EventBus.Publish(new WaveStarted { day = Day, enemyCount = list.Count });

            // A dendritic cell comes with the wave, looking for a sample to carry to the lymph node (section 12.3).
            if (settings.dendriticUnit != null && Day >= settings.dendriticFromDay)
            {
                var dc = SpawnImmune(settings.dendriticUnit, SpawnPoint());
                if (dc != null && seenBefore.Add(settings.dendriticUnit))
                    EventBus.Publish(new RadioMessage { text = $"{settings.dendriticUnit.displayName} incoming! If it grabs a sample, catch it." });
            }
            nextSpawn = Time.time;
            nextCoughCheck = Time.time + settings.coughCheckInterval;
        }

        void SpawnFromQueue()
        {
            while (toSpawn.Count > 0 && Time.time >= nextSpawn)
            {
                var (def, vaccine) = toSpawn.Dequeue();
                nextSpawn = Time.time + settings.spawnInterval;
                var cell = SpawnImmune(def, SpawnPoint());
                if (cell == null) continue;
                cell.PartOfWave = true;
                if (vaccine) cell.FixedAntibodyForm = session.Config.playerForms.Count > 0 ? session.Config.playerForms[0] : null;
                waveAlive.Add(cell);

                if (seenBefore.Add(def))
                    EventBus.Publish(new RadioMessage { text = $"{def.displayName} incoming!" });
            }
        }

        Vector3 SpawnPoint()
        {
            // Immune cells arrive in the front region, and sometimes in the region behind it:
            // the body attacks the regions you hold, too (section 7.3).
            var regions = session.Regions;
            if (regions.Count == 0) return session.transform.position;
            int index = Mathf.Min(session.FrontIndex, regions.Count - 1);
            if (index > 0 && Random.value < 0.3f) index--;
            var r = regions[index];
            if (r.immuneSpawnPoints.Count > 0)
            {
                var p = r.immuneSpawnPoints[Random.Range(0, r.immuneSpawnPoints.Count)];
                if (p != null) return p.position + Random.insideUnitSphere * 2f;
            }
            return r.transform.position;
        }

        public ImmuneCell SpawnImmune(UnitDefinition def, Vector3 position, bool dayGrowth = true)
        {
            if (!NavMesh.SamplePosition(position, out var hit, 6f, NavMesh.AllAreas)) return null;
            var go = new GameObject(def.displayName);
            go.transform.SetParent(GameSession.ImmuneRoot, false);
            go.transform.position = hit.position;
            go.AddComponent<NavMeshAgent>();
            var cell = go.AddComponent<ImmuneCell>();
            // The body grows stronger every day (section 7.4).
            var s = settings != null ? settings : session.Config.waves;
            cell.Init(def, dayGrowth ? 1f + s.healthGrowthPerDay * Mathf.Max(0, Day - 1) : 1f);
            return cell;
        }

        void EndWave(bool timedOut)
        {
            if (timedOut)
            {
                // The wave pulls back so the calm is really calm.
                foreach (var c in waveAlive) if (c != null && c.IsAlive) c.Remove();
                toSpawn.Clear();
            }
            waveAlive.RemoveAll(c => c == null || !c.IsAlive);

            WavesSurvived++;
            EventBus.Publish(new WaveEnded { day = Day });
            session.AddPoints(session.Config.rules.pointsPerWaveSurvived);
            Day++;
            EventBus.Publish(new DayStarted { day = Day });
            StartCalm(settings.calmDuration);
        }

        // ---------- Cough (section 9.1) ----------

        void Cough()
        {
            if (!settings.coughEnabled || Day < settings.coughFromDay || Time.time < nextCoughCheck) return;
            nextCoughCheck = Time.time + settings.coughCheckInterval;

            int taken = 0, total = 0;
            foreach (var r in session.Regions)
            {
                if (!r.IsOpen) continue;
                total += r.Cells.Count;
                taken += r.CellsTaken;
            }
            float infected = total > 0 ? (float)taken / total : 0f;
            if (Random.value > infected * settings.coughMaxChance) return;

            // A cough throws out part of the army in the field (not the ones sheltering with the commander).
            var field = new List<Unit>();
            foreach (var u in Unit.Red) if (u is PathogenUnit p && !p.WithCommander) field.Add(u);
            int n = Mathf.RoundToInt(field.Count * settings.coughFraction);
            for (int i = 0; i < n && field.Count > 0; i++)
            {
                int k = Random.Range(0, field.Count);
                Effects.Pop(field[k].transform.position, field[k].Definition.color, field[k].Definition.size);
                field[k].Remove();
                field.RemoveAt(k);
            }
            CameraShake.Add(0.6f);
            EventBus.Publish(new CoughHappened { unitsThrownOut = n });
            var cfg = session.Config;
            Ticker.Post(n > 0 ? cfg.expelLine.Replace("{n}", n.ToString()) : cfg.expelSoftLine);
        }
    }
}
