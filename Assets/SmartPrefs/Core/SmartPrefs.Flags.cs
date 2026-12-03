using SmartPrefsLib.Helpers;
using UnityEngine;

namespace SmartPrefsLib
{
    public static partial class SmartPrefs
    {
        /// <summary>
        /// One-way boolean flag storage backed by <see cref="PlayerPrefs"/> integers (<c>1</c> for set).
        /// </summary>
        public static class Flags
        {
            private const string KeyPrefix = PrefsPrefixes.Flags;

            /// <summary>
            /// Checks whether the flag under <paramref name="key"/> (scoped with <c>Flags_</c>) is set to <c>true</c>.
            /// If <paramref name="autoSet"/> is <c>true</c> and the flag is not yet set, sets it to <c>true</c>,
            /// saves immediately, and returns the initial value (<c>false</c>).
            /// </summary>
            public static bool Get(string key, bool autoSet = false)
            {
                string scopedKey = PrefsValidation.BuildScopedKey(KeyPrefix, key);
                bool isSet = PlayerPrefs.HasKey(scopedKey) && PlayerPrefsStorage.ReadBoolStrict(scopedKey);

                if (!isSet && autoSet)
                {
                    SetScopedFlag(scopedKey);
                }

                return isSet;
            }

            /// <summary>
            /// Sets the flag under <paramref name="key"/> (scoped with <c>Flags_</c>) to <c>true</c>
            /// and immediately writes <see cref="PlayerPrefs"/> to disk.
            /// </summary>
            public static void Set(string key)
            {
                string scopedKey = PrefsValidation.BuildScopedKey(KeyPrefix, key);
                SetScopedFlag(scopedKey);
            }

            private static void SetScopedFlag(string scopedKey)
            {
                PlayerPrefs.SetInt(scopedKey, 1);
                PlayerPrefs.Save();
            }
        }
    }
}
