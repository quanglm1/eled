using eStream.Common.CommonClass;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Web;

namespace eStream.Common
{
    public class RSAUtils
    {
        static public string Encrypt(string s)
        {
            //try
            //{
            //    byte[] encryptedData;
            //    using (RSACryptoServiceProvider rsa = new RSACryptoServiceProvider(1024))
            //    {
            //        var data = Encoding.UTF8.GetBytes(s);
            //        rsa.FromXmlString(GlobalConstant.RSA_PUBLIC_KEY);
            //        encryptedData = rsa.Encrypt(data, true);
            //        return Convert.ToBase64String(encryptedData);
            //    }
            //}
            //catch
            //{
            //    return string.Empty;
            //}
            return string.Empty;
        }

        public static string Decrypt(string s)
        {
            //if (string.IsNullOrWhiteSpace(s))
            //{
            //    return string.Empty;
            //}
            //try
            //{
            //    string decryptedData = string.Empty;
            //    var data = Encoding.UTF8.GetBytes(s);
            //    var resultBytes = Convert.FromBase64String(s);
            //    using (RSACryptoServiceProvider rsa = new RSACryptoServiceProvider(1024))
            //    {
            //        rsa.FromXmlString(GlobalConstant.RSA_PRIVATE_KEY);
            //        var decryptedBytes = rsa.Decrypt(resultBytes, true);
            //        decryptedData = Encoding.UTF8.GetString(decryptedBytes);
            //    }
            //    return decryptedData;
            //}
            //catch
            //{
            //    return string.Empty;
            //}
            return string.Empty;
        }
    }
}