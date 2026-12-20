using UnityEngine;

namespace PathogenCommander
{
    /// <summary>
    /// The player: first-person movement, mouse look, health, death and respawn (design doc sections 5 and 8.5).
    /// Orders and firing are in <see cref="CommanderOrders"/>.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class Commander : MonoBehaviour, IDamageable
    {
        public static Commander Instance { get; private set; }

        public CommanderSettings Settings { get; private set; }
        public Camera Eye { get; private set; }
        public float Health { get; private set; }
        public bool IsAlive { get; private set; } = true;
        public float RespawnAt { get; private set; }
        public float LastHurtTime { get; private set; } = -999f;

        public Team Team => Team.Red;
        public Vector3 Position => transform.position;
        public Vector3 FlatForward
        {
            get
            {
                var f = transform.forward; f.y = 0f;
                return f.sqrMagnitude > 0.0001f ? f.normalized : Vector3.forward;
            }
        }

        CharacterController body;
        float pitch, verticalVelocity;
        Vector3 planarVelocity;

        // ---------- Moves driven by weapons (section 8.6) ----------

        bool pulling, slamming, leapThenSlam;
        float pendingSlamSpeed;
        Vector3 pullTarget;
        float pullSpeed, pullUntil;

        public bool IsGrounded => body != null && body.isGrounded;
        /// <summary>How fast the commander is moving (for the head bob and the sprint view).</summary>
        public Vector3 Velocity => body != null ? body.velocity : Vector3.zero;
        public bool IsPulling => pulling;
        public Vector3 PullTarget => pullTarget;
        /// <summary>Called when a slam hits the ground.</summary>
        public System.Action SlamLanded;

        /// <summary>HA hook: fly toward a point, ignoring gravity, until you arrive or bump into something.</summary>
        public void StartPull(Vector3 target, float speed, float maxTime)
        {
            grabbedBy = null;   // the hook yanks you out of a macrophage's grab
            pulling = true;
            slamming = false;
            pullTarget = target;
            pullSpeed = speed;
            pullUntil = Time.time + maxTime;
            verticalVelocity = 0f;
        }

        /// <summary>PB1-F2 slam: drive straight down; SlamLanded is called on impact.</summary>
        public void StartSlam(float fallSpeed)
        {
            pulling = false;
            slamming = true;
            verticalVelocity = -fallSpeed;
            planarVelocity *= 0.3f;
        }

        // ---------- What immune cells do to you (playtest 6) ----------

        float slowFactor = 1f, slowUntil;
        Unit grabbedBy;
        float grabUntil;

        /// <summary>Max health with armour (M1 matrix).</summary>
        public float MaxHealth => Settings.maxHealth + (GameSession.Instance != null ? Mathf.Max(0f, GameSession.Instance.Mods.commanderHealthBonus) : 0f);
        public bool IsGrabbed => grabbedBy != null;
        public Unit GrabbedBy => grabbedBy;
        public void Heal(float amount) { if (IsAlive) Health = Mathf.Min(MaxHealth, Health + amount); }
        /// <summary>1 = normal speed. Lower while a NET or mucus strand holds you.</summary>
        public float SpeedFactor => Time.time < slowUntil ? slowFactor : 1f;

        /// <summary>Histamine blast and other hits that throw you.</summary>
        public void Knockback(Vector3 push)
        {
            if (!IsAlive || pulling) return;
            planarVelocity += push.WithY(0f);
            verticalVelocity = Mathf.Max(verticalVelocity, push.y);
            if (push.sqrMagnitude > 16f) CameraShake.FovPunch(Mathf.Min(8f, push.magnitude * 0.4f));
        }

        /// <summary>Slow down for a while (the strongest slow wins).</summary>
        public void Slow(float factor, float seconds)
        {
            if (Time.time >= slowUntil || factor < slowFactor) slowFactor = factor;
            slowUntil = Mathf.Max(slowUntil, Time.time + seconds);
        }

        /// <summary>A macrophage holds you in place until the time is up, it dies, or you hit it.</summary>
        public void Grab(Unit by, float seconds)
        {
            if (!IsAlive) return;
            grabbedBy = by;
            grabUntil = Time.time + seconds;
            pulling = slamming = leapThenSlam = false;
            planarVelocity = Vector3.zero;
        }

        public void Release(Unit by = null)
        {
            if (by == null || by == grabbedBy) grabbedBy = null;
        }

        /// <summary>While grabbed you are dragged to the cell's side; returns true (normal movement skipped).</summary>
        bool UpdateGrab(float dt)
        {
            if (grabbedBy == null) return false;
            if (!grabbedBy.IsAlive || Time.time >= grabUntil) { grabbedBy = null; return false; }
            var hold = grabbedBy.transform.position + (transform.position - grabbedBy.transform.position).WithY(0f).normalized
                * (grabbedBy.Definition.size * 0.5f + 0.5f);
            var to = (hold - transform.position).WithY(0f);
            verticalVelocity -= Settings.gravity * dt;
            if (body.isGrounded && verticalVelocity < 0f) verticalVelocity = -2f;
            body.Move(Vector3.ClampMagnitude(to, 8f * dt) + Vector3.up * verticalVelocity * dt);
            return true;
        }

        /// <summary>PB1-F2 slam from the ground: leap up first, then slam down from the top of the leap.</summary>
        public void StartLeapSlam(float height, float fallSpeed)
        {
            pulling = false;
            verticalVelocity = Mathf.Sqrt(2f * Settings.gravity * Mathf.Max(0.5f, height));
            leapThenSlam = true;
            pendingSlamSpeed = fallSpeed;
        }

        /// <summary>Returns true while the hook is moving the commander (normal movement is skipped).</summary>
        bool UpdatePull(float dt)
        {
            if (!pulling) return false;
            var from = transform.position + Vector3.up * 1f;
            var to = pullTarget - from;
            float dist = to.magnitude;
            bool jumpOff = GameInput.JumpDown;
            if (dist < 1.2f || Time.time >= pullUntil || jumpOff)
            {
                // Let go with the speed you had: you fly on a little (and jump if you pressed Space).
                var dir = dist > 0.01f ? to / dist : transform.forward;
                planarVelocity = new Vector3(dir.x, 0f, dir.z) * pullSpeed * 0.55f;
                verticalVelocity = Mathf.Max(dir.y * pullSpeed * 0.5f, jumpOff ? Mathf.Sqrt(2f * Settings.gravity * Settings.jumpHeight) : 3f);
                pulling = false;
                return false;
            }
            var step = to / dist * Mathf.Min(pullSpeed * dt, dist);
            var before = transform.position;
            body.Move(step);
            // Stuck against something: let go.
            if ((transform.position - before).sqrMagnitude < step.sqrMagnitude * 0.1f) { pulling = false; verticalVelocity = 0f; }
            return true;
        }
        float lastGroundedTime = -999f, jumpPressedTime = -999f, landDip;
        bool wasGrounded = true;

        public static Commander Create(CommanderSettings settings, Vector3 position, Quaternion rotation)
        {
            var go = new GameObject("Commander");
            go.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, rotation.eulerAngles.y, 0f));
            var cc = go.AddComponent<CharacterController>();
            cc.height = Mathf.Max(1.8f, settings.eyeHeight + 0.15f);
            cc.radius = 0.4f;
            cc.center = new Vector3(0f, cc.height / 2f, 0f);
            cc.stepOffset = 0.5f;
            cc.slopeLimit = 50f;

