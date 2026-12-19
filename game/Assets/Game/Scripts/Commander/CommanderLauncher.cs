using UnityEngine;

namespace PathogenCommander
{
    /// <summary>
    /// The launcher arm you see in first person (placeholder shapes), with recoil when firing
    /// and a swing for melee. Game feel, design doc section 3.4.
    /// </summary>
    public class CommanderLauncher : MonoBehaviour
    {
        static CommanderLauncher instance;

        Vector3 restPos;
        Quaternion restRot;
        float kick, swing;

        public static void Build(Transform eye)
        {
            var root = new GameObject("Launcher");
            root.transform.SetParent(eye, false);
            root.transform.localPosition = new Vector3(0.32f, -0.28f, 0.55f);

            var tube = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(tube.GetComponent<Collider>());
            tube.transform.SetParent(root.transform, false);
            tube.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            tube.transform.localScale = new Vector3(0.12f, 0.3f, 0.12f);
            tube.GetComponent<Renderer>().sharedMaterial = UnitVisuals.MaterialFor(new Color(0.35f, 0.15f, 0.45f));

            var tip = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(tip.GetComponent<Collider>());
            tip.transform.SetParent(root.transform, false);
            tip.transform.localPosition = new Vector3(0f, 0f, 0.3f);
            tip.transform.localScale = Vector3.one * 0.16f;
            tip.GetComponent<Renderer>().sharedMaterial = UnitVisuals.MaterialFor(new Color(0.9f, 0.35f, 0.75f));

            foreach (var r in root.GetComponentsInChildren<Renderer>())
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            instance = root.AddComponent<CommanderLauncher>();
            instance.restPos = root.transform.localPosition;
            instance.restRot = root.transform.localRotation;
            eye.gameObject.AddComponent<CameraShake>();
        }

        public static void Kick() { if (instance != null) instance.kick = 1f; }
        public static void Swing() { if (instance != null) instance.swing = 1f; }

        void LateUpdate()
        {
            kick = Mathf.MoveTowards(kick, 0f, Time.deltaTime * 8f);
            swing = Mathf.MoveTowards(swing, 0f, Time.deltaTime * 5f);
            var t = transform;
            t.localPosition = restPos + new Vector3(-0.25f * Mathf.Sin(swing * Mathf.PI), 0f, -0.12f * kick);
            t.localRotation = restRot * Quaternion.Euler(-12f * kick, -70f * Mathf.Sin(swing * Mathf.PI), 0f);
        }
    }

    /// <summary>Small camera shake for hits and coughs.</summary>
    public class CameraShake : MonoBehaviour
    {
        static CameraShake instance;
        float trauma;
        Vector3 basePos;

        void Awake() { instance = this; basePos = transform.localPosition; }

        public static void Add(float amount)
        {
            if (instance != null) instance.trauma = Mathf.Min(1f, instance.trauma + amount);
        }

        void LateUpdate()
        {
            trauma = Mathf.MoveTowards(trauma, 0f, Time.deltaTime * 1.5f);
            float s = trauma * trauma * 0.25f;
            transform.localPosition = basePos + new Vector3(
                (Mathf.PerlinNoise(Time.time * 25f, 0f) - 0.5f) * s,
                (Mathf.PerlinNoise(0f, Time.time * 25f) - 0.5f) * s, 0f);
        }
    }
}
