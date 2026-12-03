using System;
using Newtonsoft.Json;
using UnityEngine;

namespace SmartPrefsLib.Helpers
{
    internal static class PlayerPrefsStorage
    {
        private const string StringSentinelA = "__SMARTPREFS_SENTINEL_A_7F3C__";
        private const string StringSentinelB = "__SMARTPREFS_SENTINEL_B_9A1E__";

        public static void Set<T>(string key, T value)
        {
            Type type = typeof(T);

            if (type == typeof(int))
            {
                PlayerPrefs.SetInt(key, (int)(object)value);
            }
            else if (type == typeof(float))
            {
                PlayerPrefs.SetFloat(key, (float)(object)value);
            }
            else if (type == typeof(bool))
            {
                PlayerPrefs.SetInt(key, (bool)(object)value ? 1 : 0);
            }
            else if (type == typeof(string))
            {
                PlayerPrefs.SetString(key, (string)(object)value ?? string.Empty);
            }
            else
            {
                string json = SerializeJson(key, value);
                PlayerPrefs.SetString(key, json);
            }

            PlayerPrefs.Save();
        }

        public static T Get<T>(string key, T defaultValue = default)
        {
            if (!PlayerPrefs.HasKey(key))
            {
                return defaultValue;
            }

            Type type = typeof(T);

            if (type == typeof(int))
            {
                return (T)(object)ReadIntStrict(key, type);
            }

            if (type == typeof(float))
            {
                return (T)(object)ReadFloatStrict(key);
            }

            if (type == typeof(bool))
            {
                return (T)(object)ReadBoolStrict(key);
            }

            if (type == typeof(string))
            {
                return (T)(object)ReadStringStrict(key, type);
            }

            string json = ReadStringStrict(key, type);
            return DeserializeJson<T>(key, json);
        }

        public static string SerializeJson<T>(string key, T value)
        {
            Type type = typeof(T);
            try
            {
                return JsonConvert.SerializeObject(value);
            }
            catch (JsonException ex)
            {
                throw new SmartPrefsJsonException(
                    key,
                    type,
                    $"Failed to serialize value of type '{type.Name}' for key '{key}'.",
                    ex);
            }
        }

        public static T DeserializeJson<T>(string key, string json)
        {
            Type type = typeof(T);
            if (string.IsNullOrWhiteSpace(json))
            {
                throw new SmartPrefsJsonException(
                    key,
                    type,
                    $"Stored JSON for key '{key}' is empty or whitespace and cannot be deserialized as '{type.Name}'.",
                    null);
            }

            try
            {
                return JsonConvert.DeserializeObject<T>(json);
            }
            catch (JsonException ex)
            {
                throw new SmartPrefsJsonException(
                    key,
                    type,
                    $"Failed to deserialize key '{key}' as '{type.Name}'.",
                    ex);
            }
        }

        public static void DeleteIfExists(string key)
        {
            if (!PlayerPrefs.HasKey(key))
            {
                return;
            }

            PlayerPrefs.DeleteKey(key);
            PlayerPrefs.Save();
        }

        private static int ReadIntStrict(string key, Type expectedType)
        {
            int first = PlayerPrefs.GetInt(key, 0);
            int second = PlayerPrefs.GetInt(key, 1);

            if (first == 0 && second == 1)
            {
                throw new SmartPrefsTypeException(
                    key,
                    expectedType,
                    $"Key '{key}' exists in PlayerPrefs, but its stored value is not an int (expected {expectedType.Name}).");
            }

            return first;
        }

        private static float ReadFloatStrict(string key)
        {
            float first = PlayerPrefs.GetFloat(key, 0f);
            float second = PlayerPrefs.GetFloat(key, 1f);

            if (first == 0f && second == 1f)
            {
                throw new SmartPrefsTypeException(
                    key,
                    typeof(float),
                    $"Key '{key}' exists in PlayerPrefs, but its stored value is not a float.");
            }

            return first;
        }

        public static bool ReadBoolStrict(string key)
        {
            int raw = ReadIntStrict(key, typeof(bool));
            return raw switch
            {
                0 => false,
                1 => true,
                _ => throw new SmartPrefsTypeException(
                    key,
                    typeof(bool),
                    $"Key '{key}' has stored integer value '{raw}', which is not a valid bool (expected 0 or 1).")
            };
        }

        public static string ReadStringStrict(string key, Type expectedType)
        {
            string first = PlayerPrefs.GetString(key, StringSentinelA);
            string second = PlayerPrefs.GetString(key, StringSentinelB);

            if (first == StringSentinelA && second == StringSentinelB)
            {
                throw new SmartPrefsTypeException(
                    key,
                    expectedType,
                    $"Key '{key}' exists in PlayerPrefs, but its stored value is not a string (expected {expectedType.Name}).");
            }

            return first;
        }
    }
}