            var c = go.AddComponent<Commander>();
            c.Settings = settings;
            c.Health = settings.maxHealth;
            c.body = cc;

            // Camera at eye height, with a head lamp (the body is dark inside).
            var eyeGo = new GameObject("Eye");
            eyeGo.transform.SetParent(go.transform, false);
            eyeGo.transform.localPosition = new Vector3(0f, settings.eyeHeight, 0f);
            c.Eye = eyeGo.AddComponent<Camera>();
            c.Eye.nearClipPlane = 0.05f;
            c.Eye.fieldOfView = CameraShake.BaseFov;
            eyeGo.tag = "MainCamera";
            eyeGo.AddComponent<AudioListener>();

            var lamp = new GameObject("Head lamp").AddComponent<Light>();
            lamp.transform.SetParent(eyeGo.transform, false);
            lamp.type = LightType.Spot;
            lamp.range = 35f;
            lamp.spotAngle = 75f;
            lamp.intensity = 6f;
            lamp.shadows = LightShadows.None;

            CommanderLauncher.Build(eyeGo.transform);
            go.AddComponent<CommanderOrders>();
            go.AddComponent<CommanderWeapons>();
            Instance = c;
            return c;
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        void Update()
        {
            // Unity recompiled the scripts during Play mode: everything set up at the start is gone.
            if (Settings == null || GameSession.Instance == null)
            {
                Debug.LogWarning("Scripts were recompiled while playing. Press Stop and Play again. " +
                                 "(Unity > Settings > General > Script Changes While Playing > Recompile After Finished Playing stops this.)");
                enabled = false;
                return;
            }
            if (!IsAlive)
            {
                if (Time.time >= RespawnAt) Respawn();
            }
            else
            {
                Look();
                Move();
                Regenerate();
            }
            // The eye: mouse look plus shake, recoil, head bob, landing dip and field of view.
            landDip = Mathf.MoveTowards(landDip, 0f, Time.deltaTime * 0.8f);
            CameraShake.Apply(this, pitch, landDip);
        }

