using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using NUnit.Framework;
using UnityEngine;

namespace SmartPrefsLib.Tests
{
    public sealed class SmartPrefsValuesTests
    {
        private readonly List<string> _trackedKeys = new List<string>();

        [Serializable]
        private sealed class PlayerProfile
        {
            public string Name;
            public int Level;
            public List<string> Tags;
            public Dictionary<string, int> Stats;
        }

        private struct PointStruct
        {
            public int X;
            public int Y;
        }

        private enum Difficulty
        {
            Easy = 0,
            Normal = 1,
            Hard = 2
        }

        private sealed class SelfReferencingNode
        {
            public SelfReferencingNode Next;
        }

        private string TrackKey(string suffix)
        {
            string key = $"__smartprefs_values_test_{suffix}__";
            if (!_trackedKeys.Contains(key))
            {
                _trackedKeys.Add(key);
            }

            SmartPrefs.Values.Delete(key);
            return key;
        }

        [TearDown]
        public void TearDown()
        {
            foreach (string key in _trackedKeys)
            {
                SmartPrefs.Values.Delete(key);
            }

            _trackedKeys.Clear();
        }

        [Test]
        public void Primitives_AreRoutedToNativePlayerPrefs()
        {
            string intKey = TrackKey("int");
            string floatKey = TrackKey("float");
            string boolKey = TrackKey("bool");
            string strKey = TrackKey("str");

            SmartPrefs.Values.Set(intKey, 42);
            SmartPrefs.Values.Set(floatKey, 3.5f);
            SmartPrefs.Values.Set(boolKey, true);
            SmartPrefs.Values.Set(strKey, "hello");

            Assert.AreEqual(42, PlayerPrefs.GetInt("Values_" + intKey));
            Assert.AreEqual(3.5f, PlayerPrefs.GetFloat("Values_" + floatKey));
            Assert.AreEqual(1, PlayerPrefs.GetInt("Values_" + boolKey));
            Assert.AreEqual("hello", PlayerPrefs.GetString("Values_" + strKey));

            Assert.IsFalse(PlayerPrefs.HasKey(intKey));
            Assert.IsFalse(PlayerPrefs.HasKey(floatKey));
            Assert.IsFalse(PlayerPrefs.HasKey(boolKey));
            Assert.IsFalse(PlayerPrefs.HasKey(strKey));

            Assert.AreEqual(42, SmartPrefs.Values.Get<int>(intKey));
            Assert.AreEqual(3.5f, SmartPrefs.Values.Get<float>(floatKey));
            Assert.IsTrue(SmartPrefs.Values.Get<bool>(boolKey));
            Assert.AreEqual("hello", SmartPrefs.Values.Get<string>(strKey));
        }

        [Test]
        public void IntBoundaryValues_RoundTripAccurately()
        {
            int[] values = { int.MinValue, -1, 0, 1, int.MaxValue };
            for (int i = 0; i < values.Length; i++)
            {
                string key = TrackKey($"int_bound_{i}");
                SmartPrefs.Values.Set(key, values[i]);
                Assert.AreEqual(values[i], SmartPrefs.Values.Get(key, 999));
            }
        }

        [Test]
        public void FloatBoundaryAndSpecialValues_RoundTripAccurately()
        {
            float[] finiteValues = { float.MinValue, -1f, -0f, 0f, float.Epsilon, 1f, float.MaxValue };
            for (int i = 0; i < finiteValues.Length; i++)
            {
                string key = TrackKey($"float_bound_{i}");
                SmartPrefs.Values.Set(key, finiteValues[i]);
                Assert.AreEqual(finiteValues[i], SmartPrefs.Values.Get(key, 123.45f));
            }

            string nanKey = TrackKey("float_nan");
            SmartPrefs.Values.Set(nanKey, float.NaN);
            Assert.IsTrue(float.IsNaN(SmartPrefs.Values.Get<float>(nanKey)));

            string posInfKey = TrackKey("float_pos_inf");
            SmartPrefs.Values.Set(posInfKey, float.PositiveInfinity);
            Assert.IsTrue(float.IsPositiveInfinity(SmartPrefs.Values.Get<float>(posInfKey)));

            string negInfKey = TrackKey("float_neg_inf");
            SmartPrefs.Values.Set(negInfKey, float.NegativeInfinity);
            Assert.IsTrue(float.IsNegativeInfinity(SmartPrefs.Values.Get<float>(negInfKey)));
        }

