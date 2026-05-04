using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Web;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Security.Cryptography;
using System.Reflection;

namespace KeyAuth
{
    [Obfuscation(Feature = "renaming", Exclude = true, ApplyToMembers = true)]
    public class api
    {
        public string name, ownerid, version, path, seed;
        public response_class response = new response_class();
        
        /// <summary>
        /// Set up your application credentials in order to use keyauth
        /// </summary>
        /// <param name="name">Application Name</param>
        /// <param name="ownerid">Your OwnerID, found in your account settings.</param>
        /// <param name="version">Application Version, if version doesnt match it will open the download link you set up in your application settings and close the app, if empty the app will close</param>
        public api(string name, string ownerid, string version, string path = null)
        {
            if (ownerid.Length != 10)
            {
                error("Application not setup correctly. OwnerID length must be 10.");
                Environment.Exit(1);
            }

            this.name = name;
            this.ownerid = ownerid;
            this.version = version;
            this.path = path;
        }

        #region structures
        [DataContract]
        private class response_structure
        {
            [DataMember(Name = "success")]
            public bool success { get; set; }

            [DataMember(Name = "newSession")]
            public bool newSession { get; set; }

            [DataMember(Name = "sessionid")]
            public string sessionid { get; set; }

            [DataMember(Name = "contents")]
            public string contents { get; set; }

            [DataMember(Name = "response")]
            public string response { get; set; }

            [DataMember(Name = "message")]
            public string message { get; set; }

            [DataMember(Name = "ownerid")]
            public string ownerid { get; set; }

            [DataMember(Name = "download")]
            public string download { get; set; }

            [DataMember(Name = "info", IsRequired = false, EmitDefaultValue = false)]
            public user_data_structure info { get; set; }

            [DataMember(Name = "appinfo", IsRequired = false, EmitDefaultValue = false)]
            public app_data_structure appinfo { get; set; }

            [DataMember(Name = "messages")]
            public List<msg> messages { get; set; }

            [DataMember(Name = "users")]
            public List<users> users { get; set; }

            [DataMember(Name = "2fa", IsRequired = false, EmitDefaultValue = false)]
            public TwoFactorData twoFactor { get; set; }
        }

        [DataContract]
        public class msg
        {
            [DataMember(Name = "message")]
            public string message { get; set; }
            [DataMember(Name = "author")]
            public string author { get; set; }
            [DataMember(Name = "timestamp")]
            public string timestamp { get; set; }
        }

        [DataContract]
        public class users
        {
            [DataMember(Name = "credits")]
            public string credits { get; set; }
            [DataMember(Name = "lastlogin")]
            public string lastlogin { get; set; }
            [DataMember(Name = "subscription")]
            public subscription subscription { get; set; }
        }

        [DataContract]
        public class subscription
        {
            [DataMember(Name = "subscription")]
            public string subscription_name { get; set; }
            [DataMember(Name = "key")]
            public string key { get; set; }
            [DataMember(Name = "expiry")]
            public string expiry { get; set; }
        }

        [DataContract]
        public class user_data_structure
        {
            [DataMember(Name = "username")]
            public string username { get; set; }

            [DataMember(Name = "ip")]
            public string ip { get; set; }

            [DataMember(Name = "hwid")]
            public string hwid { get; set; }

            [DataMember(Name = "createdate")]
            public string createdate { get; set; }

            [DataMember(Name = "lastlogin")]
            public string lastlogin { get; set; }

            [DataMember(Name = "subscriptions")]
            public List<subscription_data> subscriptions { get; set; }
        }

        [DataContract]
        public class subscription_data
        {
            [DataMember(Name = "subscription")]
            public string subscription { get; set; }

            [DataMember(Name = "key")]
            public string key { get; set; }

            [DataMember(Name = "expiry")]
            public string expiry { get; set; }
        }

        [DataContract]
        public class app_data_structure
        {
            [DataMember(Name = "numUsers")]
            public string numUsers { get; set; }

            [DataMember(Name = "numOnlineUsers")]
            public string numOnlineUsers { get; set; }

            [DataMember(Name = "numKeys")]
            public string numKeys { get; set; }

            [DataMember(Name = "version")]
            public string version { get; set; }

            [DataMember(Name = "customerPanelLink")]
            public string customerPanelLink { get; set; }

            [DataMember(Name = "downloadLink")]
            public string downloadLink { get; set; }
        }

        [DataContract]
        public class TwoFactorData
        {
            [DataMember(Name = "qr")]
            public string qr { get; set; }

            [DataMember(Name = "secret")]
            public string secret { get; set; }
        }

        public class response_class
        {
            public bool success { get; set; }
            public string message { get; set; }
        }
        #endregion

        #region enums
        public enum token_type
        {
            /// <summary>
            /// Access token for accessing user data
            /// </summary>
            ACCESS,
            /// <summary>
            /// Refresh token for refreshing access tokens
            /// </summary>
            REFRESH
        }
        #endregion

