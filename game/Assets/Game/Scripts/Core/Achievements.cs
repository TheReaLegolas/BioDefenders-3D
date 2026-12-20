using System.Collections.Generic;
using UnityEngine;

namespace PathogenCommander
{
    /// <summary>
    /// Achievements and records (design doc section 13.5). Saved on this computer per participant code,
    /// so students who share a computer in the experiment don't see each other's progress.
    /// Achievements that need parts not built yet (other routes, defense mode) are listed but can't be earned.
    /// GameSession.EndMatch calls MatchEnding before MatchEnded goes out, so the logger sees this match's results.
    /// </summary>
    [RequireComponent(typeof(GameSession))]
    public class Achievements : MonoBehaviour
    {
        public class Info
        {
            public string id, name, how;
            /// <summary>Empty = can be earned now; otherwise what it's waiting for.</summary>
            public string comesWith = "";
        }

        /// <summary>The approved list (section 13.5), in its order.</summary>
        public static readonly Info[] All =
        {
            new Info { id = "never_look_back", name = "Never look back", how = "Win without a single retreat." },
            new Info { id = "one_of_a_kind", name = "One of a kind", how = "Win firing only one form of virus." },
            new Info { id = "shot_through", name = "Shot through", how = "Make a vaccinated Ali sick with the flu." },
            new Info { id = "secret_route", name = "???", how = "Find the secret route.", comesWith = "the wound route" },
            new Info { id = "fast_and_furious", name = "Fast and furious", how = "Win a route in under 20 minutes." },
            new Info { id = "every_way_in", name = "Every way in", how = "Win all five routes.", comesWith = "the other routes" },
            new Info { id = "antibody_hero", name = "Antibody hero", how = "Win a defense match." },
            new Info { id = "doctors_orders", name = "Doctor's orders", how = "Stop the flu without giving antibiotics." },
            new Info { id = "survival_of_the_fittest", name = "Survival of the fittest", how = "Win with the superbug.", comesWith = "the MRSA route" },
            new Info { id = "caught_red_handed", name = "Caught red-handed", how = "Catch 5 dendritic cells in one match before they reach the lymph node." },
        };

        const float FastWinSeconds = 20f * 60f;
        const int RedHandedCatches = 5;

        public static Achievements Instance { get; private set; }

        GameSession session;
        readonly HashSet<string> earned = new HashSet<string>();
        readonly HashSet<UnitDefinition> formsFired = new HashSet<UnitDefinition>();
        int retreats, dendriticCaught;
        string loadedFor;

        /// <summary>Achievement ids earned for the first time in this match (for the end screen and the log).</summary>
        public readonly List<string> EarnedThisMatch = new List<string>();
        /// <summary>True if this match set a new fastest time.</summary>
        public bool NewRecordThisMatch { get; private set; }

