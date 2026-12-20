using UnityEngine;

namespace PathogenCommander
{
    /// <summary>
    /// The HA hook (E, an item that works with every gun) and the guns' specials (design doc section 8.6),
    /// on right click with the gun that carries them. Each runs on its own cooldown and never uses up your army:
    /// - E      Hemagglutinin hook: HA grabs the cell's receptors, so you can grab any cell or airway wall and pull yourself to it.
    /// - Gun 1  Budding burst: an infected cell buds out new viruses one after another, so the rifle fires much faster for a moment.
    /// - Gun 2  PB1-F2 slam: leap and ground pound; every immune cell around you dies (bosses only get hurt).
    /// - Gun 3  NS1 silencer: NS1 blocks interferon, so warned (blue) cells near where it hits forget the alarm.
    /// - Gun 4  Neuraminidase spray: NA cuts through mucus (a spot stops pushing) and frees new viruses from infected cells.
    /// </summary>
    [RequireComponent(typeof(Commander))]
    public class CommanderWeapons : MonoBehaviour
    {
        public static CommanderWeapons Instance { get; private set; }

        public static readonly WeaponKind[] All = { WeaponKind.Hook, WeaponKind.Budding, WeaponKind.Spray, WeaponKind.Slam, WeaponKind.Silencer };

        Commander commander;
        readonly float[] readyAt = new float[6];
        float buddingUntil;

        /// <summary>True while the budding burst makes the current gun fire faster.</summary>
        public bool BuddingActive => Time.time < buddingUntil;
        LineRenderer rope;
        float beamUntil;
        Vector3 beamEnd;

        void Awake()
        {
            commander = GetComponent<Commander>();
            Instance = this;
            commander.SlamLanded += OnSlamLanded;

            rope = new GameObject("Hook rope").AddComponent<LineRenderer>();
            rope.transform.SetParent(transform, false);
            rope.positionCount = 2;
            rope.widthMultiplier = 0.06f;
            rope.sharedMaterial = UnitVisuals.MaterialFor(WeaponSettings.ColorOf(WeaponKind.Hook));
            rope.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            rope.enabled = false;
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        static GameSession Session => GameSession.Instance;
        WeaponSettings W => Session.Weapons;

        public bool IsUnlocked(WeaponKind k) => Session != null && Session.IsWeaponUnlocked(k);

        /// <summary>0 = ready, 1 = just used (for the HUD).</summary>
        public float Cooldown01(WeaponKind k)
        {
            if (Session == null) return 0f;
            float left = readyAt[(int)k] - Time.time;
            return left <= 0f ? 0f : Mathf.Clamp01(left / Mathf.Max(0.01f, W.Cooldown(k)));
        }

        bool Ready(WeaponKind k)
        {
            if (!IsUnlocked(k))
            {
                Radio.Say($"{WeaponSettings.Name(k)} is locked.");
                return false;
            }
            return Time.time >= readyAt[(int)k];
        }

        void Used(WeaponKind k)
        {
            readyAt[(int)k] = Time.time + W.Cooldown(k);
            EventBus.Publish(new SpecialUsed { kind = k });   // logged per match (which specials people use)
        }

        void Update()
        {
            DrawRope();
            var s = Session;
            if (s == null || s.Phase == MatchPhase.NotStarted || s.Phase == MatchPhase.Ended) return;
            if (!commander.IsAlive || Cursor.lockState != CursorLockMode.Locked) return;

            // The hook is an item: E, whatever gun you hold.
            if (GameInput.HookDown && Ready(WeaponKind.Hook)) Hook();
            if (s.IsDefense) return;   // the gun specials are flu proteins: attack mode only

            if (BuddingActive) BuddingLook();
            if (!GameInput.SpecialDown) return;
            var orders = CommanderOrders.Instance;
            var gun = orders != null ? orders.CurrentGun : null;
            if (gun == null) return;
            var k = gun.special;
            if (k == WeaponKind.None || !Ready(k)) return;
            switch (k)
            {
                case WeaponKind.Hook: Hook(); break;   // only if a team puts it back on a gun
                case WeaponKind.Budding: Budding(); break;
                case WeaponKind.Spray: Spray(); break;
                case WeaponKind.Slam: Slam(); break;
                case WeaponKind.Silencer: Silencer(); break;
            }
        }

        Ray AimRay() => commander.Eye.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));

