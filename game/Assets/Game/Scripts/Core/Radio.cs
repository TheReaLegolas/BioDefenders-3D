namespace PathogenCommander
{
    /// <summary>Shortcuts for the two text channels that never pause the game (design doc section 13).</summary>
    public static class Radio
    {
        /// <summary>Your commander's radio: short reactions and why something didn't work.</summary>
        public static void Say(string text) => EventBus.Publish(new RadioMessage { text = text });
    }

    public static class Ticker
    {
        /// <summary>Ali's news ticker: how the patient is doing.</summary>
        public static void Post(string text) => EventBus.Publish(new TickerMessage { text = text });
    }
}