        [Test]
        public void TrickyStrings_IncludingSentinelsUnicodeAndEmpty_RoundTrip()
        {
            string[] trickyStrings =
            {
                "",
                "   ",
                "\r\n\t",
                "__SMARTPREFS_SENTINEL_A_7F3C__",
                "__SMARTPREFS_SENTINEL_B_9A1E__",
                "{\"not\":\"parsed\"}",
                "🔥 سلام 世界 end",
                new string('x', 4096)
            };

            for (int i = 0; i < trickyStrings.Length; i++)
            {
                string key = TrackKey($"str_tricky_{i}");
                SmartPrefs.Values.Set(key, trickyStrings[i]);
                Assert.IsTrue(SmartPrefs.Values.HasKey(key));
                Assert.AreEqual(trickyStrings[i], SmartPrefs.Values.Get(key, "FALLBACK"));
            }

            string nullStrKey = TrackKey("str_null");
            SmartPrefs.Values.Set<string>(nullStrKey, null);
            Assert.AreEqual(string.Empty, SmartPrefs.Values.Get(nullStrKey, "FALLBACK"));
        }

        [Test]
        public void ComplexAndNonPrimitiveTypes_AreSerializedWithNewtonsoftJson()
        {
            string profileKey = TrackKey("profile");
            var profile = new PlayerProfile
            {
                Name = "Younes",
                Level = 7,
                Tags = new List<string> { "alpha", "tester" },
                Stats = new Dictionary<string, int> { { "str", 15 }, { "dex", 20 } }
            };

            SmartPrefs.Values.Set(profileKey, profile);
            PlayerProfile loaded = SmartPrefs.Values.Get<PlayerProfile>(profileKey);

            Assert.IsNotNull(loaded);
            Assert.AreEqual("Younes", loaded.Name);
            Assert.AreEqual(7, loaded.Level);
            CollectionAssert.AreEqual(new[] { "alpha", "tester" }, loaded.Tags);
            Assert.AreEqual(15, loaded.Stats["str"]);
            Assert.AreEqual(20, loaded.Stats["dex"]);

            string structKey = TrackKey("struct");
            SmartPrefs.Values.Set(structKey, new PointStruct { X = -10, Y = 42 });
            PointStruct loadedPoint = SmartPrefs.Values.Get<PointStruct>(structKey);
            Assert.AreEqual(-10, loadedPoint.X);
            Assert.AreEqual(42, loadedPoint.Y);

            string enumKey = TrackKey("enum");
            SmartPrefs.Values.Set(enumKey, Difficulty.Hard);
            Assert.AreEqual(Difficulty.Hard, SmartPrefs.Values.Get<Difficulty>(enumKey));

            string guidKey = TrackKey("guid");
            Guid guid = Guid.NewGuid();
            SmartPrefs.Values.Set(guidKey, guid);
            Assert.AreEqual(guid, SmartPrefs.Values.Get<Guid>(guidKey));

            string dtKey = TrackKey("datetime");
            DateTime utcNow = new DateTime(2026, 12, 3, 12, 0, 0, DateTimeKind.Utc);
            SmartPrefs.Values.Set(dtKey, utcNow);
            Assert.AreEqual(utcNow, SmartPrefs.Values.Get<DateTime>(dtKey));

            string nullableNullKey = TrackKey("nullable_null");
            SmartPrefs.Values.Set<int?>(nullableNullKey, null);
            Assert.IsNull(SmartPrefs.Values.Get<int?>(nullableNullKey, 123));

            string nullableValKey = TrackKey("nullable_val");
            SmartPrefs.Values.Set<int?>(nullableValKey, 55);
            Assert.AreEqual(55, SmartPrefs.Values.Get<int?>(nullableValKey));
        }

