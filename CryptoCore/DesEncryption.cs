using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace CryptoCore
{
    public class DesEncryption
    {
        
        private static byte[] GetDesKey(string password)
        {
            if (string.IsNullOrEmpty(password))
                return Encoding.UTF8.GetBytes("12345678"); 

            
            using (var sha1 = SHA1.Create())
            {
                byte[] hashBytes = sha1.ComputeHash(Encoding.UTF8.GetBytes(password));
                byte[] desKey = new byte[8];
                Array.Copy(hashBytes, desKey, 8);
                return desKey;
            }
        }

       
        public static byte[] Encrypt(string plainText, string password)
        {
            byte[] key = GetDesKey(password);
            byte[] plainBytes = Encoding.UTF8.GetBytes(plainText);

            using (var des = DES.Create())
            {
                des.Key = key;
                des.Mode = CipherMode.CBC;
                des.Padding = PaddingMode.PKCS7;
                des.GenerateIV();

                byte[] iv = des.IV;

                using (var ms = new MemoryStream())
                {
                    
                    ms.Write(iv, 0, iv.Length);

                    using (var encryptor = des.CreateEncryptor())
                    using (var cs = new CryptoStream(ms, encryptor, CryptoStreamMode.Write))
                    {
                        cs.Write(plainBytes, 0, plainBytes.Length);
                        cs.FlushFinalBlock();
                    }
                    return ms.ToArray();
                }
            }
        }

       
        public static string Decrypt(byte[] encryptedDataWithIV, string password)
        {
            if (encryptedDataWithIV == null || encryptedDataWithIV.Length < 9)
                throw new ArgumentException("Geçersiz şifreli veri.");

            byte[] key = GetDesKey(password);
            byte[] iv = new byte[8];

            
            Array.Copy(encryptedDataWithIV, 0, iv, 0, 8);

            using (var des = DES.Create())
            {
                des.Key = key;
                des.IV = iv;
                des.Mode = CipherMode.CBC;
                des.Padding = PaddingMode.PKCS7;

                using (var ms = new MemoryStream(encryptedDataWithIV, 8, encryptedDataWithIV.Length - 8))
                using (var decryptor = des.CreateDecryptor())
                using (var cs = new CryptoStream(ms, decryptor, CryptoStreamMode.Read))
                using (var reader = new StreamReader(cs, Encoding.UTF8))
                {
                    return reader.ReadToEnd();
                }
            }
        }

        

        
        public static string EncryptToText(string plainText, string password)
        {
            byte[] encryptedBytes = Encrypt(plainText, password);
            return Convert.ToBase64String(encryptedBytes);
        }

        
        public static string DecryptFromText(string base64EncryptedText, string password)
        {
            if (string.IsNullOrEmpty(base64EncryptedText)) return "";
            try
            {
                byte[] bytes = Convert.FromBase64String(base64EncryptedText);
                return Decrypt(bytes, password);
            }
            catch
            {
                return "Şifre Çözülemedi";
            }
        }
    }
}