        Vector3 ArmTip => commander.Eye.transform.TransformPoint(new Vector3(0.32f, -0.28f, 0.85f));

        // ---------- Gun 1: budding burst ----------

        bool toldBudding;

        void Budding()
        {
            buddingUntil = Time.time + W.buddingDuration;
            CameraShake.Add(0.1f);
            Effects.Pop(ArmTip, WeaponSettings.ColorOf(WeaponKind.Budding), 0.7f);
            if (!toldBudding)
            {
                toldBudding = true;
                Radio.Say("Budding burst! Infected cells push out new viruses one after another. Hold left click: every shot is still a virus.");
            }
            Used(WeaponKind.Budding);
        }

        float nextBudPop;

        /// <summary>Little buds popping off the gun while the burst lasts.</summary>
        void BuddingLook()
        {
            if (Time.time < nextBudPop || commander.Eye == null) return;
            nextBudPop = Time.time + 0.08f;
            Effects.Pop(ArmTip + Random.insideUnitSphere * 0.12f, WeaponSettings.ColorOf(WeaponKind.Budding), 0.18f);
        }

        // ---------- E: hemagglutinin hook (an item) ----------

        void Hook()
        {
            // Marked grapple points (new map) catch the hook when you aim close to them, from a bit further away.
            var aimRay = AimRay();
            if (GrapplePoint.Aim(aimRay, W.hookRange * 1.4f, 7f, out var marked))
            {
                commander.StartPull(marked - aimRay.direction * 0.9f, W.hookSpeed, W.hookMaxTime * 1.4f);
                Effects.Pop(marked, WeaponSettings.ColorOf(WeaponKind.Hook), 0.8f);
                CommanderLauncher.Kick();
                Used(WeaponKind.Hook);
                return;
            }
            if (!Physics.Raycast(aimRay, out var hit, W.hookRange, ~0, QueryTriggerInteraction.Ignore))
            {
                Radio.Say("Nothing to grab there. Aim at a cell or the airway wall.");
                readyAt[(int)WeaponKind.Hook] = Time.time + 0.3f;
                return;
            }
            // Stop a little before the surface; on a floor, aim a bit above it.
            var target = hit.point + hit.normal * 0.9f;
            if (hit.normal.y > 0.6f) target += Vector3.up * 0.8f;
            commander.StartPull(target, W.hookSpeed, W.hookMaxTime);
            Effects.Pop(hit.point, WeaponSettings.ColorOf(WeaponKind.Hook), 0.6f);
            CommanderLauncher.Kick();
            Used(WeaponKind.Hook);
        }

        void DrawRope()
        {
            bool pulling = commander != null && commander.IsPulling;
            bool beam = Time.time < beamUntil;
            rope.enabled = pulling || beam;
            if (!rope.enabled || commander.Eye == null) return;
            rope.SetPosition(0, ArmTip);
            rope.SetPosition(1, pulling ? commander.PullTarget : beamEnd);
        }

        // ---------- Gun 4: neuraminidase spray ----------

        void Spray()
        {
            var ray = AimRay();
            var end = Physics.Raycast(ray, out var hit, W.sprayRange, ~0, QueryTriggerInteraction.Ignore)
                ? hit.point : ray.origin + ray.direction * W.sprayRange;
            // Put the spot on the floor below where you aimed.
            if (Physics.Raycast(end + Vector3.up * 0.5f, Vector3.down, out var floor, 8f, ~0, QueryTriggerInteraction.Ignore))
                end = floor.point;

            MucusZone.Clear(end, W.sprayRadius, W.sprayDuration);
            // Neuraminidase also cuts hanging mucus strands, and tears neutrophil NETs.
            MucusStrand.DissolveNear(end, W.sprayRadius + 1f, W.sprayDuration);
            NetTrap.ClearNear(end, W.sprayRadius);
            SprayLook(end);

            // Neuraminidase also frees new viruses from the surface of infected cells.
            int freed = 0;
            float r2 = (W.sprayRadius + 1.5f) * (W.sprayRadius + 1.5f);
            foreach (var c in HostCell.All)
                if (c.IsInfected && (c.transform.position - end).sqrMagnitude <= r2) { c.ReleaseNow(); freed++; }
            if (freed > 0) Radio.Say(freed == 1 ? "Neuraminidase freed a new virus from the cell." : $"Neuraminidase freed new viruses from {freed} cells.");

            CommanderLauncher.Kick();
            Used(WeaponKind.Spray);
        }

