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

        Commander commander;
        float nextFire, nextMelee, nextRecallRadio;

        void Awake() => commander = GetComponent<Commander>();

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
            if (GameInput.HoldToggleDown) ToggleHold();
            if (GameInput.MeleeDown && Time.time >= nextMelee) Melee();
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
                ? hit.point
                : ray.origin + ray.direction * s.maxFireDistance;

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

        void ToggleHold()
        {
            Army.ToggleHold(transform.position);
            Radio.Say(Army.Holding ? "Army: holding this spot. (G to bring them along)" : "Army: following you.");
        }

        void Melee()
        {
            var s = commander.Settings;
            nextMelee = Time.time + s.meleeCooldown;
            LastMeleeTime = Time.time;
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
                Damage.Deal(u, new DamageInfo(DamageType.Physical, s.meleeDamage, commander));
                hits++;
            }
            if (hits > 0) CameraShake.Add(0.15f);
        }
    }
}
