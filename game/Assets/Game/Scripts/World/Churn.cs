using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace PathogenCommander
{
    /// <summary>The stomach churns: its MucusZone's push swaps from one side to the other.</summary>
    [RequireComponent(typeof(MucusZone))]
    public class Churn : MonoBehaviour
    {
        MucusZone zone;
        float nextFlip;
        Quaternion baseRotation;

        void Awake() { zone = GetComponent<MucusZone>(); baseRotation = transform.rotation; }

        void Update()
        {
            var s = GutSettings.Current;
            zone.pushSpeed = AirwayClock.Running ? s.churnPush : 0f;
            if (Time.time < nextFlip) return;
            nextFlip = Time.time + Mathf.Max(1f, s.churnEvery);
            bool flipped = Quaternion.Angle(transform.rotation, baseRotation) > 90f;
            transform.rotation = flipped ? baseRotation : baseRotation * Quaternion.Euler(0f, 180f, 0f);
        }
    }
}