        void SprayLook(Vector3 at)
        {
            var col = WeaponSettings.ColorOf(WeaponKind.Spray);
            // A puff along the way, and a floor-coloured disc where the mucus is gone.
            var from = ArmTip;
            for (int i = 1; i <= 4; i++) Effects.Pop(Vector3.Lerp(from, at, i / 4f), col, 0.4f + 0.25f * i);
            var disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            disc.name = "Mucus cleared (neuraminidase)";
            Destroy(disc.GetComponent<Collider>());
            disc.transform.position = at + Vector3.up * 0.06f;
            disc.transform.localScale = new Vector3(W.sprayRadius * 2f, 0.01f, W.sprayRadius * 2f);
            var cfg = Session.Config;
            disc.GetComponent<Renderer>().sharedMaterial = UnitVisuals.MaterialFor(new Color(0.85f, 0.45f, 0.5f));
            Destroy(disc, W.sprayDuration);
        }

        // ---------- Gun 2: PB1-F2 slam ----------

        /// <summary>In the air: slam straight down. On the ground: leap up first, then slam.</summary>
        void Slam()
        {
            if (commander.IsGrounded) commander.StartLeapSlam(W.slamLeapHeight, W.slamFallSpeed);
            else commander.StartSlam(W.slamFallSpeed);
            Used(WeaponKind.Slam);
        }

        void OnSlamLanded()
        {
            var center = transform.position;
            int kills = 0;
            float r = W.slamRadius;
            foreach (var u in Unit.Blue.ToArray())
            {
                var to = u.transform.position - center; to.y = 0f;
                float d = to.magnitude;
                if (d > r + u.Definition.size * 0.5f) continue;
                // Playtest 6: the slam kills every immune cell it reaches in one hit, except bosses.
                if (!u.Definition.isBoss) { u.Die(DamageType.Physical); kills++; continue; }
                Damage.Deal(u, new DamageInfo(DamageType.Physical, W.slamBossDamage, commander));
                if (u.IsAlive && u is ImmuneCell cell)
                    cell.Stagger(W.slamStun, (d > 0.01f ? to / d : Random.insideUnitSphere) * W.slamKnockback);
            }
            NetTrap.ClearNear(center, r);
            CameraShake.Add(0.6f);
            CameraShake.FovPunch(7f);
            Sfx.Play(SfxId.Slam, 1f);
            var col = WeaponSettings.ColorOf(WeaponKind.Slam);
            Effects.Sparks(center + Vector3.up * 0.3f, col, 24, 9f, 0.25f, true);
            for (int i = 0; i < 12; i++)
            {
                float a = i * Mathf.PI / 6f;
                Effects.Pop(center + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * r * 0.8f, col, 1.1f);
            }
            Effects.Pop(center, col, 2.5f);
            if (kills >= 3) Radio.Say($"PB1-F2 slam wiped out {kills} immune cells!");
        }

        // ---------- Gun 3: NS1 silencer ----------

        void Silencer()
        {
            var ray = AimRay();
            var end = Physics.Raycast(ray, out var hit, W.silencerRange, ~0, QueryTriggerInteraction.Ignore)
                ? hit.point : ray.origin + ray.direction * W.silencerRange;
            int quiet = 0;
            float r2 = W.silencerRadius * W.silencerRadius;
            foreach (var c in HostCell.All)
            {
                if ((c.transform.position - end).sqrMagnitude > r2) continue;
                if (c.IsWarned) quiet++;
                c.Silence(W.silencerImmunity);
            }
            beamEnd = end;
            beamUntil = Time.time + 0.15f;
            Effects.Pop(end, WeaponSettings.ColorOf(WeaponKind.Silencer), 1.4f);
            Radio.Say(quiet > 0 ? $"NS1: {quiet} warned cells forgot the alarm." : "NS1: no warned cells there. Aim near blue cells.");
            CommanderLauncher.Kick();
            Used(WeaponKind.Silencer);
        }
    }
}
