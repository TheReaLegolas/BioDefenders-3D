using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

namespace PathogenCommander
{
    /// <summary>
    /// Listens to the event bus and writes one MatchRecord per match (design doc section 16).
    /// Records are kept on this computer (in the browser's storage for the web build) and can be
    /// downloaded as CSV or JSON from the end screen or the pause menu.
    /// </summary>
    public class MatchLogger : MonoBehaviour
    {
        const string FileName = "pathogen_commander_matches.json";

        public MatchRecord Current { get; private set; }
        public int CardsShown { get; set; }
        public int CalmCardsShown { get; set; }

        GameSession session;
        readonly Dictionary<UnitDefinition, int> fired = new Dictionary<UnitDefinition, int>();
        readonly Dictionary<string, int> guns = new Dictionary<string, int>();
        readonly Dictionary<string, int> specials = new Dictionary<string, int>();
        string furthest = "";

        static string StorePath => Path.Combine(Application.persistentDataPath, FileName);

        void Awake() => session = GetComponent<GameSession>();

        void OnEnable()
        {
            EventBus.Subscribe<MatchStarted>(OnStarted);
            EventBus.Subscribe<MatchEnded>(OnEnded);
            EventBus.Subscribe<UnitFired>(OnFired);
            EventBus.Subscribe<RegionCaptured>(OnCaptured);
            EventBus.Subscribe<RegionLost>(OnLost);
            EventBus.Subscribe<RetreatStarted>(OnRetreat);
            EventBus.Subscribe<CellInfected>(OnInfected);
            EventBus.Subscribe<CellDestroyed>(OnCellDestroyed);
            EventBus.Subscribe<UnitDied>(OnUnitDied);
            EventBus.Subscribe<CoughHappened>(OnCough);
            EventBus.Subscribe<VomitHappened>(OnVomit);
            EventBus.Subscribe<HandsWashed>(OnWash);
            EventBus.Subscribe<CommanderDied>(OnCommanderDied);
            EventBus.Subscribe<MutationBought>(OnMutation);
            EventBus.Subscribe<DendriticCaught>(OnDendriticCaught);
            EventBus.Subscribe<DendriticEscaped>(OnDendriticEscaped);
            EventBus.Subscribe<AntibioticGiven>(OnAntibiotic);
            EventBus.Subscribe<BossDefeated>(OnBoss);
            EventBus.Subscribe<GunFired>(OnGun);
            EventBus.Subscribe<SpecialUsed>(OnSpecial);
        }

        void OnDisable()
        {
            EventBus.Unsubscribe<MatchStarted>(OnStarted);
            EventBus.Unsubscribe<MatchEnded>(OnEnded);
            EventBus.Unsubscribe<UnitFired>(OnFired);
            EventBus.Unsubscribe<RegionCaptured>(OnCaptured);
            EventBus.Unsubscribe<RegionLost>(OnLost);
            EventBus.Unsubscribe<RetreatStarted>(OnRetreat);
            EventBus.Unsubscribe<CellInfected>(OnInfected);
            EventBus.Unsubscribe<CellDestroyed>(OnCellDestroyed);
            EventBus.Unsubscribe<UnitDied>(OnUnitDied);
            EventBus.Unsubscribe<CoughHappened>(OnCough);
            EventBus.Unsubscribe<VomitHappened>(OnVomit);
            EventBus.Unsubscribe<HandsWashed>(OnWash);
            EventBus.Unsubscribe<CommanderDied>(OnCommanderDied);
            EventBus.Unsubscribe<MutationBought>(OnMutation);
            EventBus.Unsubscribe<DendriticCaught>(OnDendriticCaught);
            EventBus.Unsubscribe<DendriticEscaped>(OnDendriticEscaped);
            EventBus.Unsubscribe<AntibioticGiven>(OnAntibiotic);
            EventBus.Unsubscribe<BossDefeated>(OnBoss);
            EventBus.Unsubscribe<GunFired>(OnGun);
            EventBus.Unsubscribe<SpecialUsed>(OnSpecial);
        }

