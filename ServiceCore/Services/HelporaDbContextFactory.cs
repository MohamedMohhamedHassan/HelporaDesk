using System;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ServiceCore.Services
{
    /// <summary>
    /// EF Core DbContext factory that reads the currently active connection string
    /// from <see cref="DatabaseConnectionRouter"/> at DbContext creation time, not at startup.
    /// This allows the application to transparently switch database endpoints at runtime
    /// without an application restart.
    /// </summary>
    public sealed class HelporaDbContextFactory : IDbContextFactory<Data.ServiceCoreDbContext>
    {
        private readonly DatabaseConnectionRouter _router;

        public HelporaDbContextFactory(DatabaseConnectionRouter router)
        {
            _router = router;
        }

        public Data.ServiceCoreDbContext CreateDbContext()
        {
            var activeConnStr = _router.ActiveConnectionString;

            var optionsBuilder = new DbContextOptionsBuilder<Data.ServiceCoreDbContext>();
            optionsBuilder.UseSqlServer(activeConnStr, sqlOptions =>
            {
                sqlOptions.CommandTimeout(30);
                sqlOptions.EnableRetryOnFailure(
                    maxRetryCount: 3,
                    maxRetryDelay: TimeSpan.FromSeconds(5),
                    errorNumbersToAdd: null);
            });

            return new Data.ServiceCoreDbContext(optionsBuilder.Options);
        }
    }
}
