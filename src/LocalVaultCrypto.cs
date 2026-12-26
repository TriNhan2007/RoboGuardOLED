using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace RoboGuardOLED
{
    /// <summary>
    /// Local-only authenticated encryption & tamper detection (AES-256-CBC + HMAC-SHA256).
    /// Zero external libraries, zero online server. Protects save files from manual cheating/edits.
    /// </summary>
    public static class LocalVaultCrypto
    {
        private const string EnvelopePrefix = "RGV1:";

        private static byte[] DeriveKey(string purpose)
        {
            string seed = "RoboGuardOLED|" + Environment.MachineName + "|" + Environment.UserName + "|" + purpose;
            using (var sha = SHA256.Create())
            {
                return sha.ComputeHash(Encoding.UTF8.GetBytes(seed));
            }
        }

        public static string EncryptAndSign(string plainJson)
        {
            if (plainJson == null) plainJson = "{}";
            byte[] aesKey = DeriveKey("AES256");
            byte[] hmacKey = DeriveKey("HMAC256");
            byte[] plainBytes = Encoding.UTF8.GetBytes(plainJson);

            byte[] iv;
            byte[] cipherBytes;
            using (var aes = Aes.Create())
            {
                aes.KeySize = 256;
                aes.Mode = CipherMode.CBC;
                aes.Padding = PaddingMode.PKCS7;
                aes.Key = aesKey;
                aes.GenerateIV();
                iv = aes.IV;
                using (var ms = new MemoryStream())
                using (var cs = new CryptoStream(ms, aes.CreateEncryptor(), CryptoStreamMode.Write))
                {
                    cs.Write(plainBytes, 0, plainBytes.Length);
                    cs.FlushFinalBlock();
                    cipherBytes = ms.ToArray();
                }
            }

            byte[] payload = new byte[iv.Length + cipherBytes.Length];
            Buffer.BlockCopy(iv, 0, payload, 0, iv.Length);
            Buffer.BlockCopy(cipherBytes, 0, payload, iv.Length, cipherBytes.Length);

            byte[] tag;
            using (var hmac = new HMACSHA256(hmacKey))
            {
                tag = hmac.ComputeHash(payload);
            }

            byte[] combined = new byte[tag.Length + payload.Length];
            Buffer.BlockCopy(tag, 0, combined, 0, tag.Length);
            Buffer.BlockCopy(payload, 0, combined, tag.Length, payload.Length);
            return EnvelopePrefix + Convert.ToBase64String(combined);
        }

        public static bool TryDecryptAndVerify(string rawText, out string plainJson, out bool wasEncrypted, out bool tamperDetected)
        {
            plainJson = null;
            wasEncrypted = false;
            tamperDetected = false;
            if (string.IsNullOrEmpty(rawText)) return false;

            string trimmed = rawText.TrimStart();
            if (!trimmed.StartsWith(EnvelopePrefix, StringComparison.Ordinal))
            {
                // Backwards-compatible load for legacy plaintext JSON saves
                plainJson = rawText;
                wasEncrypted = false;
                tamperDetected = false;
                return trimmed.StartsWith("{", StringComparison.Ordinal);
            }

            wasEncrypted = true;
            try
            {
                byte[] combined = Convert.FromBase64String(trimmed.Substring(EnvelopePrefix.Length).Trim());
                if (combined.Length < 32 + 16 + 16)
                {
                    tamperDetected = true;
                    return false;
                }

                byte[] storedTag = new byte[32];
                byte[] payload = new byte[combined.Length - 32];
                Buffer.BlockCopy(combined, 0, storedTag, 0, 32);
                Buffer.BlockCopy(combined, 32, payload, 0, payload.Length);

                byte[] hmacKey = DeriveKey("HMAC256");
                byte[] expectedTag;
                using (var hmac = new HMACSHA256(hmacKey))
                {
                    expectedTag = hmac.ComputeHash(payload);
                }

                int diff = 0;
                for (int i = 0; i < 32; i++) diff |= (storedTag[i] ^ expectedTag[i]);
                if (diff != 0)
                {
                    tamperDetected = true;
                    return false;
                }

                byte[] iv = new byte[16];
                byte[] cipherBytes = new byte[payload.Length - 16];
                Buffer.BlockCopy(payload, 0, iv, 0, 16);
                Buffer.BlockCopy(payload, 16, cipherBytes, 0, cipherBytes.Length);

                byte[] aesKey = DeriveKey("AES256");
                using (var aes = Aes.Create())
                {
                    aes.KeySize = 256;
                    aes.Mode = CipherMode.CBC;
                    aes.Padding = PaddingMode.PKCS7;
                    aes.Key = aesKey;
                    aes.IV = iv;
                    using (var ms = new MemoryStream(cipherBytes))
                    using (var cs = new CryptoStream(ms, aes.CreateDecryptor(), CryptoStreamMode.Read))
                    using (var sr = new StreamReader(cs, Encoding.UTF8))
                    {
                        plainJson = sr.ReadToEnd();
                    }
                }
                return true;
            }
            catch
            {
                tamperDetected = true;
                return false;
            }
        }

        public static string ComputeFileSha256(string filePath)
        {
            using (var fs = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            using (var sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(fs);
                var sb = new StringBuilder(hash.Length * 2);
                for (int i = 0; i < hash.Length; i++)
                    sb.Append(hash[i].ToString("x2"));
                return sb.ToString();
            }
        }

        /// <summary>
        /// Saves an encrypted+signed vault atomically (write .tmp -> rotate .bak1/.bak2/.bak3 -> replace main).
        /// </summary>
        public static void SaveVaultWithRotatingBackups(string mainPath, string plainJson)
        {
            if (string.IsNullOrEmpty(mainPath)) return;
            string dir = Path.GetDirectoryName(mainPath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                Directory.CreateDirectory(dir);

            string sealedPayload = EncryptAndSign(plainJson);
            string tmpPath = mainPath + ".tmp";
            File.WriteAllText(tmpPath, sealedPayload, Encoding.UTF8);

            // Only rotate existing main file into .bak1 if it is readable & passes HMAC verification
            if (File.Exists(mainPath))
            {
                try
                {
                    string existingRaw = File.ReadAllText(mainPath, Encoding.UTF8);
                    string existingPlain;
                    bool wasEnc, tampered;
                    if (TryDecryptAndVerify(existingRaw, out existingPlain, out wasEnc, out tampered) && !tampered)
                    {
                        string bak1 = mainPath + ".bak1";
                        string bak2 = mainPath + ".bak2";
                        string bak3 = mainPath + ".bak3";
                        if (File.Exists(bak2)) File.Copy(bak2, bak3, true);
                        if (File.Exists(bak1)) File.Copy(bak1, bak2, true);
                        File.Copy(mainPath, bak1, true);
                    }
                }
                catch { }
            }

            if (File.Exists(mainPath))
                File.Copy(tmpPath, mainPath, true);
            else
                File.Move(tmpPath, mainPath);
            try { if (File.Exists(tmpPath)) File.Delete(tmpPath); } catch { }
        }

        /// <summary>
        /// Loads and verifies mainPath; if missing/corrupted/tampered, automatically falls back through .bak1 -> .bak2 -> .bak3.
        /// </summary>
        public static bool TryLoadVaultWithRotatingBackups(string mainPath, out string plainJson, out string recoveredFrom)
        {
            plainJson = null;
            recoveredFrom = null;
            string[] candidates = new string[]
            {
                mainPath,
                mainPath + ".bak1",
                mainPath + ".bak2",
                mainPath + ".bak3",
                mainPath + ".bak"
            };
            for (int i = 0; i < candidates.Length; i++)
            {
                string cand = candidates[i];
                if (string.IsNullOrEmpty(cand) || !File.Exists(cand)) continue;
                try
                {
                    string raw = File.ReadAllText(cand, Encoding.UTF8);
                    string dec;
                    bool wasEnc, tampered;
                    if (TryDecryptAndVerify(raw, out dec, out wasEnc, out tampered) && !tampered)
                    {
                        plainJson = dec;
                        recoveredFrom = cand;
                        return true;
                    }
                }
                catch { }
            }
            return false;
        }
    }
}
