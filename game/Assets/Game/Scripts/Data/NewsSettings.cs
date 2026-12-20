using UnityEngine;

namespace PathogenCommander
{
    /// <summary>
    /// Ali's patient log, the news ticker (design doc section 13). Lines per event; one is picked at random,
    /// and a line isn't used again until the others in its list have been. {day} and {mutation} are filled in.
    /// Funny, but every line must be true to the illness (facts in docs/biology_to_check.md).
    /// If Game config has no News settings, these defaults are used.
    /// </summary>
    [CreateAssetMenu(menuName = "Pathogen Commander/News settings", fileName = "News settings")]
    public class NewsSettings : ScriptableObject
    {
        [Tooltip("At least this many seconds between two lines from the patient log.")]
        public float minGap = 7f;
        [Tooltip("A quiet line this many seconds into a calm.")]
        public float quietLineDelay = 9f;

        [TextArea(1, 2)] public string[] dayStarted =
        {
            "Day {day}. Ali's mum made soup. Ali says he's fine. Ali is not fine.",
            "Day {day}. Ali asked for a day off school. The thermometer agreed.",
            "Day {day}. Ali's little sister keeps her distance. Smart: flu spreads in droplets.",
            "Day {day}. Ali is running out of tissues.",
            "Day {day}. Ali tried to play a video game. He gave up after one level.",
        };

        [TextArea(1, 2)] public string[] quietCalm =
        {
            "Ali is resting and drinking water. That's what doctors tell people with flu to do.",
            "Ali aches all over. The aches come mostly from his immune system's signals, not from the virus in his muscles.",
            "Ali coughed into his elbow. His family thanks him.",
            "Ali washed his hands. Too late for him, but it protects his family.",
            "Ali's friends sent 'get well soon' messages. From a safe distance.",
        };

        [TextArea(1, 2)] public string[] mutationBought =
        {
            "Ali's doctor: 'This flu is being stubborn.'",
            "The virus in Ali changed a little ({mutation}). Flu viruses change all the time.",
        };

        [TextArea(1, 2)] public string[] regionLost =
        {
            "Ali feels a little better. Don't celebrate yet, body.",
            "Ali sat up in bed and asked for toast. Bad sign for you.",
        };

        [TextArea(1, 2)] public string[] bossAppeared =
        {
            "Ali's breathing is heavy. Deep in his lungs, the air sacs are on guard.",
        };

        [TextArea(1, 2)] public string[] bossDefeated =
        {
            "Ali's doctor listens to his chest. Flu that reaches the lungs can turn into pneumonia.",
        };

        [TextArea(1, 2)] public string[] dendriticEscaped =
        {
            "The glands in Ali's neck are swollen: his lymph nodes are busy learning your shape.",
        };

        [TextArea(1, 2)] public string[] dendriticCaught =
        {
            "Ali's lymph nodes didn't get the message. Yet.",
        };

        [Header("Cells infected so far → a symptom line")]
        public int[] infectedMilestones = { 25, 80, 200 };
        [TextArea(1, 2)] public string[] milestoneLines =
        {
            "Ali's throat is sore.",
            "Ali isn't hungry. Not even for pizza.",
            "Ali can't stop shivering under two blankets. Chills come with a rising fever.",
        };
    }
}
