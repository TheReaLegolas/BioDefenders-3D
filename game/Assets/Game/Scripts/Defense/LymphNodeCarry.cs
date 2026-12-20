using System.Collections.Generic;
using UnityEngine;

namespace PathogenCommander
{
    /// <summary>
    /// Defense part 4 (design 12.3, plan_step_4.md): the lymph-node carry, from the immune system's side.
    /// When your cells destroy a virus, a piece of it (a sample) can drop. Walk over it to pick it up and run it
    /// to the lymph node in the neck, like a dendritic cell does. There, T and B cells that fit this flu are
    /// activated: killer T cells and antibodies can be bought from the next day on (and not before their first day).
    /// Antibodies are made for the forms you carried, so a mutant you never carried gets past them.
    /// </summary>
    [RequireComponent(typeof(DefenseMode))]
    public class LymphNodeCarry : MonoBehaviour
    {
        public static LymphNodeCarry Instance { get; private set; }

        /// <summary>The virus forms whose samples reached the lymph node.</summary>
        public readonly HashSet<UnitDefinition> Carried = new HashSet<UnitDefinition>();
        public bool Carrying => carrying != null;
        public UnitDefinition CarryingForm => carrying;
        public Vector3 LymphNode { get; private set; }
        public Vector3? SampleOnGround => sampleObject != null ? sampleObject.transform.position : (Vector3?)null;
        /// <summary>The day adaptive cells are ready (the day after the first delivery). 0 = no delivery yet.</summary>
        public int AdaptiveReadyDay { get; private set; }
        public int FirstDeliveryDay { get; private set; }

        DefenseMode mode;
        UnitDefinition carrying, sampleForm;
        GameObject sampleObject, nodeObject;
        float sampleExpires, nextTrail;
        bool firstDrop = true, toldPickup;

        const float PickupRadius = 2f, DeliverRadius = 4f, SampleLife = 35f, DropChance = 0.25f;

        void Awake() { mode = GetComponent<DefenseMode>(); Instance = this; }
        void OnDestroy() { if (Instance == this) Instance = null; }
        void OnEnable() { EventBus.Subscribe<UnitDied>(OnUnitDied); EventBus.Subscribe<CommanderDied>(OnCommanderDied); }
        void OnDisable() { EventBus.Unsubscribe<UnitDied>(OnUnitDied); EventBus.Unsubscribe<CommanderDied>(OnCommanderDied); }

        /// <summary>Called by DefenseMode.Begin: puts the lymph node in the neck (the middle of the airway).</summary>
        public void Begin()
        {
            var regions = GameSession.Instance.Regions;
            if (regions.Count == 0) return;
            // The lymph nodes in the neck collect what comes from the nose and throat: the area halfway down the airway.
            var r = regions[Mathf.Clamp(regions.Count / 2 - 1, 0, regions.Count - 1)];
            LymphNode = r.RallyPosition;
            nodeObject = Ball("Lymph node", LymphNode + Vector3.up * 1.2f, new Color(0.55f, 0.95f, 0.55f), 2.2f);
        }

        static GameObject Ball(string name, Vector3 at, Color color, float size)
        {
            var go = new GameObject(name);
            go.transform.position = at;
            go.transform.localScale = Vector3.one * size;
            go.AddComponent<MeshFilter>().sharedMesh = UnitVisuals.Sphere;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = UnitVisuals.MaterialFor(color);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go;
        }

        void OnUnitDied(UnitDied e)
        {
            if (!DefenseMode.Active || e.unit == null || e.unit.Team != Team.Red) return;
            if (Carrying || sampleObject != null) return;
            // Once every form in the field has been carried there's nothing new to learn.
            if (Carried.Contains(e.unit.Definition)) return;
            if (!firstDrop && Random.value > DropChance) return;
            firstDrop = false;
            sampleForm = e.unit.Definition;
            sampleObject = Ball("Flu sample", e.unit.transform.position + Vector3.up * 0.6f, new Color(1f, 0.75f, 1f), 0.7f);
            sampleExpires = Time.time + SampleLife;
            if (!toldPickup)
            {
                toldPickup = true;
                Radio.Say("A piece of the virus dropped! Walk over it and carry it to the lymph node (the green ball).");
            }
            else Radio.Say($"A sample of the {sampleForm.displayName.ToLower()} dropped. Grab it!");
        }

