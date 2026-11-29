using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;
using System.IO;

namespace HUIT_RoMan.Infrastructure.Persistence
{
    /// <summary>
    /// Factory tạo ApplicationDbContext tại thời điểm thiết kế (Design-time: dotnet ef migrations, CI script gen...).
    /// Giúp công cụ EF Core khởi tạo được DbContext mà không phụ thuộc vào Web Host hay yêu cầu file .env môi trường chạy thật.
    /// </summary>
    public class ApplicationDbContextFactory : IDesignTimeDbContextFactory<ApplicationDbContext>
    {
        public ApplicationDbContext CreateDbContext(string[] args)
        {
            var optionsBuilder = new DbContextOptionsBuilder<ApplicationDbContext>();

            var basePath = Directory.GetCurrentDirectory();
            var apiPath = Path.Combine(basePath, "..", "API");
            if (!Directory.Exists(apiPath))
            {
                apiPath = Path.Combine(basePath, "src", "API");
            }
            if (!Directory.Exists(apiPath))
            {
                apiPath = basePath;
            }

            var configuration = new ConfigurationBuilder()
                .SetBasePath(Directory.Exists(apiPath) ? apiPath : basePath)
                .AddJsonFile("appsettings.json", optional: true)
                .AddJsonFile("appsettings.Development.json", optional: true)
                .AddEnvironmentVariables()
                .Build();

            var connectionString = configuration.GetConnectionString("DefaultConnection");
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                // Chuỗi kết nối dự phòng cho design-time (sinh mã DDL/SQL migrations mà không cần DB thật)
                connectionString = "Host=localhost;Port=5432;Database=LibraryDb;Username=postgres;Password=postgres";
            }

            optionsBuilder.UseNpgsql(connectionString);

            return new ApplicationDbContext(optionsBuilder.Options);
        }
    }
}
