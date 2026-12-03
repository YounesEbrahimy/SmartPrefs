using System;

namespace SmartPrefsLib
{
    /// <summary>
    /// Thrown when an encrypted SmartPrefs entry fails integrity verification or decryption.
    /// </summary>
    public sealed class SmartPrefsSecurityException : SmartPrefsException
    {
        public string Key { get; }

        public SmartPrefsSecurityException(string key, string message)
            : base(message)
        {
            Key = key;
        }

        public SmartPrefsSecurityException(string key, string message, Exception innerException)
            : base(message, innerException)
        {
            Key = key;
        }
    }
}