        void Look()
        {
            if (Cursor.lockState != CursorLockMode.Locked) return;
            var d = GameInput.LookDelta() * (Settings.lookSensitivity * GameInput.SensitivityMultiplier);
            transform.Rotate(0f, d.x, 0f);
            pitch = Mathf.Clamp(pitch - d.y, -85f, 85f);
        }

        void Move()
        {
            var s = Settings;
            float dt = Time.deltaTime;
            if (UpdatePull(dt)) return;
            if (UpdateGrab(dt)) return;
            var input = GameInput.Move();
            float speed = (GameInput.Sprint ? s.sprintSpeed : s.walkSpeed) * SpeedFactor;
            var wish = Vector3.ClampMagnitude(transform.right * input.x + transform.forward * input.y, 1f) * speed;
            bool grounded = body.isGrounded;
            if (grounded) lastGroundedTime = Time.time;
            if (GameInput.JumpDown) jumpPressedTime = Time.time;

            // Momentum: speed up and slow down over a moment instead of instantly.
            // In the air you keep your speed if you let go, and can only steer a little.
            if (grounded)
            {
                float rate = wish.sqrMagnitude > 0.01f ? s.groundAcceleration : s.groundDeceleration;
                planarVelocity = Vector3.MoveTowards(planarVelocity, wish, rate * dt);
            }
            else if (wish.sqrMagnitude > 0.01f)
            {
                // Steering in the air never adds speed beyond what you jumped with (or your run speed).
                float cap = Mathf.Max(planarVelocity.magnitude, speed);
                planarVelocity = Vector3.ClampMagnitude(Vector3.MoveTowards(planarVelocity, wish, s.airAcceleration * dt), cap);
            }

            if (grounded && verticalVelocity < 0f) verticalVelocity = -2f;
            // Coyote time and jump buffering: the jump happens even if the timing was a little off.
            if (Time.time - jumpPressedTime <= s.jumpBuffer && Time.time - lastGroundedTime <= s.coyoteTime && verticalVelocity <= 0f)
            {
                verticalVelocity = Mathf.Sqrt(2f * s.gravity * s.jumpHeight);
                jumpPressedTime = lastGroundedTime = -999f;
            }
            if (!slamming) verticalVelocity -= s.gravity * dt;
            if (leapThenSlam && verticalVelocity <= 0f) { leapThenSlam = false; StartSlam(pendingSlamSpeed); }
            var move = planarVelocity;
            move.y = verticalVelocity;

            // Mucus floor: the cilia sweep you back (section 9.1).
            if (grounded) move += MucusZone.PushAt(transform.position);

            if (slamming) move = new Vector3(planarVelocity.x, verticalVelocity, planarVelocity.z);
            var flags = body.Move(move * dt);
            if (slamming && body.isGrounded)
            {
                slamming = false;
                SlamLanded?.Invoke();
            }
            if ((flags & CollisionFlags.Above) != 0 && verticalVelocity > 0f) verticalVelocity = 0f;   // bumped your head
            if ((flags & CollisionFlags.Sides) != 0) planarVelocity = Vector3.Lerp(planarVelocity, body.velocity.WithY(0f), 0.5f);

            // A small camera dip when you land, harder after a long fall.
            bool nowGrounded = body.isGrounded;
            if (nowGrounded && !wasGrounded && verticalVelocity < -4f) landDip = Mathf.Clamp(-verticalVelocity * 0.012f, 0.03f, 0.25f);
            wasGrounded = nowGrounded;

            // Fell out of the level: back to the front.
            if (transform.position.y < -50f) TeleportTo(GameSession.Instance.RespawnPoint);
        }

