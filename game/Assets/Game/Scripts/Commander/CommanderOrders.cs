using UnityEngine;

namespace PathogenCommander
{
    /// <summary>
    /// The commander's actions (design doc sections 5 and 8.1):
    /// left click fire, hold right click recall, G hold/follow, 1-4 forms, Q melee.
    /// "Your army is your ammo": you can only fire units that are with you.
    /// </summary>
    [RequireComponent(typeof(Commander))]
    public class CommanderOrders : MonoBehaviour
    {
        public int SelectedFormIndex { get; private set; }
        public bool Recalling { get; private set; }
        public float LastMeleeTime { get; private set; } = -999f;
        /// <summary>1-3: where you are in the combo (the 3rd hit is the heavy one).</summary>
        public int ComboStep { get; private set; }

        Commander commander;
        float nextFire, nextMelee, nextRecallRadio;

        void Awake() => commander = GetComponent<Commander>();

        void OnEnable() => EventBus.Subscribe<MutationBought>(OnMutationBought);
        void OnDisable() => EventBus.Unsubscribe<MutationBought>(OnMutationBought);

        // A newly unlocked form is selected at once, so the next left click fires it.
        void OnMutationBought(MutationBought e)
        {
            if (e.mutation == null || e.mutation.unlocksForm == null) return;
            int i = GameSession.Instance.Config.playerForms.IndexOf(e.mutation.unlocksForm);
            if (i >= 0) SelectedFormIndex = i;
        }

        public UnitDefinition SelectedForm
        {
            get
            {
                var forms = GameSession.Instance.Config.playerForms;
                return SelectedFormIndex < forms.Count ? forms[SelectedFormIndex] : null;
            }
        }

        void Update()
        {
            var session = GameSession.Instance;
            if (session == null || session.Phase == MatchPhase.NotStarted || session.Phase == MatchPhase.Ended) return;
            if (!commander.IsAlive) { Recalling = false; return; }

            int key = GameInput.FormKeyDown();
            if (key >= 0) SelectForm(key);

            if (Cursor.lockState != CursorLockMode.Locked) { Recalling = false; return; }

            if (GameInput.FireDown && Time.time >= nextFire) Fire();
            Recalling = GameInput.RecallHeld;
            if (Recalling) Recall();
            if (GameInput.UseDown) RecallAll();
            if (GameInput.HoldToggleDown) ToggleHold();
            if (GameInput.MeleeDown)
            {
                // In the air with the PB1-F2 slam unlocked, Q is a ground pound instead of a hit.
                var weapons = CommanderWeapons.Instance;
                if (weapons != null && weapons.TrySlam()) { }
                else if (Time.time >= nextMelee) Melee();
            }
        }

        void SelectForm(int index)
        {
            var session = GameSession.Instance;
            var forms = session.Config.playerForms;
            if (index >= forms.Count) return;
            var def = forms[index];
            if (!session.IsFormUnlocked(def))
            {
                // A locked choice always says why (section 5, feedback rules).
                Radio.Say($"{def.displayName} is locked. {def.lockedReason}");
                return;
            }
            SelectedFormIndex = index;
            Radio.Say($"{def.displayName} selected.");
        }

        void Fire()
        {
            var s = commander.Settings;
            var def = SelectedForm;
            if (def == null) return;

            var unit = Army.ClosestWithCommander(def, transform.position);
            if (unit == null)
            {
                Radio.Say(Army.Total == 0
                    ? "We have no army left!"
                    : $"No {def.displayName.ToLower()} units with me. Hold right click to call them back.");
                nextFire = Time.time + 0.4f;
                return;
            }

            var ray = commander.Eye.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            var point = Physics.Raycast(ray, out var hit, s.maxFireDistance, ~0, QueryTriggerInteraction.Ignore)
                ? hit.point + (hit.normal.y < 0.5f ? hit.normal * 0.8f : Vector3.zero)   // aimed at a wall: land in front of it
                : ray.origin + ray.direction * s.maxFireDistance;

            // Decide where it lands now, so it never flies off over a wall or into the sky.
            if (Army.ResolveLanding(transform.position, point, out var landing)) point = landing;
            unit.Launch(point, s.arcHeight);
            nextFire = Time.time + s.fireCooldown;
            CommanderLauncher.Kick();
            GameSession.Instance.RecordFired(def);
            EventBus.Publish(new UnitFired { definition = def });
        }

        void Recall()
        {
            var s = commander.Settings;
            var eye = commander.Eye.transform;
            int n = Army.Recall(eye.position, eye.forward, s.recallRange, s.recallHalfAngle);
            if (n > 0 && Time.time >= nextRecallRadio)
            {
                nextRecallRadio = Time.time + 2f;
                Radio.Say(n == 1 ? "One unit coming back." : $"{n} units coming back.");
            }
        }

        void RecallAll()
        {
            int n = Army.RecallAll(transform.position, commander.Settings.recallAllRange);
            Radio.Say(n == 0 ? "Everyone nearby is already with you." : $"Calling everyone back: {n} units coming.");
        }

        void ToggleHold()
        {
            Army.ToggleHold(transform.position);
            Radio.Say(Army.Holding ? "Army: holding this spot. (G to bring them along)" : "Army: following you.");
        }

        void Melee()
        {
            var s = commander.Settings;
            nextMelee = Time.time + s.meleeCooldown;
            ComboStep = Time.time - LastMeleeTime <= s.comboWindow && ComboStep < 3 ? ComboStep + 1 : 1;
            LastMeleeTime = Time.time;
            bool heavy = ComboStep == 3;
            CommanderLauncher.Swing();

            float cos = Mathf.Cos(s.meleeHalfAngle * Mathf.Deg2Rad);
            var origin = transform.position;
            var fwd = commander.FlatForward;
            int hits = 0;
            foreach (var u in Unit.Blue.ToArray())
            {
                var to = u.transform.position - origin; to.y = 0f;
                float d = to.magnitude;
                if (d > s.meleeRange + u.Definition.size * 0.5f) continue;
                if (d > 0.01f && Vector3.Dot(to / d, fwd) < cos) continue;
                Damage.Deal(u, new DamageInfo(DamageType.Physical, s.meleeDamage * (heavy ? s.comboDamageMultiplier : 1f), commander));
                // A hit cell lets go: it stops eating your units and gets knocked back.
                if (u.IsAlive && u is ImmuneCell cell)
                    cell.Stagger(s.meleeStun * (heavy ? 1.5f : 1f), fwd * s.meleeKnockback * (heavy ? s.comboKnockbackMultiplier : 1f));
                hits++;
            }
            if (hits > 0) CameraShake.Add(heavy ? 0.35f : 0.15f);
            if (heavy && hits > 0) Effects.Pop(origin + fwd * 1.5f + Vector3.up, new Color(1f, 0.6f, 0.9f), 1.6f);
        }
    }
}