        [Test]
        public void LargeCollection_RoundTripsCleanly()
        {
            string key = TrackKey("large_list");
            var list = new List<int>(1000);
            for (int i = 0; i < 1000; i++)
            {
                list.Add(i * 3);
            }

            SmartPrefs.Values.Set(key, list);
            List<int> loaded = SmartPrefs.Values.Get<List<int>>(key);

            Assert.IsNotNull(loaded);
            Assert.AreEqual(1000, loaded.Count);
            Assert.AreEqual(2997, loaded[999]);
        }

        [Test]
        public void OverwritingKeyWithDifferentTypes_UpdatesTypeCleanly()
        {
            string key = TrackKey("overwrite_type");

            SmartPrefs.Values.Set(key, 10);
            Assert.AreEqual(10, SmartPrefs.Values.Get<int>(key));

            SmartPrefs.Values.Set(key, "now_a_string");
            Assert.Throws<SmartPrefsTypeException>(() => SmartPrefs.Values.Get<int>(key));
            Assert.AreEqual("now_a_string", SmartPrefs.Values.Get<string>(key));

            SmartPrefs.Values.Set(key, new PointStruct { X = 3, Y = 4 });
            PointStruct p = SmartPrefs.Values.Get<PointStruct>(key);
            Assert.AreEqual(3, p.X);
            Assert.AreEqual(4, p.Y);

            SmartPrefs.Values.Set(key, true);
            Assert.IsTrue(SmartPrefs.Values.Get<bool>(key));
            Assert.Throws<SmartPrefsTypeException>(() => SmartPrefs.Values.Get<PointStruct>(key));
        }

        [Test]
        public void Values_DoesNotCollideWithUnprefixedPlayerPrefsKey()
        {
            string key = TrackKey("isolation");
            try
            {
                PlayerPrefs.SetInt(key, 999);

                Assert.IsFalse(SmartPrefs.Values.HasKey(key));
                Assert.AreEqual(0, SmartPrefs.Values.Get(key, 0));

                SmartPrefs.Values.Set(key, 123);
                Assert.AreEqual(123, SmartPrefs.Values.Get<int>(key));
                Assert.AreEqual(999, PlayerPrefs.GetInt(key));

                SmartPrefs.Values.Delete(key);
                Assert.IsFalse(SmartPrefs.Values.HasKey(key));
                Assert.IsFalse(PlayerPrefs.HasKey("Values_" + key));
                Assert.AreEqual(999, PlayerPrefs.GetInt(key));
            }
            finally
            {
                PlayerPrefs.DeleteKey(key);
            }
        }

        [Test]
        public void KeysWithSpecialCharactersAndCaseSensitivity_WorkIndependently()
        {
            string keyLower = TrackKey("a/b:c.d-e_f g");
            string keyUpper = TrackKey("A/B:C.D-E_F G");

            SmartPrefs.Values.Set(keyLower, 11);
            SmartPrefs.Values.Set(keyUpper, 22);

            Assert.AreEqual(11, SmartPrefs.Values.Get<int>(keyLower));
            Assert.AreEqual(22, SmartPrefs.Values.Get<int>(keyUpper));
        }

        [Test]
        public void MissingKey_ReturnsDefaultValue_AndHasKeyIsFalse()
        {
            string key = TrackKey("missing");

            Assert.IsFalse(SmartPrefs.Values.HasKey(key));
            Assert.AreEqual(99, SmartPrefs.Values.Get(key, 99));
            Assert.IsNull(SmartPrefs.Values.Get<PlayerProfile>(key));
        }

        [Test]
        public void Delete_RemovesExistingKey_AndIsSafeWhenMissing()
        {
            string key = TrackKey("delete");

            Assert.DoesNotThrow(() => SmartPrefs.Values.Delete(key));

            SmartPrefs.Values.Set(key, 10);
            Assert.IsTrue(SmartPrefs.Values.HasKey(key));

            SmartPrefs.Values.Delete(key);
            Assert.IsFalse(SmartPrefs.Values.HasKey(key));
            Assert.DoesNotThrow(() => SmartPrefs.Values.Delete(key));
        }

