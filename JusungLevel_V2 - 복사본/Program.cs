using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace JusungLevel_V2
{
    internal static class Program
    {
        private const string UseHistoryApiUrl = "http://211.45.163.175/jusung-level-api/use-history.php";

        private static readonly HttpClient HttpClient = new HttpClient
        {
            Timeout = TimeSpan.FromSeconds(5)
        };

        /// <summary>
        /// Main entry point for the application.
        /// </summary>
        [STAThread]
        static void Main()
        {
            bool createdNew;

            using (Mutex mutex = new Mutex(true, @"Local\JusungLevel_V2.SingleInstance", out createdNew))
            {
                if (!createdNew)
                {
                    return;
                }

                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                SendUseHistoryAsync();
                Application.Run(new FormMain());
            }
        }

        private static void SendUseHistoryAsync()
        {
            Task.Run(async () =>
            {
                try
                {
                    string publicIp = await GetPublicIpAsync().ConfigureAwait(false);
                    if (string.IsNullOrWhiteSpace(publicIp))
                    {
                        return;
                    }

                    using (FormUrlEncodedContent content = new FormUrlEncodedContent(new[]
                    {
                        new KeyValuePair<string, string>("user_ip", publicIp),
                        new KeyValuePair<string, string>("program_version", ApplicationVersion.ApiVersion)
                    }))
                    {
                        await HttpClient.PostAsync(UseHistoryApiUrl, content).ConfigureAwait(false);
                    }
                }
                catch
                {
                    // Usage history is best-effort and must not block application startup.
                }
            });
        }

        private static async Task<string> GetPublicIpAsync()
        {
            string[] services =
            {
                "https://api.ipify.org",
                "https://checkip.amazonaws.com"
            };

            foreach (string serviceUrl in services)
            {
                try
                {
                    string response = await HttpClient.GetStringAsync(serviceUrl).ConfigureAwait(false);
                    string publicIp = response == null ? string.Empty : response.Trim();
                    if (!string.IsNullOrWhiteSpace(publicIp))
                    {
                        return publicIp;
                    }
                }
                catch
                {
                }
            }

            return string.Empty;
        }
    }
}


