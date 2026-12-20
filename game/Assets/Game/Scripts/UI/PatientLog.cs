using System.Collections.Generic;
using UnityEngine;

namespace PathogenCommander
{
    /// <summary>
    /// Writes Ali's patient log into the news ticker (design doc section 13) from game events.
    /// Lines live in NewsSettings (Game config → News); this only decides when. Never pauses the game.
    /// Other systems still post their own exact lines (fever, cough, antibiotics, symptoms per region).
    /// </summary>
    [RequireComponent(typeof(GameSession))]
    public class PatientLog : MonoBehaviour
    {
        GameSession session;
        NewsSettings news;
        readonly Dictionary<string[], List<int>> bags = new Dictionary<string[], List<int>>();
        float lastPost = -999f, quietAt = -1f;
        int infected, nextMilestone;
        string lastMutation = "";

        void Awake()
        {
            session = GetComponent<GameSession>();
            news = session.Config != null && session.Config.news != null ? session.Config.news : ScriptableObject.CreateInstance<NewsSettings>();
        }

        void OnEnable()
        {
            EventBus.Subscribe<DayStarted>(OnDay);
            EventBus.Subscribe<CalmStarted>(OnCalm);
            EventBus.Subscribe<WaveStarted>(OnWave);
            EventBus.Subscribe<MutationBought>(OnMutation);
            EventBus.Subscribe<RegionLost>(OnLost);
            EventBus.Subscribe<BossAppeared>(OnBoss);
            EventBus.Subscribe<BossDefeated>(OnBossDown);
            EventBus.Subscribe<DendriticCaught>(OnCaught);
            EventBus.Subscribe<DendriticEscaped>(OnEscaped);
            EventBus.Subscribe<CellInfected>(OnInfected);
        }

        void OnDisable()
        {
            EventBus.Unsubscribe<DayStarted>(OnDay);
            EventBus.Unsubscribe<CalmStarted>(OnCalm);
            EventBus.Unsubscribe<WaveStarted>(OnWave);
            EventBus.Unsubscribe<MutationBought>(OnMutation);
            EventBus.Unsubscribe<RegionLost>(OnLost);
            EventBus.Unsubscribe<BossAppeared>(OnBoss);
            EventBus.Unsubscribe<BossDefeated>(OnBossDown);
            EventBus.Unsubscribe<DendriticCaught>(OnCaught);
            EventBus.Unsubscribe<DendriticEscaped>(OnEscaped);
            EventBus.Unsubscribe<CellInfected>(OnInfected);
        }

        void Update()
        {
            if (quietAt > 0f && Time.time >= quietAt && session.Phase == MatchPhase.Calm)
            {
                quietAt = -1f;
                Post(news.quietCalm, false);
            }
        }

        void OnDay(DayStarted e) { if (e.day > 1) Post(news.dayStarted, true, e.day); }
        void OnCalm(CalmStarted e) { if (e.day > 1) quietAt = Time.time + news.quietLineDelay; }
        void OnWave(WaveStarted e) => quietAt = -1f;
        void OnMutation(MutationBought e) { lastMutation = e.mutation != null ? e.mutation.displayName : ""; Post(news.mutationBought, false); }
        void OnLost(RegionLost e) => Post(news.regionLost, true);
        void OnBoss(BossAppeared e) => Post(news.bossAppeared, true);
        void OnBossDown(BossDefeated e) => Post(news.bossDefeated, true);
        void OnCaught(DendriticCaught e) => Post(news.dendriticCaught, false);
        void OnEscaped(DendriticEscaped e) => Post(news.dendriticEscaped, true);

        void OnInfected(CellInfected e)
        {
            infected++;
            var m = news.infectedMilestones;
            if (m == null || nextMilestone >= m.Length || infected < m[nextMilestone]) return;
            var lines = news.milestoneLines;
            if (lines != null && nextMilestone < lines.Length && !string.IsNullOrEmpty(lines[nextMilestone]))
                Send(lines[nextMilestone]);
            nextMilestone++;
        }

        /// <summary>important = posts even right after another line; otherwise skipped if the log just spoke.</summary>
        void Post(string[] list, bool important, int day = 0)
        {
            if (list == null || list.Length == 0) return;
            if (!important && Time.time - lastPost < news.minGap) return;
            string line = Pick(list).Replace("{day}", day.ToString()).Replace("{mutation}", lastMutation);
            if (!string.IsNullOrEmpty(line)) Send(line);
        }

        void Send(string line)
        {
            lastPost = Time.time;
            Ticker.Post(line);
        }

        /// <summary>A random line not used since the list was last emptied (a shuffle bag), so lines don't repeat back to back.</summary>
        string Pick(string[] list)
        {
            if (!bags.TryGetValue(list, out var bag) || bag.Count == 0)
            {
                bag = new List<int>();
                for (int i = 0; i < list.Length; i++) bag.Add(i);
                bags[list] = bag;
            }
            int k = Random.Range(0, bag.Count);
            int index = bag[k];
            bag.RemoveAt(k);
            return list[index];
        }
    }
}