        #region vars
        private string sessionid;
        bool initzalized;
        #endregion

        #region encryption
        public static string checksum(string filename)
        {
            string result;
            using (MD5 md = MD5.Create())
            {
                using (FileStream fileStream = File.OpenRead(filename))
                {
                    byte[] value = md.ComputeHash(fileStream);
                    result = BitConverter.ToString(value).Replace("-", "").ToLowerInvariant();
                }
            }
            return result;
        }

        private static string GenerateIV()
        {
            var r = new StringBuilder(16);
            var random = new Random();
            while (r.Length < 16)
            {
                char c = (char)random.Next(32, 127);
                if (char.IsLetterOrDigit(c))
                    r.Append(c);
            }
            return r.ToString();
        }

        static string IV = GenerateIV();

        static string SHA256(string r)
        {
            return BitConverter.ToString(new SHA256Managed().ComputeHash(Encoding.ASCII.GetBytes(r))).Replace("-", "").ToLower();
        }

        static string Encrypt(string plain_text, string key)
        {
            byte[] iv = new byte[16];
            byte[] array;

            using (Aes aes = Aes.Create())
            {
                aes.Key = Encoding.UTF8.GetBytes(key);
                aes.IV = iv;

                ICryptoTransform encryptor = aes.CreateEncryptor(aes.Key, aes.IV);

                using (MemoryStream memoryStream = new MemoryStream())
                {
                    using (CryptoStream cryptoStream = new CryptoStream((Stream)memoryStream, encryptor, CryptoStreamMode.Write))
                    {
                        using (StreamWriter streamWriter = new StreamWriter((Stream)cryptoStream))
                        {
                            streamWriter.Write(plain_text);
                        }

                        array = memoryStream.ToArray();
                    }
                }
            }

            return Convert.ToBase64String(array);
        }

        static string Decrypt(string cipher_text, string key)
        {
            byte[] iv = new byte[16];
            byte[] buffer = Convert.FromBase64String(cipher_text);

            using (Aes aes = Aes.Create())
            {
                aes.Key = Encoding.UTF8.GetBytes(key);
                aes.IV = iv;
                ICryptoTransform decryptor = aes.CreateDecryptor(aes.Key, aes.IV);

                using (MemoryStream memoryStream = new MemoryStream(buffer))
                {
                    using (CryptoStream cryptoStream = new CryptoStream((Stream)memoryStream, decryptor, CryptoStreamMode.Read))
                    {
                        using (StreamReader streamReader = new StreamReader((Stream)cryptoStream))
                        {
                            return streamReader.ReadToEnd();
                        }
                    }
                }
            }
            return null;
        }
        #endregion

        #region core
        public async Task init()
        {
            var values_to_upload = new NameValueCollection
            {
                ["type"] = "init",
                ["ver"] = version,
                ["hash"] = checksum(Process.GetCurrentProcess().MainModule.FileName),
                ["name"] = name,
                ["ownerid"] = ownerid
            };

            var response = await req(values_to_upload);

            if (response.success)
            {
                sessionid = response.sessionid;
                initzalized = true;
            }
            else
            {
                error(response.message);
                Environment.Exit(1);
            }
        }

        public async Task<bool> login(string username, string password)
        {
            CheckInit();

            var values_to_upload = new NameValueCollection
            {
                ["type"] = "login",
                ["username"] = username,
                ["pass"] = password,
                ["hwid"] = WindowsIdentity.GetCurrent().User.Value,
                ["sessionid"] = sessionid,
                ["name"] = name,
                ["ownerid"] = ownerid
            };

            var response = await req(values_to_upload);

            this.response.success = response.success;
            this.response.message = response.message;

            return response.success;
        }

        private void CheckInit()
        {
            if (!initzalized)
                error("Please initzalize first");
        }

        private void error(string message)
        {
            MessageBox.Show(message, "KeyAuth Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }

        private async Task<response_structure> req(NameValueCollection post_data)
        {
            using (HttpClient client = new HttpClient())
            {
                try
                {
                    var content = new FormUrlEncodedContent(post_data.AllKeys.Select(key => new KeyValuePair<string, string>(key, post_data[key])));
                    var response = await client.PostAsync("https://keyauth.win/api/1.2/", content);
                    
                    if (response.IsSuccessStatusCode)
                    {
                        var json = await response.Content.ReadAsStringAsync();
                        var serializer = new DataContractJsonSerializer(typeof(response_structure));
                        using (var stream = new MemoryStream(Encoding.UTF8.GetBytes(json)))
                        {
                            return (response_structure)serializer.ReadObject(stream);
                        }
                    }
                    else
                    {
                        return new response_structure { success = false, message = "HTTP Error: " + response.StatusCode };
                    }
                }
                catch (Exception ex)
                {
                    return new response_structure { success = false, message = ex.Message };
                }
            }
        }
        #endregion
    }
}
