using UnityEngine;

namespace PathogenCommander
{
    // Every event that goes through the EventBus. Small structs, no logic.
    // Listeners: HUD, news ticker, radio, immune AI, MatchLogger.

    public struct MatchStarted { public string participantCode; public bool vaccinated; }
    public struct MatchEnded { public MatchResult result; public string reason; }

    public struct DayStarted { public int day; }
    public struct CalmStarted { public int day; public float duration; }
    public struct WaveStarted { public int day; public int enemyCount; }
    public struct WaveEnded { public int day; }

    public struct RegionCaptured { public Region region; }
    public struct RegionLost { public Region region; }
    public struct RetreatStarted { public Region from; public Region to; }
    public struct FrontAdvanced { public Region newFront; }

    public struct UnitFired { public UnitDefinition definition; }
    /// <summary>One trigger pull of a gun (it may fire several viruses). gun = 0-3 (keys 1-4).</summary>
    public struct GunFired { public int gun; public int viruses; }
    /// <summary>A special or the hook item was used.</summary>
    public struct SpecialUsed { public WeaponKind kind; }
    public struct UnitDied { public Unit unit; public DamageType cause; }
    public struct CellInfected { public HostCell cell; public UnitDefinition by; }
    public struct CellDestroyed { public HostCell cell; public DamageType cause; }
    public struct CellReleasedUnit { public HostCell cell; public Unit unit; }

    public struct CommanderDied { public Vector3 position; }
    public struct CommanderRespawned { public Vector3 position; }

    public struct CoughHappened { public int unitsThrownOut; }
    /// <summary>Norovirus route: Ali washed his hands (units = viruses washed off).</summary>
    public struct HandsWashed { public int unitsWashedOff; public bool properly; }
    /// <summary>Norovirus route: Ali vomited (units = viruses thrown out of the stomach).</summary>
    public struct VomitHappened { public int unitsThrownOut; }
    public struct AntibodiesLocked { public UnitDefinition form; }
    public struct MutationBought { public MutationDefinition mutation; }
    public struct MutationPointsChanged { public int points; }

    /// <summary>A short line from your own commander ("Macrophage incoming!").</summary>
    public struct RadioMessage { public string text; }
    /// <summary>A big line across the screen (GameUI).</summary>
    public struct BannerMessage { public string main, sub; }

    // Act 3 and medicine (step 2.2b)
    public struct FeverChanged { public float temperature; }
    public struct AntibioticGiven { public int unitsHurt; }
    public struct BossAppeared { public ImmuneCell boss; }
    public struct BossDefeated { public UnitDefinition boss; }
    public struct DendriticGotSample { public ImmuneCell cell; }
    public struct DendriticCaught { public int delayDays; }
    public struct DendriticEscaped { }
    /// <summary>A line on Ali's news ticker ("Ali's temperature: 38.5°C").</summary>
    public struct TickerMessage { public string text; }
}