        void Regenerate()
        {
            if (Time.time - LastHurtTime > 4f && Health < MaxHealth)
                Health = Mathf.Min(MaxHealth, Health + Settings.regenPerSecond * Time.deltaTime);
        }

        public float ResistanceMultiplier(in DamageInfo hit) => 1f;

        public bool TakeDamage(float amount, in DamageInfo hit)
        {
            if (!IsAlive) return false;
            Health -= amount;
            LastHurtTime = Time.time;
            if (amount > 0.5f)
            {
                Sfx.Play(SfxId.Hurt, 0.7f, 1f, 0.25f);
                CameraShake.Add(Mathf.Clamp(amount / Mathf.Max(1f, MaxHealth) * 2f, 0.06f, 0.5f));
                // Where it came from, for the red marks at the edge of the screen (GameUI).
                if (hit.source is Component from && from != null) MarkHurt(from.transform.position);
            }
            if (Health > 0f) return false;
            CameraShake.Add(0.8f);

            IsAlive = false;
            grabbedBy = null;
            slowUntil = 0f;
            RespawnAt = Time.time + Settings.respawnDelay;
            EventBus.Publish(new CommanderDied { position = transform.position });
            return true;
        }

        /// <summary>The last few hits that came from somewhere (newest last), for the damage direction marks.</summary>
        public static readonly System.Collections.Generic.List<HurtMark> HurtMarks = new System.Collections.Generic.List<HurtMark>();
        public struct HurtMark { public Vector3 from; public float time; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { HurtMarks.Clear(); }

        void MarkHurt(Vector3 from)
        {
            // Hits from the same cell close together refresh one mark instead of stacking.
            for (int i = HurtMarks.Count - 1; i >= 0; i--)
                if ((HurtMarks[i].from - from).sqrMagnitude < 4f) { HurtMarks.RemoveAt(i); break; }
            HurtMarks.Add(new HurtMark { from = from, time = Time.time });
            if (HurtMarks.Count > 6) HurtMarks.RemoveAt(0);
        }

        void Respawn()
        {
            Health = MaxHealth;
            IsAlive = true;
            TeleportTo(GameSession.Instance.RespawnPoint);
            EventBus.Publish(new CommanderRespawned { position = transform.position });
        }

        public void TeleportTo(Vector3 p)
        {
            body.enabled = false;
            transform.position = p + Vector3.up * 0.1f;
            body.enabled = true;
            verticalVelocity = 0f;
            planarVelocity = Vector3.zero;
            pulling = slamming = leapThenSlam = false;
        }
    }

    static class VectorExtensions
    {
        public static Vector3 WithY(this Vector3 v, float y) { v.y = y; return v; }
    }
}