        [Test]
        public void InvalidKeys_ThrowArgumentExceptions()
        {
            Assert.Throws<ArgumentNullException>(() => SmartPrefs.Values.Get<int>(null));
            Assert.Throws<ArgumentNullException>(() => SmartPrefs.Values.Set(null, 1));
            Assert.Throws<ArgumentNullException>(() => SmartPrefs.Values.HasKey(null));
            Assert.Throws<ArgumentNullException>(() => SmartPrefs.Values.Delete(null));

            string[] badKeys = { "", " ", "   ", "\t", "\r\n" };
            foreach (string badKey in badKeys)
            {
                Assert.Throws<ArgumentException>(() => SmartPrefs.Values.Get<int>(badKey));
                Assert.Throws<ArgumentException>(() => SmartPrefs.Values.Set(badKey, 1));
                Assert.Throws<ArgumentException>(() => SmartPrefs.Values.HasKey(badKey));
                Assert.Throws<ArgumentException>(() => SmartPrefs.Values.Delete(badKey));
            }
        }

        [Test]
        public void TypeMismatch_AndBadJson_ThrowExceptions()
        {
            string strKey = TrackKey("bad_type_str");
            SmartPrefs.Values.Set(strKey, "not_an_int");
            Assert.Throws<SmartPrefsTypeException>(() => SmartPrefs.Values.Get<int>(strKey));
            Assert.Throws<SmartPrefsTypeException>(() => SmartPrefs.Values.Get<float>(strKey));
            Assert.Throws<SmartPrefsTypeException>(() => SmartPrefs.Values.Get<bool>(strKey));
            Assert.Throws<SmartPrefsJsonException>(() => SmartPrefs.Values.Get<PlayerProfile>(strKey));

            string intKey = TrackKey("bad_type_int");
            SmartPrefs.Values.Set(intKey, 5);
            Assert.Throws<SmartPrefsTypeException>(() => SmartPrefs.Values.Get<string>(intKey));
            Assert.Throws<SmartPrefsTypeException>(() => SmartPrefs.Values.Get<bool>(intKey));
            Assert.Throws<SmartPrefsTypeException>(() => SmartPrefs.Values.Get<float>(intKey));
            Assert.Throws<SmartPrefsTypeException>(() => SmartPrefs.Values.Get<PlayerProfile>(intKey));

            string floatKey = TrackKey("bad_type_float");
            SmartPrefs.Values.Set(floatKey, 1.25f);
            Assert.Throws<SmartPrefsTypeException>(() => SmartPrefs.Values.Get<int>(floatKey));
            Assert.Throws<SmartPrefsTypeException>(() => SmartPrefs.Values.Get<bool>(floatKey));
            Assert.Throws<SmartPrefsTypeException>(() => SmartPrefs.Values.Get<string>(floatKey));
            Assert.Throws<SmartPrefsTypeException>(() => SmartPrefs.Values.Get<PlayerProfile>(floatKey));

            string emptyJsonKey = TrackKey("empty_json");
            SmartPrefs.Values.Set(emptyJsonKey, "");
            Assert.Throws<SmartPrefsJsonException>(() => SmartPrefs.Values.Get<PlayerProfile>(emptyJsonKey));

            string nullJsonStructKey = TrackKey("null_json_struct");
            SmartPrefs.Values.Set(nullJsonStructKey, "null");
            Assert.Throws<SmartPrefsJsonException>(() => SmartPrefs.Values.Get<PointStruct>(nullJsonStructKey));
        }

        [Test]
        public void FailedSerialization_ThrowsSmartPrefsJsonException_AndPreservesExistingValue()
        {
            string key = TrackKey("self_ref");
            SmartPrefs.Values.Set(key, 777);

            var node = new SelfReferencingNode();
            node.Next = node;

            Assert.Throws<SmartPrefsJsonException>(() => SmartPrefs.Values.Set(key, node));
            Assert.AreEqual(777, SmartPrefs.Values.Get<int>(key));
        }
    }
}
