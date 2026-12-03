using System;

namespace SmartPrefsLib
{
    /// <summary>
    /// Thrown when an existing PlayerPrefs entry cannot be read as the requested type.
    /// </summary>
    public sealed class SmartPrefsTypeException : SmartPrefsException
    {
        public string Key { get; }
        public Type ExpectedType { get; }

        public SmartPrefsTypeException(string key, Type expectedType, string message)
            : base(message)
        {
            Key = key;
            ExpectedType = expectedType;
        }
    }
}
