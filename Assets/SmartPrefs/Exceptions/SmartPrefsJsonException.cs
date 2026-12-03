using System;

namespace SmartPrefsLib
{
    /// <summary>
    /// Thrown when Newtonsoft.Json serialization or deserialization fails for a SmartPrefs key.
    /// </summary>
    public sealed class SmartPrefsJsonException : SmartPrefsException
    {
        public string Key { get; }
        public Type TargetType { get; }

        public SmartPrefsJsonException(string key, Type targetType, string message, Exception innerException)
            : base(message, innerException)
        {
            Key = key;
            TargetType = targetType;
        }
    }
}
