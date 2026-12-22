using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace PathogenCommander
{
    /// <summary>
    /// The vocal folds (act 2, the voice box): they open wide when Ali breathes in and narrow when he breathes out.
    /// When Ali tries to talk they snap shut for a moment. Each fold is a moving NavMesh obstacle.
    /// </summary>
    public class VocalFolds : MonoBehaviour
    {
        public Transform left, right;
        [Tooltip("Width of each fold (metres, across the voice box).")]
        public float foldWidth = 5f;
        float nextTalk, talkEnds;

        void Start() => nextTalk = Time.time + Random.Range(AirwaySettings.Current.talkEveryMin, AirwaySettings.Current.talkEveryMax);

        void Update()
        {
            var s = AirwaySettings.Current;
            if (AirwayClock.Running && Time.time >= nextTalk)
            {
                nextTalk = Time.time + Random.Range(s.talkEveryMin, s.talkEveryMax);
                talkEnds = Time.time + s.talkSeconds;
                Ticker.Post("Ali tries to say something. His voice is hoarse.");
                Sfx.PlayAt(SfxId.Windup, transform.position, 0.4f, 1.4f);
            }
            var b = BreathingCycle.Instance;
            float fill = b != null ? b.Fill01 : 1f;
            float gap = Time.time < talkEnds ? 0f : Mathf.Lerp(s.foldGapOut, s.foldGapIn, fill);
            float off = gap / 2f + foldWidth / 2f;
            var side = transform.right;
            if (left != null) left.position = Vector3.MoveTowards(left.position, transform.position - side * off, 12f * Time.deltaTime);
            if (right != null) right.position = Vector3.MoveTowards(right.position, transform.position + side * off, 12f * Time.deltaTime);
        }
    }
}
