using System;

namespace SmartPrefsLib
{
    /// <summary>
    /// Base exception type for SmartPrefs errors.
    /// </summary>
    public class SmartPrefsException : Exception
    {
        public SmartPrefsException(string message) : base(message)
        {
        }

        public SmartPrefsException(string message, Exception innerException) : base(message, innerException)
        {
        }
    }
}