        void OnStarted(MatchStarted e)
        {
            fired.Clear();
            guns.Clear();
            specials.Clear();
            furthest = session.Front != null ? session.Front.displayName : "";
            Current = new MatchRecord
            {
                participantCode = e.participantCode,
                matchNumber = CountMatchesOf(e.participantCode) + 1,
                startedAt = DateTime.Now.ToString("s", CultureInfo.InvariantCulture),
                coop = false,
                mode = session.IsDefense ? "defense" : "attack",
                route = session.Config.routeId,
                vaccinated = e.vaccinated,
                gameVersion = Application.version,
            };
        }

        void OnFired(UnitFired e)
        {
            if (Current == null) return;
            fired.TryGetValue(e.definition, out int n);
            fired[e.definition] = n + 1;
            Current.unitsFiredTotal++;
            // Key teaching moment: using the mutant form against a vaccinated Ali (section 12.1, goal 6).
            var normal = session.Config.playerForms.Count > 0 ? session.Config.playerForms[0] : null;
            if (session.Vaccinated && e.definition != normal) Current.mutantUsedAgainstVaccinated = true;
        }

        void OnCaptured(RegionCaptured e)
        {
            if (Current == null) return;
            Current.regionsCaptured++;
            if (session.Front != null) furthest = session.Front.displayName;
        }

        void OnLost(RegionLost e) { if (Current != null) Current.regionsLost++; }
        void OnRetreat(RetreatStarted e) { if (Current != null) Current.retreats++; }
        void OnInfected(CellInfected e) { if (Current != null) Current.cellsInfected++; }
        void OnCellDestroyed(CellDestroyed e) { if (Current != null && e.cause == DamageType.KillerT) Current.factoriesDestroyedByKillerT++; }
        void OnUnitDied(UnitDied e) { if (Current != null && e.unit.Team == Team.Red) Current.unitsLostToImmuneSystem++; }
        void OnCough(CoughHappened e) { if (Current != null) Current.coughs++; }
        void OnVomit(VomitHappened e) { if (Current != null) Current.vomits++; }
        void OnWash(HandsWashed e) { if (Current != null) { Current.handWashes++; Current.washedOff += e.unitsWashedOff; } }
        void OnCommanderDied(CommanderDied e) { if (Current != null) Current.commanderDeaths++; }
        void OnMutation(MutationBought e) { if (Current != null) Current.mutationsBought.Add(e.mutation.id); }
        void OnDendriticCaught(DendriticCaught e) { if (Current != null) Current.dendriticCellsCaught++; }
        void OnDendriticEscaped(DendriticEscaped e) { if (Current != null) Current.dendriticCellsEscaped++; }
        void OnAntibiotic(AntibioticGiven e) { if (Current != null) Current.antibioticEventSeen = true; }
        void OnBoss(BossDefeated e) { if (Current != null) Current.bossDefeated = true; }

        void OnGun(GunFired e)
        {
            var g = session.Weapons.guns;
            string name = e.gun >= 0 && e.gun < g.Length ? g[e.gun].shortText.ToLowerInvariant() : "gun" + (e.gun + 1);
            guns.TryGetValue(name, out int n);
            guns[name] = n + 1;
        }

        void OnSpecial(SpecialUsed e)
        {
            string name = e.kind.ToString().ToLowerInvariant();
            specials.TryGetValue(name, out int n);
            specials[name] = n + 1;
        }

        static string Join(Dictionary<string, int> d)
        {
            var sb = new StringBuilder();
            foreach (var kv in d) sb.Append(sb.Length > 0 ? ";" : "").Append(kv.Key).Append('=').Append(kv.Value);
            return sb.ToString();
        }

