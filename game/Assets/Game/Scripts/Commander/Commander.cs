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

        public static Commander Create(CommanderSettings settings, Vector3 position, Quaternion rotation)
        {
            var go = new GameObject("Commander");
            go.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, rotation.eulerAngles.y, 0f));
            var cc = go.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.4f;
            cc.center = new Vector3(0f, 0.9f, 0f);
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
            var input = GameInput.Move();
            float speed = GameInput.Sprint ? Settings.sprintSpeed : Settings.walkSpeed;
            var move = (transform.right * input.x + transform.forward * input.y) * speed;

            if (body.isGrounded)
            {
                verticalVelocity = -2f;
                if (GameInput.JumpDown) verticalVelocity = Mathf.Sqrt(2f * Settings.gravity * Settings.jumpHeight);
            }
            verticalVelocity -= Settings.gravity * Time.deltaTime;
            move.y = verticalVelocity;

            // Mucus floor: the cilia sweep you back (section 9.1).
            if (body.isGrounded) move += MucusZone.PushAt(transform.position);

            body.Move(move * Time.deltaTime);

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
        }
    }
}
