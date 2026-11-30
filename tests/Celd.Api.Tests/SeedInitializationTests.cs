using Celd.Api.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Celd.Api.Tests;

public sealed class SeedInitializationTests
{
    [Fact]
    public async Task DR02_Fresh_database_refuses_missing_required_student_passwords()
    {
        var path = Path.Combine(Path.GetTempPath(), $"celd-seed-{Guid.NewGuid():N}.db");
        try
        {
            using var services = new ServiceCollection()
                .AddDbContext<CeldDbContext>(options => options.UseSqlite($"Data Source={path};Pooling=False"))
                .BuildServiceProvider();
            var emptyConfig = new ConfigurationBuilder().Build();
            var error = await Assert.ThrowsAsync<InvalidOperationException>(
                () => DbInitializer.InitializeAsync(services, emptyConfig));
            Assert.Contains("Student1", error.Message);
            Assert.Contains("required seed password", error.Message);
        }
        finally
        {
            // These files contain only disposable test data; do not print contents.
            foreach (var suffix in new[] { "", "-wal", "-shm" })
            {
                var filename = path + suffix;
                if (File.Exists(filename)) File.Delete(filename);
            }
        }
    }
}