        void OnEnded(MatchEnded e)
        {
            if (Current == null) return;
            Current.result = e.result.ToString().ToLowerInvariant();
            Current.resultReason = e.reason;
            Current.durationSeconds = Mathf.Round(session.ElapsedTime * 10f) / 10f;
            Current.wavesSurvived = session.Waves.WavesSurvived;
            Current.dayReached = session.Waves.Day;
            Current.gunsOpen = session.IsDefense ? "" : session.OpenGuns();
            Current.fpsAverage = PerfOverlay.AverageFps;
            Current.fpsLow = PerfOverlay.LowFps;
            Current.graphics = GraphicsQuality.Name;
            var defense = DefenseMode.Instance;
            if (session.IsDefense && defense != null)
            {
                Current.wavesSurvived = defense.WavesSurvived;
                Current.dayReached = defense.Day;
                Current.virusesKilled = defense.VirusesKilled;
                Current.energySpent = defense.EnergySpent;
                Current.healthyEndPercent = Mathf.RoundToInt(defense.Healthy01 * 100f);
                Current.healthyLowestPercent = Mathf.RoundToInt(defense.LowestHealthy01 * 100f);
                Current.feverSeconds = Mathf.RoundToInt(defense.FeverSeconds);
                Current.antibioticUsed = defense.AntibioticGiven;
                var carry = LymphNodeCarry.Instance;
                if (carry != null) { Current.carryDay = carry.FirstDeliveryDay; Current.samplesCarried = carry.Carried.Count; }
            }
            Current.furthestRegion = furthest;
            Current.cardsShown = CardsShown;
            Current.calmCardsShown = CalmCardsShown;
            Current.achievementsEarned.Clear();
            if (Achievements.Instance != null)
            {
                Current.achievementsEarned.AddRange(Achievements.Instance.EarnedThisMatch);
                Current.newRecord = Achievements.Instance.NewRecordThisMatch;
            }
            Current.encyclopediaCardsOpened = Encyclopedia.Instance != null ? Encyclopedia.Instance.OpenedThisMatch : 0;
            Current.defeatCause = e.result == MatchResult.Loss && LossCauses.Instance != null ? LossCauses.Instance.MainCauseId : "";
            Current.gunsFired = Join(guns);
            Current.specialsUsed = Join(specials);
            Current.formsFired.Clear();
            foreach (var kv in fired) Current.formsFired.Add(new FormCount { form = kv.Key.formId, fired = kv.Value });

            var all = Load();
            all.matches.Add(Current);
            Save(all);
        }

        // ---------- Storage ----------

        public static MatchRecordList Load()
        {
            try
            {
                if (File.Exists(StorePath))
                    return JsonUtility.FromJson<MatchRecordList>(File.ReadAllText(StorePath)) ?? new MatchRecordList();
            }
            catch (Exception ex) { Debug.LogWarning("Could not read saved matches: " + ex.Message); }
            return new MatchRecordList();
        }

        static void Save(MatchRecordList list)
        {
            try { File.WriteAllText(StorePath, JsonUtility.ToJson(list, true)); }
            catch (Exception ex) { Debug.LogError("Could not save the match: " + ex.Message); }
        }

        static int CountMatchesOf(string code)
        {
            int n = 0;
            foreach (var m in Load().matches) if (m.participantCode == code) n++;
            return n;
        }

        public static int SavedCount => Load().matches.Count;

        // ---------- Export ----------

        public static void DownloadJson()
        {
            FileDownload.Save($"pathogen_commander_{Stamp()}.json", JsonUtility.ToJson(Load(), true));
        }

        public static void DownloadCsv()
        {
            FileDownload.Save($"pathogen_commander_{Stamp()}.csv", ToCsv(Load()));
        }

        static string Stamp() => DateTime.Now.ToString("yyyy-MM-dd_HH-mm", CultureInfo.InvariantCulture);

