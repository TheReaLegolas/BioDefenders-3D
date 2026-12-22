using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace PathogenCommander
{
    /// <summary>True while a match is being played (the moving airway waits for the start).</summary>
    static class AirwayClock
    {
        public static bool Running
        {
            get
            {
                var s = GameSession.Instance;
                return s != null && s.Phase != MatchPhase.NotStarted && s.Phase != MatchPhase.Ended;
            }
        }
    }
}
