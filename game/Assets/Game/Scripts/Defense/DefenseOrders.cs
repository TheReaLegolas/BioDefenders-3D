using UnityEngine;

namespace PathogenCommander
{
    /// <summary>
    /// The commander's orders in defense mode (added by DefenseMode.Begin; CommanderOrders sits this mode out):
    /// 1-4 choose a kind of immune cell, left click throws one where you aim (it guards that spot),
    /// R calls everyone nearby back, G holds / follows, Q is the knife (it hits viruses here), F fever on / off.
    /// Your army is your ammo, like in attack mode (plan_step_4.md, choice 2).
    /// </summary>
    [RequireComponent(typeof(Commander))]
    public class DefenseOrders : MonoBehaviour
    {
        public static DefenseOrders Instance { get; private set; }
        public int Selected { get; private set; }

        Commander commander;
        float nextThrow, nextMelee, nextEmptyRadio;

        void Awake() { commander = GetComponent<Commander>(); Instance = this; }
        void OnDestroy() { if (Instance == this) Instance = null; }

        DefenseSettings S => DefenseMode.Instance != null ? DefenseMode.Instance.S : null;

        public DefenseRecruit SelectedRecruit => S != null && Selected < S.army.Count ? S.army[Selected] : null;

        /// <summary>0 = ready, 1 = just thrown (for the HUD).</summary>
        public float Cooldown01 => S == null ? 0f : Mathf.Clamp01((nextThrow - Time.time) / Mathf.Max(0.01f, S.throwCooldown));

        void Update()
        {
            var session = GameSession.Instance;
            if (!DefenseMode.Active || session == null || session.Phase == MatchPhase.Ended || !commander.IsAlive) return;

            int key = GameInput.GunKeyDown();
            if (key >= 0) Select(key);
            if (GameInput.StrainCycleDown) DefenseMode.Instance.ToggleFever();
            if (Cursor.lockState != CursorLockMode.Locked) return;

            if (GameInput.FireHeld && Time.time >= nextThrow) Throw();
            if (GameInput.RecallDown)
            {
                int n = DefenseMode.Instance.RecallAll(transform.position, commander.Settings.recallAllRange);
                Radio.Say(n == 0 ? "Everyone nearby is already with you." : $"Calling your cells back: {n} coming.");
            }
            if (GameInput.HoldToggleDown)
            {
                DefenseMode.Instance.ToggleHold(transform.position);
                Radio.Say(DefenseMode.Instance.Holding ? "Your cells guard this spot. (G to bring them along)" : "Your cells follow you.");
            }
            if (GameInput.MeleeDown && Time.time >= nextMelee) Melee();
        }

        void Select(int index)
        {
            if (S == null || index >= S.army.Count || S.army[index].unit == null) return;
            Selected = index;
            var d = S.army[index].unit;
            Radio.Say($"{d.displayName}: {DefenseMode.Instance.CountAllies(d, true)} with you.");
        }

        void Throw()
        {
            nextThrow = Time.time + S.throwCooldown;
            var r = SelectedRecruit;
            if (r == null || r.unit == null) return;
            var mode = DefenseMode.Instance;
            var cell = mode.ClosestFollowing(r.unit, transform.position);
            if (cell == null)
            {
                nextThrow = Time.time + 0.4f;
                if (Time.time >= nextEmptyRadio)
                {
                    nextEmptyRadio = Time.time + 2f;
                    Radio.Say($"No {r.unit.displayName.ToLower()}s with you. R calls them back; Tab buys more.");
                }
                return;
            }
            var ray = commander.Eye.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            var aim = Physics.Raycast(ray, out var hit, 40f, ~0, QueryTriggerInteraction.Ignore) ? hit.point : ray.origin + ray.direction * 40f;
            if (Army.ResolveLanding(transform.position, aim, out var landing)) aim = landing;
            cell.Launch(aim, S.throwArcHeight);
            CommanderLauncher.Kick();
            CameraShake.Recoil(0.6f);
            Sfx.Play(SfxId.Lobber, 0.6f, 1.15f, 0.05f);
        }

        void Melee()
        {
            var s = commander.Settings;
            nextMelee = Time.time + s.meleeCooldown;
            CommanderLauncher.Swing();
            float cos = Mathf.Cos(s.meleeHalfAngle * Mathf.Deg2Rad);
            var origin = transform.position;
            var fwd = commander.FlatForward;
            int hits = 0;
            foreach (var u in Unit.Red.ToArray())
            {
                var to = (u.transform.position - origin).WithY(0f);
                float d = to.magnitude;
                if (d > s.meleeRange + u.Definition.size * 0.5f) continue;
                if (d > 0.01f && Vector3.Dot(to / d, fwd) < cos) continue;
                Damage.Deal(u, new DamageInfo(DamageType.Physical, s.meleeDamage, commander));
                Effects.Hit(!u.IsAlive);
                hits++;
            }
            if (hits > 0) CameraShake.Add(0.15f);
        }
    }
}