        static string ToCsv(MatchRecordList list)
        {
            var sb = new StringBuilder();
            sb.AppendLine("participant_code,match_number,started_at,coop,mode,route,vaccinated,result,result_reason,duration_s,waves_survived,day_reached," +
                          "regions_captured,regions_lost,retreats,furthest_region,units_fired,forms_fired,mutant_vs_vaccinated,mutations," +
                          "cells_infected,factories_destroyed_by_killer_t,units_lost,coughs,commander_deaths,dendritic_caught,cards_shown,sepsis_found,game_version," +
                          "dendritic_escaped,antibiotic_event,boss_defeated,calm_cards_shown,defeat_cause,encyclopedia_cards_opened,achievements_earned,new_record,guns_fired,specials_used," +
                          "viruses_killed,energy_spent,healthy_end_pct,healthy_lowest_pct,carry_day,samples_carried,fever_s,antibiotic_used,guns_open,fps_avg,fps_low,graphics,hand_washes,washed_off,vomits");
            var inv = CultureInfo.InvariantCulture;
            foreach (var m in list.matches)
            {
                var forms = new StringBuilder();
                foreach (var f in m.formsFired) forms.Append(forms.Length > 0 ? ";" : "").Append(f.form).Append('=').Append(f.fired);
                sb.Append(Q(m.participantCode)).Append(',').Append(m.matchNumber).Append(',').Append(Q(m.startedAt)).Append(',')
                  .Append(m.coop ? 1 : 0).Append(',').Append(Q(m.mode)).Append(',').Append(Q(m.route)).Append(',').Append(m.vaccinated ? 1 : 0).Append(',')
                  .Append(Q(m.result)).Append(',').Append(Q(m.resultReason)).Append(',').Append(m.durationSeconds.ToString(inv)).Append(',')
                  .Append(m.wavesSurvived).Append(',').Append(m.dayReached).Append(',')
                  .Append(m.regionsCaptured).Append(',').Append(m.regionsLost).Append(',').Append(m.retreats).Append(',').Append(Q(m.furthestRegion)).Append(',')
                  .Append(m.unitsFiredTotal).Append(',').Append(Q(forms.ToString())).Append(',').Append(m.mutantUsedAgainstVaccinated ? 1 : 0).Append(',')
                  .Append(Q(string.Join(";", m.mutationsBought))).Append(',')
                  .Append(m.cellsInfected).Append(',').Append(m.factoriesDestroyedByKillerT).Append(',').Append(m.unitsLostToImmuneSystem).Append(',')
                  .Append(m.coughs).Append(',').Append(m.commanderDeaths).Append(',').Append(m.dendriticCellsCaught).Append(',').Append(m.cardsShown).Append(',')
                  .Append(m.sepsisRouteFound ? 1 : 0).Append(',').Append(Q(m.gameVersion)).Append(',')
                  .Append(m.dendriticCellsEscaped).Append(',').Append(m.antibioticEventSeen ? 1 : 0).Append(',').Append(m.bossDefeated ? 1 : 0).Append(',').Append(m.calmCardsShown).Append(',').Append(Q(m.defeatCause)).Append(',').Append(m.encyclopediaCardsOpened).Append(',')
                  .Append(Q(string.Join(";", m.achievementsEarned))).Append(',').Append(m.newRecord ? 1 : 0).Append(',')
                  .Append(Q(m.gunsFired)).Append(',').Append(Q(m.specialsUsed)).Append(',')
                  .Append(m.virusesKilled).Append(',').Append(m.energySpent).Append(',').Append(m.healthyEndPercent).Append(',').Append(m.healthyLowestPercent).Append(',')
                  .Append(m.carryDay).Append(',').Append(m.samplesCarried).Append(',').Append(m.feverSeconds).Append(',').Append(m.antibioticUsed ? 1 : 0).Append(',').Append(Q(m.gunsOpen)).Append(',')
                  .Append(m.fpsAverage).Append(',').Append(m.fpsLow).Append(',').Append(Q(m.graphics)).Append(',')
                  .Append(m.handWashes).Append(',').Append(m.washedOff).Append(',').Append(m.vomits).AppendLine();
            }
            return sb.ToString();
        }

        static string Q(string s) => "\"" + (s ?? "").Replace("\"", "\"\"") + "\"";
    }
}
