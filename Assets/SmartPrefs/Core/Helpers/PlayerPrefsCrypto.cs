using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

namespace SmartPrefsLib.Helpers
{
    internal static class PlayerPrefsCrypto
    {
        private const byte FormatVersion = 1;
        private const int IvSize = 16;
        private const int BlockSize = 16;
        private const int MacSize = 32;
        private const int MinPayloadLength = 1 + IvSize + BlockSize + MacSize;

        private static readonly Encoding StrictUtf8 = new UTF8Encoding(false, true);
        private static readonly object KeyLock = new object();

        private static byte[] _encKey;
        private static byte[] _macKey;

        public static string Encrypt(string scopedKey, string plaintext)
        {
            EnsureKeys(out byte[] encKey, out byte[] macKey);

            byte[] plainBytes = StrictUtf8.GetBytes(plaintext);
            byte[] iv;
            byte[] cipherBytes;

            using (var aes = Aes.Create())
            {
                aes.KeySize = 256;
                aes.Mode = CipherMode.CBC;
                aes.Padding = PaddingMode.PKCS7;
                aes.Key = encKey;
                aes.GenerateIV();
                iv = aes.IV;

                using var ms = new MemoryStream();
                using (var cs = new CryptoStream(ms, aes.CreateEncryptor(), CryptoStreamMode.Write))
                {
                    cs.Write(plainBytes, 0, plainBytes.Length);
                    cs.FlushFinalBlock();
                }

                cipherBytes = ms.ToArray();
            }

            byte[] mac = ComputeMac(macKey, FormatVersion, scopedKey, iv, 0, cipherBytes, 0, cipherBytes.Length);

            byte[] payload = new byte[1 + IvSize + cipherBytes.Length + MacSize];
            payload[0] = FormatVersion;
            Buffer.BlockCopy(iv, 0, payload, 1, IvSize);
            Buffer.BlockCopy(cipherBytes, 0, payload, 1 + IvSize, cipherBytes.Length);
            Buffer.BlockCopy(mac, 0, payload, 1 + IvSize + cipherBytes.Length, MacSize);

            return Convert.ToBase64String(payload);
        }

        public static string Decrypt(string scopedKey, string base64Payload)
        {
            if (string.IsNullOrWhiteSpace(base64Payload))
            {
                throw new SmartPrefsSecurityException(
                    scopedKey,
                    $"Encrypted entry for key '{scopedKey}' is empty or missing.");
            }

            byte[] payload;
            try
            {
                payload = Convert.FromBase64String(base64Payload);
            }
            catch (FormatException ex)
            {
                throw new SmartPrefsSecurityException(
                    scopedKey,
                    $"Encrypted entry for key '{scopedKey}' is not valid Base64.",
                    ex);
            }

            if (payload.Length < MinPayloadLength || payload[0] != FormatVersion)
            {
                throw new SmartPrefsSecurityException(
                    scopedKey,
                    $"Encrypted entry for key '{scopedKey}' has an invalid header or length.");
            }

            int cipherOffset = 1 + IvSize;
            int cipherLength = payload.Length - cipherOffset - MacSize;
            if (cipherLength <= 0 || cipherLength % BlockSize != 0)
            {
                throw new SmartPrefsSecurityException(
                    scopedKey,
                    $"Encrypted entry for key '{scopedKey}' has an invalid ciphertext size.");
            }

            EnsureKeys(out byte[] encKey, out byte[] macKey);

            int macOffset = cipherOffset + cipherLength;
            byte[] expectedMac = ComputeMac(macKey, payload[0], scopedKey, payload, 1, payload, cipherOffset, cipherLength);

            if (!ConstantTimeEquals(expectedMac, payload, macOffset, MacSize))
            {
                throw new SmartPrefsSecurityException(
                    scopedKey,
                    $"Integrity check failed for key '{scopedKey}'. The stored data may have been modified or moved.");
            }

            byte[] iv = new byte[IvSize];
            Buffer.BlockCopy(payload, 1, iv, 0, IvSize);

            try
            {
                using var aes = Aes.Create();
                aes.KeySize = 256;
                aes.Mode = CipherMode.CBC;
                aes.Padding = PaddingMode.PKCS7;
                aes.Key = encKey;
                aes.IV = iv;

                using var ms = new MemoryStream(payload, cipherOffset, cipherLength);
                using var cs = new CryptoStream(ms, aes.CreateDecryptor(), CryptoStreamMode.Read);
                using var outStream = new MemoryStream();
                cs.CopyTo(outStream);

                return StrictUtf8.GetString(outStream.ToArray());
            }
            catch (Exception ex) when (ex is CryptographicException || ex is DecoderFallbackException)
            {
                throw new SmartPrefsSecurityException(
                    scopedKey,
                    $"Failed to decrypt entry for key '{scopedKey}'.",
                    ex);
            }
        }

        private static void EnsureKeys(out byte[] encKey, out byte[] macKey)
        {
            if (_encKey != null && _macKey != null)
            {
                encKey = _encKey;
                macKey = _macKey;
                return;
            }

            lock (KeyLock)
            {
                if (_encKey == null || _macKey == null)
                {
                    string identity = $"{Application.companyName}\n{Application.productName}\nSmartPrefsLib.Secure.v1";
                    using var sha = SHA256.Create();
                    _encKey = sha.ComputeHash(StrictUtf8.GetBytes("enc:" + identity));
                    _macKey = sha.ComputeHash(StrictUtf8.GetBytes("mac:" + identity));
                }

                encKey = _encKey;
                macKey = _macKey;
            }
        }

        private static byte[] ComputeMac(
            byte[] macKey,
            byte version,
            string scopedKey,
            byte[] ivBuffer,
            int ivOffset,
            byte[] cipherBuffer,
            int cipherOffset,
            int cipherLength)
        {
            byte[] keyBytes = StrictUtf8.GetBytes(scopedKey);
            byte[] keyLenBytes = BitConverter.GetBytes(keyBytes.Length);
            if (!BitConverter.IsLittleEndian)
            {
                Array.Reverse(keyLenBytes);
            }

            using var hmac = new HMACSHA256(macKey);
            byte[] versionArr = { version };
            hmac.TransformBlock(versionArr, 0, 1, null, 0);
            hmac.TransformBlock(keyLenBytes, 0, keyLenBytes.Length, null, 0);
            hmac.TransformBlock(keyBytes, 0, keyBytes.Length, null, 0);
            hmac.TransformBlock(ivBuffer, ivOffset, IvSize, null, 0);
            hmac.TransformFinalBlock(cipherBuffer, cipherOffset, cipherLength);
            return hmac.Hash;
        }

        private static bool ConstantTimeEquals(byte[] expected, byte[] actual, int actualOffset, int length)
        {
            if (expected.Length != length || actual.Length - actualOffset < length)
            {
                return false;
            }

            int diff = 0;
            for (int i = 0; i < length; i++)
            {
                diff |= expected[i] ^ actual[actualOffset + i];
            }

            return diff == 0;
        }
    }
}
