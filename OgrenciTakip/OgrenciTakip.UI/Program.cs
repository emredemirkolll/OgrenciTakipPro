using OgrenciTakip.Business;

namespace OgrenciTakip.UI;

static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();

        // Beklenmeyen hatalarda uygulama kontrolsüz kapanmasın.
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (s, e) =>
            MessageBox.Show("Beklenmeyen bir hata oluştu:\n" + e.Exception.Message, "Hata",
                MessageBoxButtons.OK, MessageBoxIcon.Error);

        AppServices services;
        try
        {
            services = AppBootstrapper.Initialize();
        }
        catch (Exception ex)
        {
            MessageBox.Show("Veritabanı başlatılamadı:\n" + ex.Message, "Hata",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }

        // Çıkış yapınca giriş ekranına dönülür. Giriş ekranı kapatılırsa uygulama biter.
        while (true)
        {
            using var login = new FrmLogin(services.Auth);
            if (login.ShowDialog() != DialogResult.OK || login.Session is null)
                break;

            using var main = new FrmMain(login.Session, services);
            Application.Run(main);

            if (!main.LoggedOut)
                break;
        }
    }
}