        void OnCommanderDied(CommanderDied e)
        {
            if (!Carrying) return;
            // You drop it where you fell.
            sampleForm = carrying;
            carrying = null;
            sampleObject = Ball("Flu sample", e.position + Vector3.up * 0.6f, new Color(1f, 0.75f, 1f), 0.7f);
            sampleExpires = Time.time + SampleLife;
        }

        void Update()
        {
            if (!DefenseMode.Active) return;
            var c = Commander.Instance;
            float t = Time.time;

            if (nodeObject != null)
                nodeObject.transform.localScale = Vector3.one * (2.2f + 0.15f * Mathf.Sin(t * (Carrying ? 6f : 2f)));

            if (sampleObject != null)
            {
                sampleObject.transform.position += Vector3.up * Mathf.Sin(t * 4f) * 0.004f;
                if (t >= sampleExpires)
                {
                    // Left too long: macrophages cleaned it up.
                    Effects.Pop(sampleObject.transform.position, new Color(1f, 0.75f, 1f), 0.8f);
                    Destroy(sampleObject);
                }
                else if (c != null && c.IsAlive && (c.Position - sampleObject.transform.position).WithY(0f).sqrMagnitude < PickupRadius * PickupRadius)
                {
                    carrying = sampleForm;
                    Effects.Pop(sampleObject.transform.position, new Color(1f, 0.75f, 1f), 1.2f);
                    Destroy(sampleObject);
                    Sfx.Play(SfxId.Blip, 0.8f, 1.3f);
                    Radio.Say($"You have a piece of the {carrying.displayName.ToLower()}. Run it to the lymph node!");
                }
            }

            if (Carrying && c != null && c.IsAlive)
            {
                if (t >= nextTrail) { nextTrail = t + 0.25f; Effects.Pop(c.Position + Vector3.up * 0.5f, new Color(1f, 0.85f, 1f), 0.3f); }
                if ((c.Position - LymphNode).WithY(0f).sqrMagnitude < DeliverRadius * DeliverRadius) Deliver();
            }
        }

        void Deliver()
        {
            var form = carrying;
            carrying = null;
            bool first = Carried.Count == 0;
            Carried.Add(form);
            mode.CarryDone = true;
            if (first)
            {
                FirstDeliveryDay = mode.Day;
                AdaptiveReadyDay = mode.Day + 1;
            }
            Effects.Burst(LymphNode + Vector3.up, new Color(0.55f, 0.95f, 0.55f), 2f);
            CameraShake.FovPunch(5f);
            Sfx.Play(SfxId.Achievement, 0.7f);
            EventBus.Publish(new BannerMessage { main = "Sample delivered!", sub = $"T and B cells that fit the {form.displayName.ToLower()} are getting ready" });
            int ready = Mathf.Max(AdaptiveReadyDay, FirstAdaptiveDay());
            Radio.Say(first ? $"The lymph node is on it. Killer T cells and antibodies in the shop from day {ready}."
                            : $"Antibodies can now be made for the {form.displayName.ToLower()} too.");
        }

        int FirstAdaptiveDay()
        {
            int d = 99;
            foreach (var r in mode.S.army) if (r.needsCarry) d = Mathf.Min(d, r.firstDay);
            return d == 99 ? 1 : d;
        }

        /// <summary>For antibodies: the carried form that is most common in the airway right now.</summary>
        public UnitDefinition BestCarriedForm()
        {
            UnitDefinition best = null;
            int most = -1;
            foreach (var f in Carried)
            {
                int n = 0;
                foreach (var u in Unit.Red) if (u.Definition == f) n++;
                if (n > most) { most = n; best = f; }
            }
            return best;
        }
    }
}
