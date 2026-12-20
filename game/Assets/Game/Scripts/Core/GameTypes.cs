namespace PathogenCommander
{
    // Unit tags (design doc, section 15, contract 2).
    public enum Team { Red, Blue }
    public enum MicrobeType { Virus, Bacteria, Parasite, Immune }

    // Damage types (section 15, contract 1). An antibody hit also carries the form it was made for.
    public enum DamageType { Physical, Phagocytosis, Antibody, KillerT, Antibiotic, Acid, Fever, Infection }

    public enum RegionKind
    {
        /// <summary>Control rises as body cells get infected (viruses).</summary>
        InfectCells,
        /// <summary>Control rises as units reach the far side (e.g. the voice box).</summary>
        Cross,
    }

    public enum RegionState { Enemy, Contested, Captured }

    public enum MatchPhase { NotStarted, Calm, Wave, Ended }

    public enum MatchResult { None, Win, Loss, Sepsis, Quit }

    /// <summary>Attack: you are the flu. Defense: you are the immune system (design 14).</summary>
    public enum GameMode { Attack, Defense }
}