        void Awake()
        {
            Instance = this;
            session = GetComponent<GameSession>();
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        void OnEnable()
        {
            EventBus.Subscribe<MatchStarted>(OnStarted);
            EventBus.Subscribe<RetreatStarted>(OnRetreat);
            EventBus.Subscribe<UnitFired>(OnFired);
            EventBus.Subscribe<DendriticCaught>(OnCaught);
        }

        void OnDisable()
        {
            EventBus.Unsubscribe<MatchStarted>(OnStarted);
            EventBus.Unsubscribe<RetreatStarted>(OnRetreat);
            EventBus.Unsubscribe<UnitFired>(OnFired);
            EventBus.Unsubscribe<DendriticCaught>(OnCaught);
        }

        // ---------- Saving (PlayerPrefs, per participant code) ----------

        static string Who(string code) => string.IsNullOrEmpty(code) ? "anon" : code.ToUpperInvariant();
        static string EarnedKey(string code) => "achievements_" + Who(code);
        static string RecordKey(string code, string route, string category) => $"record_{Who(code)}_{route}_{category}";

        void EnsureLoaded()
        {
            string code = session.ParticipantCode;
            if (loadedFor == code) return;
            loadedFor = code;
            earned.Clear();
            foreach (var id in PlayerPrefs.GetString(EarnedKey(code), "").Split(',')) if (id.Length > 0) earned.Add(id);
        }

        public bool Has(string id) { EnsureLoaded(); return earned.Contains(id); }
        public int EarnedCount { get { EnsureLoaded(); return earned.Count; } }

        /// <summary>Fastest win in seconds on this route ("normal" or "secret"), or -1.</summary>
        public float BestTime(string category = "normal") =>
            PlayerPrefs.GetFloat(RecordKey(session.ParticipantCode, session.Config.routeId, category), -1f);

        void Earn(string id)
        {
            EnsureLoaded();
            if (!earned.Add(id)) return;
            PlayerPrefs.SetString(EarnedKey(session.ParticipantCode), string.Join(",", earned));
            PlayerPrefs.Save();
            EarnedThisMatch.Add(id);
            var info = System.Array.Find(All, a => a.id == id);
            // A gun this achievement opens (8.6, only when guns come from achievements).
            string gun = OpensGun(id, out int key);
            if (info != null && session.Phase != MatchPhase.Ended)
                EventBus.Publish(new BannerMessage { main = "Achievement!", sub = gun == null ? info.name : $"{info.name} · new gun: {gun} ({key})" });
            if (gun != null) Radio.Say($"New gun: {gun}! Press {key} to try it.");
        }

        /// <summary>The gun an achievement opens, if guns come from achievements (else null). key = its number key.</summary>
        public string OpensGun(string id, out int key)
        {
            key = 0;
            var w = session != null ? session.Weapons : null;
            if (w == null || !w.gunsFromAchievements) return null;
            for (int i = 0; i < w.guns.Length; i++)
                if (!w.guns[i].startsUnlocked && w.guns[i].unlockAchievement == id) { key = i + 1; return w.guns[i].displayName; }
            return null;
        }

        // ---------- During the match ----------

        void OnStarted(MatchStarted e)
        {
            retreats = 0; dendriticCaught = 0;
            formsFired.Clear(); EarnedThisMatch.Clear();
            NewRecordThisMatch = false;
            EnsureLoaded();
        }

        void OnRetreat(RetreatStarted e) => retreats++;
        void OnFired(UnitFired e) { if (e.definition != null) formsFired.Add(e.definition); }

        void OnCaught(DendriticCaught e)
        {
            if (++dendriticCaught >= RedHandedCatches) Earn("caught_red_handed");
        }

        /// <summary>Defense mode opens after the first win (design 14): any attack record for this code on this route.</summary>
        public static bool HasWon(string code, string routeId)
        {
            if (string.IsNullOrEmpty(code)) return false;
            return PlayerPrefs.GetFloat(RecordKey(code, routeId, "normal"), -1f) >= 0f
                || PlayerPrefs.GetFloat(RecordKey(code, routeId, "secret"), -1f) >= 0f;
        }

        /// <summary>Called by GameSession.EndMatch just before MatchEnded is published.</summary>
        public void MatchEnding(MatchResult result)
        {
            bool win = result == MatchResult.Win || result == MatchResult.Sepsis;
            if (!win) return;
            if (session.IsDefense)
            {
                Earn("antibody_hero");
                if (DefenseMode.Instance != null && !DefenseMode.Instance.AntibioticGiven) Earn("doctors_orders");
                return;   // the other achievements and the fastest-time record are for attack mode
            }
            float time = session.ElapsedTime;
            if (retreats == 0) Earn("never_look_back");
            if (formsFired.Count == 1) Earn("one_of_a_kind");
            if (session.Vaccinated && session.Config.routeId == "flu") Earn("shot_through");   // the flu shot; the norovirus box is hand washing
            if (time < FastWinSeconds) Earn("fast_and_furious");
            if (result == MatchResult.Sepsis) Earn("secret_route");

            string key = RecordKey(session.ParticipantCode, session.Config.routeId, result == MatchResult.Sepsis ? "secret" : "normal");
            float best = PlayerPrefs.GetFloat(key, -1f);
            if (best < 0f || time < best)
            {
                PlayerPrefs.SetFloat(key, time);
                PlayerPrefs.Save();
                NewRecordThisMatch = true;
            }
        }
    }
}
