using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace SmartPrefsLib.Tests
{
    public sealed class SmartPrefsSecureTests
    {
        private readonly List<string> _trackedKeys = new List<string>();

        [Serializable]
        private sealed class WalletData
        {
            public int Coins;
            public int Gems;
            public List<string> UnlockedItems;
            public Dictionary<string, DateTime> Timestamps;
        }

        private struct SecurePoint
        {
            public int X;
            public int Y;
        }

        private sealed class SelfReferencingNode
        {
            public SelfReferencingNode Next;
        }

        private string TrackKey(string suffix)
        {
            string key = $"__smartprefs_secure_test_{suffix}__";
            if (!_trackedKeys.Contains(key))
            {
                _trackedKeys.Add(key);
            }

            SmartPrefs.Secure.Delete(key);
            SmartPrefs.Values.Delete(key);
            return key;
        }

        [TearDown]
        public void TearDown()
        {
            foreach (string key in _trackedKeys)
            {
                SmartPrefs.Secure.Delete(key);
                SmartPrefs.Values.Delete(key);
            }

            _trackedKeys.Clear();
        }

        [Test]
        public void SetAndGet_PrimitivesBoundaryAndComplexObjects_RoundTrip()
        {
            string intMinKey = TrackKey("int_min");
            string intMaxKey = TrackKey("int_max");
            string floatNanKey = TrackKey("float_nan");
            string floatInfKey = TrackKey("float_inf");
            string boolKey = TrackKey("bool");
            string emptyStrKey = TrackKey("str_empty");
            string nullStrKey = TrackKey("str_null");
            string unicodeStrKey = TrackKey("str_unicode");
            string objKey = TrackKey("wallet");

            SmartPrefs.Secure.Set(intMinKey, int.MinValue);
            SmartPrefs.Secure.Set(intMaxKey, int.MaxValue);
            SmartPrefs.Secure.Set(floatNanKey, float.NaN);
            SmartPrefs.Secure.Set(floatInfKey, float.PositiveInfinity);
            SmartPrefs.Secure.Set(boolKey, true);
            SmartPrefs.Secure.Set(emptyStrKey, "");
            SmartPrefs.Secure.Set<string>(nullStrKey, null);
            SmartPrefs.Secure.Set(unicodeStrKey, "🔥 سلام 世界 \0 end");

            DateTime stamp = new DateTime(2026, 12, 3, 8, 15, 30, DateTimeKind.Utc);
            SmartPrefs.Secure.Set(objKey, new WalletData
            {
                Coins = 100,
                Gems = 25,
                UnlockedItems = new List<string> { "sword", "shield" },
                Timestamps = new Dictionary<string, DateTime> { { "daily", stamp } }
            });

            Assert.AreEqual(int.MinValue, SmartPrefs.Secure.Get<int>(intMinKey));
            Assert.AreEqual(int.MaxValue, SmartPrefs.Secure.Get<int>(intMaxKey));
            Assert.IsTrue(float.IsNaN(SmartPrefs.Secure.Get<float>(floatNanKey)));
            Assert.IsTrue(float.IsPositiveInfinity(SmartPrefs.Secure.Get<float>(floatInfKey)));
            Assert.IsTrue(SmartPrefs.Secure.Get<bool>(boolKey));
            Assert.AreEqual("", SmartPrefs.Secure.Get(emptyStrKey, "FALLBACK"));
            Assert.IsNull(SmartPrefs.Secure.Get(nullStrKey, "FALLBACK"));
            Assert.AreEqual("🔥 سلام 世界 \0 end", SmartPrefs.Secure.Get<string>(unicodeStrKey));

            WalletData loaded = SmartPrefs.Secure.Get<WalletData>(objKey);
            Assert.IsNotNull(loaded);
            Assert.AreEqual(100, loaded.Coins);
            Assert.AreEqual(25, loaded.Gems);
            CollectionAssert.AreEqual(new[] { "sword", "shield" }, loaded.UnlockedItems);
            Assert.AreEqual(stamp, loaded.Timestamps["daily"]);
        }

        [Test]
        public void LargePayload_EncryptsAndDecryptsCleanly()
        {
            string key = TrackKey("large_payload");
            var items = new List<string>(500);
            for (int i = 0; i < 500; i++)
            {
                items.Add($"item_{i}_{Guid.NewGuid():N}");
            }

            SmartPrefs.Secure.Set(key, items);
            List<string> loaded = SmartPrefs.Secure.Get<List<string>>(key);

            Assert.IsNotNull(loaded);
            Assert.AreEqual(500, loaded.Count);
            CollectionAssert.AreEqual(items, loaded);
        }

        [Test]
        public void StoredPayload_IsEncryptedAndUsesRandomIv()
        {
            string key = TrackKey("ciphertext");

            SmartPrefs.Secure.Set(key, "super_secret_value");
            string firstStored = PlayerPrefs.GetString("Secure_" + key);

            StringAssert.DoesNotContain("super_secret_value", firstStored);

            SmartPrefs.Secure.Set(key, "super_secret_value");
            string secondStored = PlayerPrefs.GetString("Secure_" + key);

            Assert.AreNotEqual(firstStored, secondStored);
            Assert.AreEqual("super_secret_value", SmartPrefs.Secure.Get<string>(key));
        }

        [Test]
        public void MissingKey_HasKey_AndDelete_BehaveCorrectly()
        {
            string key = TrackKey("lifecycle");

            Assert.IsFalse(SmartPrefs.Secure.HasKey(key));
            Assert.AreEqual(77, SmartPrefs.Secure.Get(key, 77));
            Assert.DoesNotThrow(() => SmartPrefs.Secure.Delete(key));

            SmartPrefs.Secure.Set(key, 123);
            Assert.IsTrue(SmartPrefs.Secure.HasKey(key));
            Assert.IsTrue(PlayerPrefs.HasKey("Secure_" + key));

            SmartPrefs.Secure.Delete(key);
            Assert.IsFalse(SmartPrefs.Secure.HasKey(key));
            Assert.IsFalse(PlayerPrefs.HasKey("Secure_" + key));
            Assert.DoesNotThrow(() => SmartPrefs.Secure.Delete(key));
        }

        [Test]
        public void BitFlippingEveryBytePosition_ThrowsSmartPrefsSecurityException()
        {
            string key = TrackKey("bitflip_all");
            SmartPrefs.Secure.Set(key, "payload_to_attack");
            byte[] original = Convert.FromBase64String(PlayerPrefs.GetString("Secure_" + key));

            // Attack version byte (0), IV (1..16), ciphertext (17..len-33), and MAC (len-32..len-1)
            for (int i = 0; i < original.Length; i++)
            {
                byte[] mutated = (byte[])original.Clone();
                mutated[i] ^= 0x01;
                PlayerPrefs.SetString("Secure_" + key, Convert.ToBase64String(mutated));

                Assert.Throws<SmartPrefsSecurityException>(
                    () => SmartPrefs.Secure.Get<string>(key),
                    $"Expected bit flip at byte index {i} to fail verification.");
            }
        }

        [Test]
        public void TruncationExtensionAndMalformedBase64_ThrowSmartPrefsSecurityException()
        {
            string key = TrackKey("trunc_ext");
            SmartPrefs.Secure.Set(key, 42);
            byte[] original = Convert.FromBase64String(PlayerPrefs.GetString("Secure_" + key));

            // Truncated payloads (including 0, 1, 64, and len - 1)
            int[] truncatedLengths = { 0, 1, 17, 64, original.Length - 1 };
            foreach (int len in truncatedLengths)
            {
                byte[] shorter = new byte[len];
                Array.Copy(original, shorter, len);
                PlayerPrefs.SetString("Secure_" + key, Convert.ToBase64String(shorter));
                Assert.Throws<SmartPrefsSecurityException>(() => SmartPrefs.Secure.Get<int>(key));
            }

            // Extended payloads (+1 byte, +16 bytes)
            foreach (int extra in new[] { 1, 16 })
            {
                byte[] longer = new byte[original.Length + extra];
                Array.Copy(original, longer, original.Length);
                PlayerPrefs.SetString("Secure_" + key, Convert.ToBase64String(longer));
                Assert.Throws<SmartPrefsSecurityException>(() => SmartPrefs.Secure.Get<int>(key));
            }

            // Plaintext / whitespace / bad Base64
            foreach (string garbage in new[] { "", "   ", "999999", "not-base64!!!" })
            {
                PlayerPrefs.SetString("Secure_" + key, garbage);
                Assert.Throws<SmartPrefsSecurityException>(() => SmartPrefs.Secure.Get<int>(key));
            }
        }

        [Test]
        public void KeyRelocationAndCaseChange_ThrowSmartPrefsSecurityException()
        {
            string sourceKey = TrackKey("relocate_src");
            string targetKey = TrackKey("relocate_dst");
            string caseKey = TrackKey("RELOCATE_SRC");

            SmartPrefs.Secure.Set(sourceKey, 1000);
            string ciphertext = PlayerPrefs.GetString("Secure_" + sourceKey);

            PlayerPrefs.SetString("Secure_" + targetKey, ciphertext);
            Assert.Throws<SmartPrefsSecurityException>(() => SmartPrefs.Secure.Get<int>(targetKey));

            PlayerPrefs.SetString("Secure_" + caseKey, ciphertext);
            Assert.Throws<SmartPrefsSecurityException>(() => SmartPrefs.Secure.Get<int>(caseKey));
        }

        [Test]
        public void NonStringStoredEntry_AndIncompatibleJsonTarget_Throw()
        {
            string intKey = TrackKey("wrong_pp_int");
            PlayerPrefs.SetInt("Secure_" + intKey, 5);
            Assert.Throws<SmartPrefsTypeException>(() => SmartPrefs.Secure.Get<int>(intKey));

            string floatKey = TrackKey("wrong_pp_float");
            PlayerPrefs.SetFloat("Secure_" + floatKey, 3.14f);
            Assert.Throws<SmartPrefsTypeException>(() => SmartPrefs.Secure.Get<float>(floatKey));

            string mismatchKey = TrackKey("wrong_json_target");
            SmartPrefs.Secure.Set(mismatchKey, "not_an_int");
            Assert.Throws<SmartPrefsJsonException>(() => SmartPrefs.Secure.Get<int>(mismatchKey));

            string nullStructKey = TrackKey("null_struct");
            SmartPrefs.Secure.Set<SecurePoint?>(nullStructKey, null);
            Assert.Throws<SmartPrefsJsonException>(() => SmartPrefs.Secure.Get<SecurePoint>(nullStructKey));
        }

        [Test]
        public void FailedSerialization_ThrowsSmartPrefsJsonException_AndPreservesPreviousEncryptedEntry()
        {
            string key = TrackKey("self_ref");
            SmartPrefs.Secure.Set(key, 888);

            var node = new SelfReferencingNode();
            node.Next = node;

            Assert.Throws<SmartPrefsJsonException>(() => SmartPrefs.Secure.Set(key, node));
            Assert.AreEqual(888, SmartPrefs.Secure.Get<int>(key));
        }

        [Test]
        public void InvalidKeys_ThrowArgumentExceptions()
        {
            Assert.Throws<ArgumentNullException>(() => SmartPrefs.Secure.Get<int>(null));
            Assert.Throws<ArgumentNullException>(() => SmartPrefs.Secure.Set(null, 1));
            Assert.Throws<ArgumentNullException>(() => SmartPrefs.Secure.HasKey(null));
            Assert.Throws<ArgumentNullException>(() => SmartPrefs.Secure.Delete(null));

            string[] badKeys = { "", " ", "   ", "\t", "\r\n" };
            foreach (string badKey in badKeys)
            {
                Assert.Throws<ArgumentException>(() => SmartPrefs.Secure.Get<int>(badKey));
                Assert.Throws<ArgumentException>(() => SmartPrefs.Secure.Set(badKey, 1));
                Assert.Throws<ArgumentException>(() => SmartPrefs.Secure.HasKey(badKey));
                Assert.Throws<ArgumentException>(() => SmartPrefs.Secure.Delete(badKey));
            }
        }
    }
}
