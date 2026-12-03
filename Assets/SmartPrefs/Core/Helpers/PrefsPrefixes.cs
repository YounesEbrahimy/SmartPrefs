namespace SmartPrefsLib.Helpers
{
    /// <summary>
    /// Grouped PlayerPrefs key prefixes used by each SmartPrefs helper block
    /// to keep keys isolated across blocks.
    /// </summary>
    internal static class PrefsPrefixes
    {
        public const string Values = "Values_";
        public const string Flags = "Flags_";
        public const string Secure = "Secure_";
    }
}
