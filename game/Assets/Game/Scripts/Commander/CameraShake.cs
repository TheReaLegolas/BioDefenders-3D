using UnityEngine;

namespace PathogenCommander
{
    /// <summary>
    /// Everything that moves the first-person camera on top of mouse look (game feel, design 3.4 and step 5):
    /// shake (trauma), gun recoil, head bob, the landing dip and field-of-view changes (sprint, hook, punches).
    /// The commander builds its eye pose from this once a frame (<see cref="Apply"/>), so nothing overwrites
    /// anything else. "Screen shake" in the settings scales all of it, for players who get motion sick.
    /// </summary>
    public static class CameraShake
    {
        public const float BaseFov = 75f;

        static float trauma, recoil, fovPunch, fov = BaseFov, bobPhase, bobAmount, down;
        static float strength = -1f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { trauma = recoil = fovPunch = bobPhase = bobAmount = down = 0f; fov = BaseFov; strength = -1f; }

        /// <summary>0-1, saved on this computer (settings slider). 0 = a still camera.</summary>
        public static float Strength
        {
            get { if (strength < 0f) strength = PlayerPrefs.GetFloat("shake", 1f); return strength; }
            set { strength = Mathf.Clamp01(value); PlayerPrefs.SetFloat("shake", strength); }
        }

        /// <summary>Shake: hits, coughs, slams. Adds up to 1.</summary>
        public static void Add(float amount) => trauma = Mathf.Min(1f, trauma + amount);

        /// <summary>Gun kick: the view jumps up a few degrees and settles back.</summary>
        public static void Recoil(float degrees) => recoil = Mathf.Min(7f, recoil + degrees);

        /// <summary>A quick widening of the view (a slam, being thrown back).</summary>
        public static void FovPunch(float degrees) => fovPunch = Mathf.Max(fovPunch, degrees);

        /// <summary>Recoil per gun from its numbers: slow, heavy guns kick harder than the rifle.</summary>
        public static float RecoilFor(GunSettings g)
        {
            if (g == null) return 0f;
            return Mathf.Clamp(g.cooldown * 2.2f + (Mathf.Max(1, g.pellets) - 1) * 0.3f, 0.4f, 3f);
        }

        /// <summary>Called by the commander at the end of its Update: sets the eye's position, rotation and FOV.</summary>
        public static void Apply(Commander c, float pitch, float landDip)
        {
            var eye = c.Eye;
            if (eye == null) return;
            float dt = Time.deltaTime, k = Strength;
            trauma = Mathf.MoveTowards(trauma, 0f, dt * 1.5f);
            recoil = Mathf.MoveTowards(recoil, 0f, dt * (6f + recoil * 6f));
            fovPunch = Mathf.MoveTowards(fovPunch, 0f, dt * 30f);

            // Shake: smooth noise, stronger the more trauma (squared, so small hits stay small).
            float t = Time.time * 25f, s = trauma * trauma * k;
            float nx = Mathf.PerlinNoise(t, 0f) - 0.5f, ny = Mathf.PerlinNoise(0f, t) - 0.5f, nz = Mathf.PerlinNoise(t, t) - 0.5f;

            // Head bob while walking on the ground.
            var vel = c.Velocity.WithY(0f);
            float speed = vel.magnitude;
            float walking = c.IsAlive && c.IsGrounded && !c.IsPulling ? Mathf.Clamp01(speed / Mathf.Max(1f, c.Settings.walkSpeed)) : 0f;
            bobAmount = Mathf.MoveTowards(bobAmount, walking, dt * 4f);
            bobPhase += dt * (4f + speed * 0.9f);
            float bobY = Mathf.Sin(bobPhase * 2f) * 0.035f * bobAmount * k;
            float bobX = Mathf.Sin(bobPhase) * 0.02f * bobAmount * k;

            // Knocked out: the view sinks to the floor and tips over, then gets back up at the respawn point.
            down = Mathf.MoveTowards(down, c.IsAlive ? 0f : 1f, dt * (c.IsAlive ? 2.5f : 1.8f));
            float d = Mathf.SmoothStep(0f, 1f, down);

            eye.transform.localPosition = new Vector3(nx * s * 0.25f + bobX, c.Settings.eyeHeight * (1f - 0.75f * d) - landDip + ny * s * 0.25f + bobY, 0f);
            eye.transform.localRotation = Quaternion.Euler(Mathf.Lerp(pitch, 20f, d) - recoil * k + ny * s * 2f, nx * s * 2f, nz * s * 3f + bobX * 20f + 35f * d);

            // Field of view: wider when sprinting fast and while the hook pulls you.
            float target = BaseFov;
            if (c.IsAlive)
            {
                float sprint = Mathf.InverseLerp(c.Settings.walkSpeed, c.Settings.sprintSpeed, speed);
                target += 6f * sprint * k + (c.IsPulling ? 10f * k : 0f);
            }
            fov = Mathf.Lerp(fov, target, 1f - Mathf.Exp(-dt * 8f));
            eye.fieldOfView = fov + fovPunch * k;
        }
    }
}
