using Microsoft.Extensions.Configuration;
using OgrenciTakip.Business;
using System;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace OgrenciTakip.UI
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            ApplicationConfiguration.Initialize();

            var config = new ConfigurationBuilder()
                .SetBasePath(AppDomain.CurrentDomain.BaseDirectory)
                .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
                .Build();

            string connString = config.GetConnectionString("DefaultConnection")
                                ?? "Data Source=OgrenciTakip.db";
            string geminiApiKey = config["Gemini:ApiKey"] ?? string.Empty;

            var authService = ServiceFactory.CreateAuthService(connString);

            // Ana UI thread'inin STA modunu korumak için seed işlemini arka planda tamamla
            Task.Run(() => authService.EnsureSeedUsersAsync()).GetAwaiter().GetResult();

            while (true)
            {
                using var loginForm = new FrmLogin(authService);
                if (loginForm.ShowDialog() != DialogResult.OK || loginForm.AuthenticatedUser == null)
                    break;

                using var mainForm = new FrmMain(loginForm.AuthenticatedUser, connString, geminiApiKey);
                var mainResult = mainForm.ShowDialog();
                if (mainResult != DialogResult.Retry)
                    break;
            }
        }
    }
}