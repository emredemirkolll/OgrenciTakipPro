using Microsoft.Extensions.Configuration;
using OgrenciTakip.Business;
using System;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace OgrenciTakip.UI
{
    internal static class Program
    {
        [STAThread]
        static async Task Main()
        {
            ApplicationConfiguration.Initialize();

            var config = new ConfigurationBuilder()
                .SetBasePath(AppDomain.CurrentDomain.BaseDirectory)
                .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
                .Build();

            string connString = config.GetConnectionString("DefaultConnection")
                                ?? "Data Source=OgrenciTakip.db";

            var authService = ServiceFactory.CreateAuthService(connString);
            await authService.EnsureSeedUsersAsync();

            while (true)
            {
                using var loginForm = new FrmLogin(authService);
                if (loginForm.ShowDialog() != DialogResult.OK || loginForm.AuthenticatedUser == null)
                    break;

                using var mainForm = new FrmMain(loginForm.AuthenticatedUser);
                var mainResult = mainForm.ShowDialog();
                if (mainResult != DialogResult.Retry)
                    break;
            }
        }
    }
}