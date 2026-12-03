using SmartPrefsLib.Helpers;
using UnityEngine;

namespace SmartPrefsLib
{
    public static partial class SmartPrefs
    {
        /// <summary>
        /// Encrypted and tamper-checked preference storage backed by AES-256-CBC, HMAC-SHA256,
        /// and Newtonsoft.Json, with immediate save on write and delete.
        /// </summary>
        public static class Secure
        {
            private const string KeyPrefix = PrefsPrefixes.Secure;

            /// <summary>
            /// Decrypts, verifies integrity, and deserializes the value stored under <paramref name="key"/>
            /// (scoped with <c>Secure_</c>), or returns <paramref name="defaultValue"/> if the key does not exist.
            /// Throws <see cref="SmartPrefsSecurityException"/> if the stored payload was tampered with, moved, or corrupted.
            /// </summary>
            public static T Get<T>(string key, T defaultValue = default)
            {
                string scopedKey = PrefsValidation.BuildScopedKey(KeyPrefix, key);
                if (!PlayerPrefs.HasKey(scopedKey))
                {
                    return defaultValue;
                }

                string encrypted = PlayerPrefsStorage.ReadStringStrict(scopedKey, typeof(T));
                string json = PlayerPrefsCrypto.Decrypt(scopedKey, encrypted);
                return PlayerPrefsStorage.DeserializeJson<T>(scopedKey, json);
            }

            /// <summary>
            /// Serializes, encrypts, authenticates, and saves <paramref name="value"/> under <paramref name="key"/>
            /// (scoped with <c>Secure_</c>), then immediately writes <see cref="PlayerPrefs"/> to disk.
            /// </summary>
            public static void Set<T>(string key, T value)
            {
                string scopedKey = PrefsValidation.BuildScopedKey(KeyPrefix, key);
                string json = PlayerPrefsStorage.SerializeJson(scopedKey, value);
                string encrypted = PlayerPrefsCrypto.Encrypt(scopedKey, json);
                PlayerPrefs.SetString(scopedKey, encrypted);
                PlayerPrefs.Save();
            }

            /// <summary>
            /// Returns <c>true</c> if <paramref name="key"/> (scoped with <c>Secure_</c>) exists in <see cref="PlayerPrefs"/>.
            /// </summary>
            public static bool HasKey(string key)
            {
                string scopedKey = PrefsValidation.BuildScopedKey(KeyPrefix, key);
                return PlayerPrefs.HasKey(scopedKey);
            }

            /// <summary>
            /// Safely deletes <paramref name="key"/> (scoped with <c>Secure_</c>) from <see cref="PlayerPrefs"/>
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
