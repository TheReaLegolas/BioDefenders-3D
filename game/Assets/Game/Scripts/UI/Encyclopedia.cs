using System.Collections.Generic;
using UnityEngine;

namespace PathogenCommander
{
    /// <summary>
    /// The encyclopedia (design doc section 13): a card for everything you've met, optional and collectible.
    /// Saved on this computer, so it fills up over several matches. Shown as a page of the Tab screen.
    /// A unit counts as met when it comes within MeetDistance of you; body events when they happen.
    /// </summary>
    [RequireComponent(typeof(GameSession))]
    public class Encyclopedia : MonoBehaviour
    {
        public class Entry
        {
            public string id, name, text, group;
            public Color color;
        }

        const string SaveKey = "encyclopedia_met";
        const float MeetDistance = 30f;

        public static Encyclopedia Instance { get; private set; }

        public readonly List<Entry> Entries = new List<Entry>();
        readonly Dictionary<string, Entry> byId = new Dictionary<string, Entry>();
        readonly HashSet<string> met = new HashSet<string>();
        readonly HashSet<string> openedThisMatch = new HashSet<string>();

        /// <summary>Different cards the player opened this match (logged as encyclopedia_cards_opened).</summary>
        public int OpenedThisMatch => openedThisMatch.Count;
        public int MetCount => met.Count;

        GameSession session;
        float nextScan;

        // Body events: id, name, text. Facts in docs/biology_to_check.md (93-96).
        static readonly string[,] Events =
        {
            { "event:cough", "Cough", "Coughing is a reflex that blasts mucus, and whatever is stuck in it, out of the airway. It protects the lungs, but it also spreads flu: the droplets from a cough carry viruses to other people.", "flu" },
            { "event:interferon", "Interferon", "Interferon is an alarm signal. A cell infected by a virus releases it, and the cells around it switch on defences that make it harder for the virus to copy itself inside them.", "" },
            { "event:fever", "Fever", "In a fever, the brain turns the body's temperature up in answer to signals from the immune system. Many microbes copy themselves worse when it's warmer, and some immune cells work better.", "" },
            { "event:antibiotics", "Antibiotics", "Antibiotics are medicines that kill bacteria or stop them from growing. They don't work on viruses like flu, and using them when they aren't needed helps bacteria become resistant.", "" },
            // Norovirus route (step 6, docs/plan_step_6_norovirus.md; facts 121-134).
            { "event:handwash", "Hand washing", "Washing with soap and running water for about 20 seconds lifts germs off the skin and rinses them away. The spots people miss most are the fingertips, the thumbs, between the fingers and under the nails. Hand gel works against many germs, but less well against norovirus: soap and water are better.", "noro" },
            { "event:acid", "Stomach acid", "The stomach makes hydrochloric acid strong enough to kill many of the germs we swallow. Norovirus gets through: its protein shell has no fatty envelope and stays stable in acid. Flu, which has a fatty envelope, would not.", "noro" },
            { "event:pylorus", "Pyloric sphincter", "A ring of muscle at the stomach's exit. It opens a little at a time to let mashed-up food through into the small intestine.", "noro" },
            { "event:peristalsis", "Peristalsis", "Waves of muscle squeezing push food down the food pipe and along the gut, one way only. It works even when you're upside down.", "noro" },
            { "event:villi", "Villi", "The small intestine is lined with millions of tiny finger-shaped villi, which give it a huge surface for taking in food and water. Norovirus infects the cells on the villi. When those cells die the villi get shorter, and the gut takes in less water.", "noro" },
            { "event:vomit", "Vomiting", "Vomiting throws the stomach's contents out through the mouth. Norovirus makes people vomit suddenly and hard, and the virus in the droplets and on surfaces can infect the next person. That's why people with norovirus should stay home until two days after they feel better.", "noro" },
            { "event:diarrhea", "Diarrhea", "When the gut lining is damaged it can't take water back in, so the gut empties fast and watery. That washes many viruses out, and they reach the next person through hands that weren't washed after the toilet.", "noro" },
        };

