using UnityEngine;

namespace PathogenCommander.EngineTest
{
    /// <summary>
    /// The player: first-person movement, mouse look, firing units (left click),
    /// recalling them (hold right click) and the hold/follow order (G).
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class FirstPersonCommander : MonoBehaviour
    {
        public static FirstPersonCommander Instance { get; private set; }

        public Transform cameraPivot;
        public float walkSpeed = 6f;
        public float sprintSpeed = 10f;
        public float jumpSpeed = 6.5f;
        public float gravity = 20f;
        public float lookSensitivity = 2f;
        public float fireRange = 80f;
        public float recallRange = 22f;
        public float recallHalfAngle = 30f;

        public bool IsRecalling { get; private set; }
        public string RadioLine => Time.time < radioUntil ? radioLine : null;

        CharacterController controller;
        float pitch;
        float verticalSpeed;
        float nextRecallTick;
        bool wasInMucus;
        string radioLine;
        float radioUntil;

        void Awake()
        {
            Instance = this;
            controller = GetComponent<CharacterController>();
        }

        void Start() => Say("Click to take control. Left click fires a virus at a cell.", 6f);

        void Update()
        {
            bool clickUsedToLock = HandleCursor();
            bool locked = Cursor.lockState == CursorLockMode.Locked;

            if (locked) Look();
            Move();

            if (!locked) { IsRecalling = false; return; }
            if (InputShim.FireDown && !clickUsedToLock) Fire();
            Recall();
            if (InputShim.HoldToggleDown) ToggleHold();
        }

        public void Say(string line, float seconds = 3f)
        {
            radioLine = line;
            radioUntil = Time.time + seconds;
        }

        bool HandleCursor()
        {
            if (InputShim.EscapeDown)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
            if (Cursor.lockState != CursorLockMode.Locked && InputShim.FireDown)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
                return true;
            }
            return false;
        }

        void Look()
        {
            Vector2 d = InputShim.LookDelta() * lookSensitivity;
            transform.Rotate(0f, d.x, 0f);
            pitch = Mathf.Clamp(pitch - d.y, -85f, 85f);
            cameraPivot.localEulerAngles = new Vector3(pitch, 0f, 0f);
        }

        void Move()
        {
            Vector2 m = InputShim.Move();
            float speed = InputShim.Sprint ? sprintSpeed : walkSpeed;
            Vector3 horizontal = (transform.right * m.x + transform.forward * m.y) * speed;

            if (controller.isGrounded)
            {
                verticalSpeed = -2f;
                if (InputShim.JumpDown) verticalSpeed = jumpSpeed;
            }
            else
            {
                verticalSpeed -= gravity * Time.deltaTime;
            }

            Vector3 push = EngineTestBootstrap.Instance.MucusPushAt(transform.position);
            bool inMucus = push != Vector3.zero;
            if (inMucus && !wasInMucus) Say("Mucus! The cilia are sweeping us back out.");
            wasInMucus = inMucus;

            controller.Move((horizontal + push + Vector3.up * verticalSpeed) * Time.deltaTime);
        }

        void Fire()
        {
            Unit unit = Unit.ClosestFollowing(transform.position);
            if (unit == null)
            {
                Say("No viruses with you! Hold right click to call them back.");
                return;
            }

            Transform eye = cameraPivot;
            var ray = new Ray(eye.position, eye.forward);
            Vector3 target = Physics.Raycast(ray, out var hit, fireRange, ~0, QueryTriggerInteraction.Ignore)
                ? hit.point
                : ray.GetPoint(40f);
            Vector3 start = eye.position + eye.forward * 0.8f - eye.up * 0.3f;
            unit.Launch(start, target);
        }

        void Recall()
        {
            IsRecalling = InputShim.RecallHeld;
            if (!IsRecalling || Time.time < nextRecallTick) return;
            nextRecallTick = Time.time + 0.1f;

            Vector3 eye = cameraPivot.position;
            Vector3 forward = cameraPivot.forward;
            foreach (var u in Unit.All)
            {
                if (!u.CanBeRecalled || u.Current == Unit.State.Following) continue;
                Vector3 to = u.transform.position - eye;
                float dist = to.magnitude;
                if (dist < 3f || (dist < recallRange && Vector3.Angle(forward, to) < recallHalfAngle))
                    u.Follow();
            }
        }

        void ToggleHold()
        {
            if (Unit.Count(Unit.State.Following) > 0)
            {
                foreach (var u in Unit.All)
                    if (u.Current == Unit.State.Following) u.Hold();
                Say("Army: hold this spot.");
            }
            else
            {
                int n = 0;
                foreach (var u in Unit.All)
                {
                    if (u.Current != Unit.State.Idle) continue;
                    if ((u.transform.position - transform.position).sqrMagnitude > 25f * 25f) continue;
                    u.Follow();
                    n++;
                }
                Say(n > 0 ? "Army: follow me." : "No resting units nearby.");
            }
        }
    }
}
