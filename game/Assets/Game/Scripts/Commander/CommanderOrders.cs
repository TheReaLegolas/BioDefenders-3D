using UnityEngine;

namespace PathogenCommander
{
    /// <summary>
    /// The commander's actions (design doc sections 5, 8.1 and 8.6, changed in playtest 6):
    /// 1-4 choose a gun, F switches the virus strain, left click fires, right click is the gun's special
    /// (CommanderWeapons), E calls everyone back, G hold/follow, Q knife.
    /// "Your army is your ammo": every shot is a virus of the chosen strain that is with you.
    /// </summary>
    [RequireComponent(typeof(Commander))]
    public class CommanderOrders : MonoBehaviour
    {
        public static CommanderOrders Instance { get; private set; }

        /// <summary>The strain (player form) you fire: flu, mutant, drifted. F cycles it.</summary>
        public int SelectedFormIndex { get; private set; }
        /// <summary>The gun in your hand (0-3, keys 1-4).</summary>
        public int SelectedGunIndex { get; private set; }
        public float LastMeleeTime { get; private set; } = -999f;
        /// <summary>1-3: where you are in the knife combo (the 3rd hit is the heavy one).</summary>
        public int ComboStep { get; private set; }

        Commander commander;
        float nextFire, nextMelee, nextEmptyRadio;