        void Awake()
        {
            Instance = this;
            session = GetComponent<GameSession>();
            foreach (var id in PlayerPrefs.GetString(SaveKey, "").Split(',')) if (id.Length > 0) met.Add(id);
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        void Start()
        {
            var cfg = session.Config;
            if (cfg == null) return;
            foreach (var f in cfg.playerForms) AddUnit(f, "Your viruses");
            if (cfg.waves != null)
            {
                foreach (var e in cfg.waves.entries) AddUnit(e.unit, "Immune system");
                AddUnit(cfg.waves.dendriticUnit, "Immune system");
            }
            foreach (var u in Unit.Blue) AddUnit(u.Definition, "Immune system");   // cells already waiting in the level
            AddUnit(cfg.boss, "Immune system");
            for (int i = 0; i < Events.GetLength(0); i++)
                if (Events[i, 3] == "" || Events[i, 3] == cfg.routeId)
                    Add(new Entry { id = Events[i, 0], name = Events[i, 1], text = Events[i, 2], group = "The body", color = new Color(1f, 0.7f, 0.6f) });
        }

        void OnEnable()
        {
            EventBus.Subscribe<CoughHappened>(OnCough);
            EventBus.Subscribe<FeverChanged>(OnFever);
            EventBus.Subscribe<AntibioticGiven>(OnAntibiotic);
        }

        void OnDisable()
        {
            EventBus.Unsubscribe<CoughHappened>(OnCough);
            EventBus.Unsubscribe<FeverChanged>(OnFever);
            EventBus.Unsubscribe<AntibioticGiven>(OnAntibiotic);
        }

        void OnCough(CoughHappened e) => Meet(session.Config != null ? session.Config.expelCardId : "event:cough", true);

        /// <summary>A body event happened (route mechanics call this): its card counts as met, with a radio line the first time.</summary>
        public static void MeetEvent(string id) { if (Instance != null) Instance.Meet(id, true); }
        void OnFever(FeverChanged e) => Meet("event:fever", true);
        void OnAntibiotic(AntibioticGiven e) => Meet("event:antibiotics", true);

        void Update()
        {
            if (session.Phase != MatchPhase.Calm && session.Phase != MatchPhase.Wave) return;
            if (Time.time < nextScan) return;
            nextScan = Time.time + 1f;
            var c = Commander.Instance;
            if (c == null) return;
            var at = c.transform.position;
            foreach (var u in Unit.Blue)
                if ((u.transform.position - at).sqrMagnitude < MeetDistance * MeetDistance) MeetUnit(u.Definition);
            foreach (var u in Unit.Red) { MeetUnit(u.Definition); break; }   // your own kind: met at once
            foreach (var cell in HostCell.All)
                if (cell.IsWarned) { Meet("event:interferon", true); break; }
        }

        void MeetUnit(UnitDefinition d)
        {
            if (d == null) return;
            AddUnit(d, d.team == Team.Red ? "Your viruses" : "Immune system");
            Meet(UnitId(d), false);
        }

        static string UnitId(UnitDefinition d) => "unit:" + d.formId;

        void AddUnit(UnitDefinition d, string group)
        {
            if (d == null) return;
            string text = !string.IsNullOrEmpty(d.longCardText) ? d.longCardText : d.cardText;
            if (string.IsNullOrEmpty(text)) return;
            Add(new Entry { id = UnitId(d), name = d.displayName, text = text, group = group, color = d.color });
        }

        void Add(Entry e)
        {
            if (byId.ContainsKey(e.id)) return;
            byId[e.id] = e;
            Entries.Add(e);
        }

        void Meet(string id, bool announce)
        {
            if (!byId.TryGetValue(id, out var e) || !met.Add(id)) return;
            PlayerPrefs.SetString(SaveKey, string.Join(",", met));
            PlayerPrefs.Save();
            if (announce) Radio.Say($"New encyclopedia card: {e.name} (Tab).");
        }

        public bool IsMet(Entry e) => met.Contains(e.id);

        /// <summary>The player opened a card (clicked it in the encyclopedia).</summary>
        public void Open(Entry e)
        {
            if (e != null && IsMet(e)) openedThisMatch.Add(e.id);
        }
    }
}
