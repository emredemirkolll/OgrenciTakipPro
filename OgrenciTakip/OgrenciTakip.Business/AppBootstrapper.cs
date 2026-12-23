using Microsoft.EntityFrameworkCore;
using OgrenciTakip.Business.Services;
using OgrenciTakip.Data;

namespace OgrenciTakip.Business;

public static class AppBootstrapper
{
    public static AppServices Initialize()
    {
        string folder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "OgrenciTakip");
        Directory.CreateDirectory(folder);
        string dbPath = Path.Combine(folder, "ogrencitakip.db");

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite($"Data Source={dbPath}")
            .Options;

        var db = new AppDbContext(options);
        db.Database.Migrate();

        var auth = new AuthService(db);
        DemoData.Seed(db, auth);

        return new AppServices(
            auth,
            new UserService(db),
            new CatalogService(db),
            new StudyService(db),
            new StudentService(db),
            new GeminiQuizService(db),
            new DashboardService(db),
            new ExamService(db),
            new PlannerService(db));
    }
}