        void Awake()
        {
            commander = GetComponent<Commander>();
            Instance = this;
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        void OnEnable() => EventBus.Subscribe<MutationBought>(OnMutationBought);
        void OnDisable() => EventBus.Unsubscribe<MutationBought>(OnMutationBought);

        void Start() => CommanderLauncher.SetGunColor(CurrentGun != null ? CurrentGun.color : Color.white);

        // A newly unlocked strain is selected at once, so your next shots use it.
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

        public GunSettings CurrentGun
        {
            get
            {
                var s = GameSession.Instance;
                if (s == null) return null;
                var guns = s.Weapons.guns;
                return SelectedGunIndex < guns.Length ? guns[SelectedGunIndex] : null;
            }
        }

        /// <summary>0 = ready to fire, 1 = just fired (for the HUD).</summary>
        public float FireCooldown01
        {
            get
            {
                var g = CurrentGun;
                float left = nextFire - Time.time;
                var specials = CommanderWeapons.Instance;
                float rate = specials != null && specials.BuddingActive ? Mathf.Max(1f, GameSession.Instance.Weapons.buddingFireRate) : 1f;
                return g == null || left <= 0f ? 0f : Mathf.Clamp01(left / Mathf.Max(0.01f, g.cooldown / rate));
            }
        }

        void Update()
        {
            var session = GameSession.Instance;
            if (session == null || session.Phase == MatchPhase.NotStarted || session.Phase == MatchPhase.Ended) return;
            if (!commander.IsAlive || session.IsDefense) return;   // defense: DefenseOrders

            int key = GameInput.GunKeyDown();
            if (key >= 0) SelectGun(key);
            if (GameInput.StrainCycleDown) CycleStrain();

            if (Cursor.lockState != CursorLockMode.Locked) return;

            if (GameInput.FireHeld && Time.time >= nextFire) Fire();
            if (GameInput.RecallDown) RecallAll();
            if (GameInput.HoldToggleDown) ToggleHold();
            if (GameInput.MeleeDown && Time.time >= nextMelee) Melee();
        }

        void SelectGun(int index)
        {
            var session = GameSession.Instance;
            var guns = session.Weapons.guns;
            if (index >= guns.Length) return;
            if (!session.IsGunUnlocked(index))
            {
                Radio.Say($"{guns[index].displayName} is locked. {session.GunUnlockHint(index)}");
                return;
            }
            if (index == SelectedGunIndex) return;
            SelectedGunIndex = index;
            var g = guns[index];
            CommanderLauncher.SetGunColor(g.color);
            Radio.Say($"{g.displayName} ({g.shortText}). Right click: {WeaponSettings.Name(g.special)}.");
        }

        void CycleStrain()
        {
            var session = GameSession.Instance;
            var forms = session.Config.playerForms;
            for (int step = 1; step <= forms.Count; step++)
            {
                int i = (SelectedFormIndex + step) % forms.Count;
                if (forms[i] == null || !session.IsFormUnlocked(forms[i])) continue;
                if (i == SelectedFormIndex) break;
                SelectedFormIndex = i;
                Radio.Say($"Strain: {forms[i].displayName} ({Army.Count(forms[i], true)} with you).");
                return;
            }
            Radio.Say("No other strain yet. Unlock one with mutations (Tab).");
        }

        Vector3 Muzzle => commander.Eye.transform.TransformPoint(new Vector3(0.32f, -0.28f, 0.9f));

        /// <summary>A virus of the chosen strain that is with you; if there is none, any strain that is.</summary>
        PathogenUnit TakeAmmo(UnitDefinition def, ref bool switched)
        {
            var unit = def != null ? Army.ClosestWithCommander(def, transform.position) : null;
            if (unit != null) return unit;
            foreach (var f in GameSession.Instance.Config.playerForms)
            {
                if (f == null || f == def) continue;
                unit = Army.ClosestWithCommander(f, transform.position);
                if (unit != null) { switched = true; return unit; }
            }
            return null;
        }

        void Fire()
        {
            var g = CurrentGun;
            if (g == null) return;
            var def = SelectedForm;
            var ray = commander.Eye.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            var aim = Physics.Raycast(ray, out var hit, g.range, ~0, QueryTriggerInteraction.Ignore)
                ? hit.point : ray.origin + ray.direction * g.range;

            int fired = 0;
            bool switched = false;
            UnitDefinition firedDef = null;
            for (int i = 0; i < Mathf.Max(1, g.pellets); i++)
            {
                var unit = TakeAmmo(def, ref switched);
                if (unit == null) break;
                firedDef = unit.Definition;
                if (g.lobbed)
                {
                    var point = aim;
                    if (Physics.Raycast(ray, out var h2, g.range, ~0, QueryTriggerInteraction.Ignore) && h2.normal.y < 0.5f)
                        point = h2.point + h2.normal * 0.8f;   // aimed at a wall: land in front of it
                    if (Army.ResolveLanding(transform.position, point, out var landing)) point = landing;
                    if (g.decoy) unit.LaunchDecoy(point, commander.Settings.arcHeight);
                    else unit.Launch(point, commander.Settings.arcHeight);
                }
                else
                {
                    var from = Muzzle;
                    var dir = (aim - from).normalized;
                    if (g.spread > 0f)
                        dir = Quaternion.AngleAxis(Random.Range(-g.spread, g.spread), commander.Eye.transform.up)
                            * Quaternion.AngleAxis(Random.Range(-g.spread, g.spread) * 0.6f, commander.Eye.transform.right) * dir;
                    unit.Shoot(from, dir, g);
                }
                GameSession.Instance.RecordFired(unit.Definition);
                EventBus.Publish(new UnitFired { definition = unit.Definition });
                fired++;
            }

            if (fired > 0) EventBus.Publish(new GunFired { gun = SelectedGunIndex, viruses = fired });
            if (fired == 0)
            {
                nextFire = Time.time + 0.4f;
                if (Time.time >= nextEmptyRadio)
                {
                    nextEmptyRadio = Time.time + 2f;
                    Radio.Say(Army.Total == 0 ? "We have no army left!" : "No viruses with me. Press R to call them back.");
                }
                return;
            }
            if (switched && Time.time >= nextEmptyRadio && def != null)
            {
                nextEmptyRadio = Time.time + 3f;
                Radio.Say($"No {def.displayName.ToLower()} with me: firing {firedDef.displayName.ToLower()} instead.");
            }
            // Budding burst (gun 1's special) makes the gun fire much faster for a moment.
            var specials = CommanderWeapons.Instance;
            float rate = specials != null && specials.BuddingActive ? Mathf.Max(1f, GameSession.Instance.Weapons.buddingFireRate) : 1f;
            nextFire = Time.time + g.cooldown / rate;
            Effects.Pop(Muzzle + commander.Eye.transform.forward * 0.4f, g.color, g.pellets > 1 ? 0.3f : 0.2f);   // muzzle flash
            CommanderLauncher.Kick();
            CameraShake.Recoil(CameraShake.RecoilFor(g));
            if (g.pellets > 1) CameraShake.Add(0.12f);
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
                // The cell holding you is always in reach, wherever you look.
                bool grabber = u == commander.GrabbedBy;
                if (!grabber && d > s.meleeRange + u.Definition.size * 0.5f) continue;
                if (!grabber && d > 0.01f && Vector3.Dot(to / d, fwd) < cos) continue;
                Damage.Deal(u, new DamageInfo(DamageType.Physical, s.meleeDamage * (heavy ? s.comboDamageMultiplier : 1f), commander));
                Effects.Hit(!u.IsAlive);
                Effects.Sparks(u.transform.position + Vector3.up * u.Definition.size * 0.5f, new Color(1f, 0.85f, 0.95f), heavy ? 8 : 4, heavy ? 8f : 5f, 0.12f);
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
