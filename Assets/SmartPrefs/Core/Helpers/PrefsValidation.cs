using System;

namespace SmartPrefsLib.Helpers
{
    internal static class PrefsValidation
    {
        public static void ValidateKey(string key)
        {
            if (key == null)
            {
                throw new ArgumentNullException(nameof(key));
            }

            if (string.IsNullOrWhiteSpace(key))
            {
                throw new ArgumentException("Preference key cannot be empty or whitespace.", nameof(key));
            }
        }

        public static string BuildScopedKey(string prefix, string key)
        {
            ValidateKey(key);
            return string.Concat(prefix, key);
        }
    }
}
