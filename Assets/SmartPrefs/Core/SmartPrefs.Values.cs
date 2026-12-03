using SmartPrefsLib.Helpers;
using UnityEngine;

namespace SmartPrefsLib
{
    public static partial class SmartPrefs
    {
        /// <summary>
        /// Standard value storage backed by <see cref="PlayerPrefs"/> for primitives
        /// and Newtonsoft.Json for complex types, with immediate save on write and delete.
        /// </summary>
        public static class Values
        {
            private const string KeyPrefix = PrefsPrefixes.Values;

            /// <summary>
            /// Gets the value stored under <paramref name="key"/> (scoped with <c>Values_</c>),
            /// or returns <paramref name="defaultValue"/> if the key does not exist.
            /// Primitives (<see cref="int"/>, <see cref="float"/>, <see cref="bool"/>, <see cref="string"/>)
            /// are read from native <see cref="PlayerPrefs"/>; all other types are deserialized via Newtonsoft.Json.
            /// </summary>
            public static T Get<T>(string key, T defaultValue = default)
            {
                string scopedKey = PrefsValidation.BuildScopedKey(KeyPrefix, key);
                return PlayerPrefsStorage.Get(scopedKey, defaultValue);
            }

            /// <summary>
            /// Saves <paramref name="value"/> under <paramref name="key"/> (scoped with <c>Values_</c>)
            /// and immediately writes <see cref="PlayerPrefs"/> to disk.
            /// Primitives (<see cref="int"/>, <see cref="float"/>, <see cref="bool"/>, <see cref="string"/>)
            /// are stored via native <see cref="PlayerPrefs"/>; all other types are serialized via Newtonsoft.Json.
            /// </summary>
            public static void Set<T>(string key, T value)
            {
                string scopedKey = PrefsValidation.BuildScopedKey(KeyPrefix, key);
                PlayerPrefsStorage.Set(scopedKey, value);
            }

            /// <summary>
            /// Returns <c>true</c> if <paramref name="key"/> (scoped with <c>Values_</c>) exists in <see cref="PlayerPrefs"/>.
            /// </summary>
            public static bool HasKey(string key)
            {
                string scopedKey = PrefsValidation.BuildScopedKey(KeyPrefix, key);
                return PlayerPrefs.HasKey(scopedKey);
            }

            /// <summary>
            /// Safely deletes <paramref name="key"/> (scoped with <c>Values_</c>) from <see cref="PlayerPrefs"/>
            /// and saves immediately if it exists. Does nothing when the key does not exist.
            /// </summary>
            public static void Delete(string key)
            {
                string scopedKey = PrefsValidation.BuildScopedKey(KeyPrefix, key);
                PlayerPrefsStorage.DeleteIfExists(scopedKey);
            }
        }
    }
}
