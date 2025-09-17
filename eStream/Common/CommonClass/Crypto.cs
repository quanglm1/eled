using System;
using System.Security.Cryptography;
using System.IO;
using System.Text;

namespace eStream.Common.CommonClass
{
    public class Crypto
    {
        public static string EncryptString(string plainInput)
        {
            byte[] iv = new byte[16];
            byte[] array;
            using (Aes aes = Aes.Create())
            {
                aes.Key = Encoding.UTF8.GetBytes(GlobalConstant.SECRET);
                aes.IV = iv;
                ICryptoTransform encryptor = aes.CreateEncryptor(aes.Key, aes.IV);
                using (MemoryStream memoryStream = new MemoryStream())
                {
                    using (CryptoStream cryptoStream = new CryptoStream(memoryStream, encryptor, CryptoStreamMode.Write))
                    {
                        using (StreamWriter streamWriter = new StreamWriter(cryptoStream))
                        {
                            streamWriter.Write(plainInput);
                        }

                        array = memoryStream.ToArray();
                    }
                }
            }

            return Convert.ToBase64String(array);
        }

        public static string DecryptString(string cipherText)
        {
            byte[] iv = new byte[16];
            byte[] buffer = Convert.FromBase64String(cipherText);
            using (Aes aes = Aes.Create())
            {
                aes.Key = Encoding.UTF8.GetBytes(GlobalConstant.SECRET);
                aes.IV = iv;
                ICryptoTransform decryptor = aes.CreateDecryptor(aes.Key, aes.IV);
                using (MemoryStream memoryStream = new MemoryStream(buffer))
                {
                    using (CryptoStream cryptoStream = new CryptoStream(memoryStream, decryptor, CryptoStreamMode.Read))
                    {
                        using (StreamReader streamReader = new StreamReader(cryptoStream))
                        {
                            return streamReader.ReadToEnd();
                        }
                    }
                }
            }
        }

        private static string GetMessage(string rawText, string secret)
        {
            var lenSecret = secret.Length;
            var lenRaw = rawText.Length;
            StringBuilder builder = new StringBuilder(secret.Substring(0, lenSecret / 2));
            for (int i = 0; i < lenRaw || i < lenSecret; i++)
            {
                if (i < lenRaw)
                {
                    builder.Append(rawText[i].ToString());
                }

                if (i < lenSecret)
                {
                    builder.Append(secret[i].ToString());
                }
            }
            builder.Append(secret.Substring(lenSecret / 2));
            return builder.ToString();
        }

        public static string ComputeSha256Hash(string rawText, string secret)
        {
           // Create a SHA256   
           using (SHA256 sha256Hash = SHA256.Create())
           {
               // ComputeHash - returns byte array  
               byte[] bytes = sha256Hash.ComputeHash(Encoding.UTF8.GetBytes(GetMessage(rawText, secret)));

               // Convert byte array to a string   
               StringBuilder builder = new StringBuilder();
               for (int i = 0; i < bytes.Length; i++)
               {
                   builder.Append(bytes[i].ToString("x2"));
               }
               return builder.ToString().ToUpper();
           }
        }


        public static string ComputeSha1Hash(string rawText, string secret)
        {
           // Create a SHA256   
           using (var sha1 = SHA1.Create())
           {
               // ComputeHash - returns byte array  
               byte[] bytes = sha1.ComputeHash(Encoding.UTF8.GetBytes(secret + rawText));

               // Convert byte array to a string   
               StringBuilder builder = new StringBuilder();
               for (int i = 0; i < bytes.Length; i++)
               {
                   builder.Append(bytes[i].ToString("x2"));
               }
               return builder.ToString().ToUpper();
           }
        }
    }
}