using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Web;

namespace projeson.Models.Helpers
{
    public class SecurityHelper
    {
        /// <summary>
        /// Verilen düz metin şifreyi, SHA‐256 kullanarak hash’ler.
        /// </summary>
        public static string ComputeSha256Hash(string plainText)
        {
            if (string.IsNullOrEmpty(plainText))
                return null;

            using (var sha256 = SHA256.Create())
            {
                var bytes = Encoding.UTF8.GetBytes(plainText);
                var hashBytes = sha256.ComputeHash(bytes);
                return Convert.ToBase64String(hashBytes);
            }
        }

        /// <summary>
        /// Kullanıcının girdiği düz metin şifreyi alır, hash’ler ve veritabanında saklanan
        /// hash’le eşleşip eşleşmediğini kontrol eder.
        /// </summary>
        public static bool VerifySha256Hash(string enteredPassword, string storedHash)
        {
            if (string.IsNullOrEmpty(enteredPassword) || string.IsNullOrEmpty(storedHash))
                return false;

            // Girilen şifreyi hash’le
            var enteredHash = ComputeSha256Hash(enteredPassword);
            // Base64 string olarak karşılaştır
            return string.Equals(enteredHash, storedHash, StringComparison.Ordinal);
        }
    }
}