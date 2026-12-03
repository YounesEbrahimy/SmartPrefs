using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace SmartPrefsLib.Tests
{
    public sealed class SmartPrefsFlagsTests
    {
        private readonly List<string> _trackedKeys = new List<string>();

        private string TrackKey(string suffix)
        {
            string key = $"__smartprefs_flags_test_{suffix}__";
            if (!_trackedKeys.Contains(key))
            {
                _trackedKeys.Add(key);
            }

            PlayerPrefs.DeleteKey("Flags_" + key);
            SmartPrefs.Values.Delete(key);
            return key;
        }

        [TearDown]
        public void TearDown()
        {
            foreach (string key in _trackedKeys)
            {
                PlayerPrefs.DeleteKey("Flags_" + key);
                SmartPrefs.Values.Delete(key);
            }

            _trackedKeys.Clear();
        }

        [Test]
        public void Get_WhenMissingAndAutoSetFalse_RepeatedCallsAlwaysReturnFalseWithoutCreatingKey()
        {
            string key = TrackKey("missing_no_autoset");

            for (int i = 0; i < 10; i++)
            {
                Assert.IsFalse(SmartPrefs.Flags.Get(key));
                Assert.IsFalse(PlayerPrefs.HasKey("Flags_" + key));
            }
        }

        [Test]
        public void Get_WhenMissingAndAutoSetTrue_FirstReturnsFalseThenAllSubsequentReturnTrue()
        {
            string key = TrackKey("missing_autoset");

            Assert.IsFalse(SmartPrefs.Flags.Get(key, autoSet: true));
            Assert.IsTrue(PlayerPrefs.HasKey("Flags_" + key));
            Assert.AreEqual(1, PlayerPrefs.GetInt("Flags_" + key));

            for (int i = 0; i < 10; i++)
            {
                Assert.IsTrue(SmartPrefs.Flags.Get(key, autoSet: i % 2 == 0));
            }
        }

        [Test]
        public void Set_IsIdempotent_AndStoresFlagWithFlagsPrefix()
        {
            string key = TrackKey("set");

            SmartPrefs.Flags.Set(key);
            SmartPrefs.Flags.Set(key);

            Assert.IsTrue(PlayerPrefs.HasKey("Flags_" + key));
            Assert.AreEqual(1, PlayerPrefs.GetInt("Flags_" + key));
            Assert.IsFalse(PlayerPrefs.HasKey(key));
            Assert.IsTrue(SmartPrefs.Flags.Get(key));
            Assert.IsTrue(SmartPrefs.Flags.Get(key, autoSet: true));
        }

        [Test]
        public void Get_WhenStoredZero_RespectsAutoSetParameter()
        {
            string keyNoAuto = TrackKey("zero_no_autoset");
            PlayerPrefs.SetInt("Flags_" + keyNoAuto, 0);

            Assert.IsFalse(SmartPrefs.Flags.Get(keyNoAuto, autoSet: false));
            Assert.AreEqual(0, PlayerPrefs.GetInt("Flags_" + keyNoAuto));

            string keyAuto = TrackKey("zero_autoset");
            PlayerPrefs.SetInt("Flags_" + keyAuto, 0);

            Assert.IsFalse(SmartPrefs.Flags.Get(keyAuto, autoSet: true));
            Assert.AreEqual(1, PlayerPrefs.GetInt("Flags_" + keyAuto));
            Assert.IsTrue(SmartPrefs.Flags.Get(keyAuto));
        }

        [Test]
        public void Flags_IsCaseSensitiveAndIsolatedFromValues()
        {
            string keyLower = TrackKey("shared_name");
            string keyUpper = TrackKey("SHARED_NAME");

            SmartPrefs.Values.Set(keyLower, false);
            SmartPrefs.Flags.Set(keyLower);

            Assert.IsFalse(SmartPrefs.Values.Get<bool>(keyLower));
            Assert.IsTrue(SmartPrefs.Flags.Get(keyLower));
            Assert.IsFalse(SmartPrefs.Flags.Get(keyUpper));

            SmartPrefs.Values.Delete(keyLower);
            Assert.IsTrue(SmartPrefs.Flags.Get(keyLower));
        }

        [Test]
        public void InvalidKeys_ThrowArgumentExceptions()
        {
            Assert.Throws<ArgumentNullException>(() => SmartPrefs.Flags.Get(null));
            Assert.Throws<ArgumentNullException>(() => SmartPrefs.Flags.Get(null, autoSet: true));
            Assert.Throws<ArgumentNullException>(() => SmartPrefs.Flags.Set(null));

            string[] badKeys = { "", " ", "   ", "\t", "\r\n" };
            foreach (string badKey in badKeys)
            {
                Assert.Throws<ArgumentException>(() => SmartPrefs.Flags.Get(badKey));
                Assert.Throws<ArgumentException>(() => SmartPrefs.Flags.Get(badKey, autoSet: true));
                Assert.Throws<ArgumentException>(() => SmartPrefs.Flags.Set(badKey));
            }
        }

        [Test]
        public void CorruptedOrNonBoolValue_ThrowsSmartPrefsTypeException_EvenWhenAutoSetTrue()
        {
            string strKey = TrackKey("corrupt_str");
            PlayerPrefs.SetString("Flags_" + strKey, "true");
            Assert.Throws<SmartPrefsTypeException>(() => SmartPrefs.Flags.Get(strKey));
            Assert.Throws<SmartPrefsTypeException>(() => SmartPrefs.Flags.Get(strKey, autoSet: true));

            string floatKey = TrackKey("corrupt_float");
            PlayerPrefs.SetFloat("Flags_" + floatKey, 1f);
            Assert.Throws<SmartPrefsTypeException>(() => SmartPrefs.Flags.Get(floatKey));
            Assert.Throws<SmartPrefsTypeException>(() => SmartPrefs.Flags.Get(floatKey, autoSet: true));

            int[] invalidInts = { -1, 2, 42, int.MinValue, int.MaxValue };
            for (int i = 0; i < invalidInts.Length; i++)
            {
                string badIntKey = TrackKey($"corrupt_int_{i}");
                PlayerPrefs.SetInt("Flags_" + badIntKey, invalidInts[i]);
                Assert.Throws<SmartPrefsTypeException>(() => SmartPrefs.Flags.Get(badIntKey));
                Assert.Throws<SmartPrefsTypeException>(() => SmartPrefs.Flags.Get(badIntKey, autoSet: true));
            }
        }
    }
}
