#if UNITY_EDITOR
using UnityEngine;

namespace PathogenCommander
{
    /// <summary>
    /// Test shortcuts for the team, only in the Unity editor (this whole file is left out of builds):
    /// F8  +20 viruses with you (your first strain)
    /// F9  take the front area now and move there (Shift+F9: go straight to act 3, the lungs)
    /// F10 +10 mutation points
    /// F11 skip the calm, or end the wave now
    /// </summary>
    public class DebugKeys : MonoBehaviour
    {
        bool told;

        void Update()
        {
            var s = GameSession.Instance;
            if (s == null || (s.Phase != MatchPhase.Calm && s.Phase != MatchPhase.Wave)) return;

            if (GameInput.DebugKeyDown(8)) GiveViruses(s);
            if (GameInput.DebugKeyDown(9)) { if (GameInput.ShiftHeld) GoToAct(s, 3); else TakeFront(s); }
            if (GameInput.DebugKeyDown(10)) { s.AddPoints(10); Say("+10 mutation points."); }
            if (GameInput.DebugKeyDown(11))
            {
                if (s.Phase == MatchPhase.Calm) { s.Waves.StartWaveNow(); Say("Calm skipped."); }
                else { s.Waves.DebugEndWave(); Say("Wave ended."); }
            }
        }

        void Say(string text)
        {
            Radio.Say("[debug] " + text + (told ? "" : "  (F8 viruses, F9 next area, Shift+F9 lungs, F10 points, F11 next wave)"));
            told = true;
        }

        static UnitDefinition FirstForm(GameSession s) => s.Config.playerForms.Count > 0 ? s.Config.playerForms[0] : null;

        void GiveViruses(GameSession s)
        {
            var c = Commander.Instance;
            var form = FirstForm(s);
            if (c == null || form == null) return;
            int n = 0;
            for (int i = 0; i < 20 && !Army.AtCap; i++)
            {
                var u = Army.Spawn(form, c.transform.position + Army.SlotOffset(i, 1.2f));
                if (u == null) continue;
                u.Follow();
                n++;
            }
            Say($"+{n} viruses.");
        }

        void TakeFront(GameSession s)
        {
            var front = s.Front;
            if (front == null) return;
            front.DebugCapture(FirstForm(s));
            MoveToFront(s);
            Say($"Took the {front.displayName.ToLower()}.");
        }

        void GoToAct(GameSession s, int act)
        {
            int guard = 0;
            while (s.Front != null && s.Front.act < act && s.Phase != MatchPhase.Ended && guard++ < 50)
                s.Front.DebugCapture(FirstForm(s));
            MoveToFront(s);
            Say($"Jumped to act {act}.");
        }

        static void MoveToFront(GameSession s)
        {
            var c = Commander.Instance;
            if (s.Front == null || c == null) return;
            var rally = s.Front.RallyPosition;
            c.TeleportTo(rally);
            Army.RetreatTo(rally);   // brings the army along
        }
    }
}
#endif
