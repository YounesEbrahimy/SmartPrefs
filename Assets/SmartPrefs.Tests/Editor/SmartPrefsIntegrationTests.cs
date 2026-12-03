using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace SmartPrefsLib.Tests
{
    public sealed class SmartPrefsIntegrationTests
    {
        private readonly List<string> _trackedKeys = new List<string>();

        [Serializable]
        private sealed class GameSettings
        {
            public float MasterVolume;
            public bool Fullscreen;
            public string Language;
        }

        [Serializable]
        private sealed class PlayerSave
        {
            public int Gold;
            public List<string> Inventory;
        }

        private string TrackKey(string suffix)
        {
            string key = $"__smartprefs_integration_{suffix}__";
            if (!_trackedKeys.Contains(key))
            {
                _trackedKeys.Add(key);
            }

            SmartPrefs.Values.Delete(key);
            SmartPrefs.Secure.Delete(key);
            PlayerPrefs.DeleteKey("Flags_" + key);
            PlayerPrefs.DeleteKey(key);
            return key;
        }

        [TearDown]
        public void TearDown()
        {
            foreach (string key in _trackedKeys)
            {
                SmartPrefs.Values.Delete(key);
                SmartPrefs.Secure.Delete(key);
                PlayerPrefs.DeleteKey("Flags_" + key);
                PlayerPrefs.DeleteKey(key);
            }

            _trackedKeys.Clear();
        }

        [Test]
        public void AllThreeBlocks_SameKeyName_RemainStrictlyIsolatedAcrossReadsWritesAndDeletes()
        {
            string sharedKey = TrackKey("shared");

            PlayerPrefs.SetString(sharedKey, "raw_unprefixed");
            SmartPrefs.Values.Set(sharedKey, 123);
            SmartPrefs.Flags.Set(sharedKey);
            SmartPrefs.Secure.Set(sharedKey, new PlayerSave
            {
                Gold = 500,
                Inventory = new List<string> { "potion", "key" }
            });

            Assert.AreEqual("raw_unprefixed", PlayerPrefs.GetString(sharedKey));
            Assert.AreEqual(123, SmartPrefs.Values.Get<int>(sharedKey));
            Assert.IsTrue(SmartPrefs.Flags.Get(sharedKey));
            Assert.AreEqual(500, SmartPrefs.Secure.Get<PlayerSave>(sharedKey).Gold);

            // Deleting from Values does not touch Flags, Secure, or raw PlayerPrefs
            SmartPrefs.Values.Delete(sharedKey);
            Assert.IsFalse(SmartPrefs.Values.HasKey(sharedKey));
            Assert.IsTrue(SmartPrefs.Flags.Get(sharedKey));
            Assert.IsTrue(SmartPrefs.Secure.HasKey(sharedKey));
            Assert.AreEqual("raw_unprefixed", PlayerPrefs.GetString(sharedKey));

            // Deleting from Secure does not touch Flags or raw PlayerPrefs
            SmartPrefs.Secure.Delete(sharedKey);
            Assert.IsFalse(SmartPrefs.Secure.HasKey(sharedKey));
            Assert.IsTrue(SmartPrefs.Flags.Get(sharedKey));
            Assert.AreEqual("raw_unprefixed", PlayerPrefs.GetString(sharedKey));
        }

        [Test]
        public void CorruptingOneBlock_DoesNotAffectOtherBlocksWithSameKey()
        {
            string sharedKey = TrackKey("corrupt_isolation");

            SmartPrefs.Values.Set(sharedKey, 77);
            SmartPrefs.Flags.Set(sharedKey);
            SmartPrefs.Secure.Set(sharedKey, "valid_secret");

            // Corrupt only Secure_ entry
            PlayerPrefs.SetString("Secure_" + sharedKey, "tampered_garbage");

            Assert.Throws<SmartPrefsSecurityException>(() => SmartPrefs.Secure.Get<string>(sharedKey));
            Assert.AreEqual(77, SmartPrefs.Values.Get<int>(sharedKey));
            Assert.IsTrue(SmartPrefs.Flags.Get(sharedKey));
        }

        [Test]
        public void SimulatedFirstLaunchAndSessionProgression_WorksEndToEnd()
        {
            string onboardingFlag = TrackKey("onboarding_done");
            string settingsKey = TrackKey("settings");
            string saveKey = TrackKey("player_save");

            // Session 1: first launch initializes defaults
            if (!SmartPrefs.Flags.Get(onboardingFlag, autoSet: true))
            {
                SmartPrefs.Values.Set(settingsKey, new GameSettings
                {
                    MasterVolume = 0.8f,
                    Fullscreen = true,
                    Language = "en"
                });

                SmartPrefs.Secure.Set(saveKey, new PlayerSave
                {
                    Gold = 100,
                    Inventory = new List<string> { "starter_sword" }
                });
            }

            // Session 2: flag is now true, so defaults are NOT overwritten; mutate save & settings
            Assert.IsTrue(SmartPrefs.Flags.Get(onboardingFlag, autoSet: true));

            var loadedSave = SmartPrefs.Secure.Get<PlayerSave>(saveKey);
            loadedSave.Gold += 250;
            loadedSave.Inventory.Add("shield");
            SmartPrefs.Secure.Set(saveKey, loadedSave);

            var loadedSettings = SmartPrefs.Values.Get<GameSettings>(settingsKey);
            loadedSettings.MasterVolume = 0.5f;
            SmartPrefs.Values.Set(settingsKey, loadedSettings);

            // Session 3: verify persisted state
            Assert.AreEqual(350, SmartPrefs.Secure.Get<PlayerSave>(saveKey).Gold);
            CollectionAssert.AreEqual(new[] { "starter_sword", "shield" }, SmartPrefs.Secure.Get<PlayerSave>(saveKey).Inventory);
            Assert.AreEqual(0.5f, SmartPrefs.Values.Get<GameSettings>(settingsKey).MasterVolume, 0.0001f);
            Assert.IsTrue(SmartPrefs.Values.Get<GameSettings>(settingsKey).Fullscreen);
        }

        [Test]
        public void StressTest_HundredInterleavedKeysAcrossAllBlocks()
        {
            const int count = 100;
            var keys = new string[count];

            for (int i = 0; i < count; i++)
            {
                string key = TrackKey($"stress_{i}");
                keys[i] = key;

                SmartPrefs.Values.Set(key, i * 10);
                SmartPrefs.Secure.Set(key, $"sec_{i}");
                bool initial = SmartPrefs.Flags.Get(key, autoSet: i % 2 == 0);
                Assert.IsFalse(initial);
            }

            for (int i = 0; i < count; i++)
            {
                string key = keys[i];
                Assert.AreEqual(i * 10, SmartPrefs.Values.Get<int>(key));
                Assert.AreEqual($"sec_{i}", SmartPrefs.Secure.Get<string>(key));
                Assert.AreEqual(i % 2 == 0, SmartPrefs.Flags.Get(key));
            }

            // Delete even keys from Values and odd keys from Secure
            for (int i = 0; i < count; i++)
            {
                if (i % 2 == 0)
                {
                    SmartPrefs.Values.Delete(keys[i]);
                }
                else
                {
                    SmartPrefs.Secure.Delete(keys[i]);
                }
            }

            for (int i = 0; i < count; i++)
            {
                Assert.AreEqual(i % 2 != 0, SmartPrefs.Values.HasKey(keys[i]));
                Assert.AreEqual(i % 2 == 0, SmartPrefs.Secure.HasKey(keys[i]));
                Assert.AreEqual(i % 2 == 0, SmartPrefs.Flags.Get(keys[i]));
            }
        }
    }
}
