using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace OgrenciTakip.Data;

// Sadece geliştirme sırasında, migration üretirken kullanılır.
public class AppDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite("Data Source=ogrencitakip.db")
            .Options;
        return new AppDbContext(options);
    }
}
