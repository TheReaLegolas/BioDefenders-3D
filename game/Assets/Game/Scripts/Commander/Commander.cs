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
            c.Eye.fieldOfView = 75f;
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
                return;
            }

            Look();
            Move();
            Regenerate();
        }

        void Look()
        {
            if (Cursor.lockState != CursorLockMode.Locked) return;
            var d = GameInput.LookDelta() * (Settings.lookSensitivity * GameInput.SensitivityMultiplier);
            transform.Rotate(0f, d.x, 0f);
            pitch = Mathf.Clamp(pitch - d.y, -85f, 85f);
            Eye.transform.localEulerAngles = new Vector3(pitch, 0f, 0f);
        }

        void Move()
        {
            var s = Settings;
            float dt = Time.deltaTime;
            var input = GameInput.Move();
            float speed = GameInput.Sprint ? s.sprintSpeed : s.walkSpeed;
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
            verticalVelocity -= s.gravity * dt;
            var move = planarVelocity;
            move.y = verticalVelocity;

            // Mucus floor: the cilia sweep you back (section 9.1).
            if (grounded) move += MucusZone.PushAt(transform.position);

            var flags = body.Move(move * dt);
            if ((flags & CollisionFlags.Above) != 0 && verticalVelocity > 0f) verticalVelocity = 0f;   // bumped your head
            if ((flags & CollisionFlags.Sides) != 0) planarVelocity = Vector3.Lerp(planarVelocity, body.velocity.WithY(0f), 0.5f);

            // A small camera dip when you land, harder after a long fall.
            bool nowGrounded = body.isGrounded;
            if (nowGrounded && !wasGrounded && verticalVelocity < -4f) landDip = Mathf.Clamp(-verticalVelocity * 0.012f, 0.03f, 0.25f);
            wasGrounded = nowGrounded;
            landDip = Mathf.MoveTowards(landDip, 0f, dt * 0.8f);
            Eye.transform.localPosition = new Vector3(0f, s.eyeHeight - landDip, 0f);

            // Fell out of the level: back to the front.
            if (transform.position.y < -50f) TeleportTo(GameSession.Instance.RespawnPoint);
        }

        void Regenerate()
        {
            if (Time.time - LastHurtTime > 4f && Health < Settings.maxHealth)
                Health = Mathf.Min(Settings.maxHealth, Health + Settings.regenPerSecond * Time.deltaTime);
        }

        public float ResistanceMultiplier(in DamageInfo hit) => 1f;

        public bool TakeDamage(float amount, in DamageInfo hit)
        {
            if (!IsAlive) return false;
            Health -= amount;
            LastHurtTime = Time.time;
            if (Health > 0f) return false;

            IsAlive = false;
            RespawnAt = Time.time + Settings.respawnDelay;
            EventBus.Publish(new CommanderDied { position = transform.position });
            return true;
        }

        void Respawn()
        {
            Health = Settings.maxHealth;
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
        }
    }

    static class VectorExtensions
    {
        public static Vector3 WithY(this Vector3 v, float y) { v.y = y; return v; }
    }
}
