using System;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ServiceCore.Services
{
    /// <summary>
    /// EF Core DbContext factory for the one validated production database target.
    /// The connection string is immutable for the process lifetime; connection
    /// failure does not trigger discovery or alternate endpoint selection.
    /// </summary>
    public sealed class HelporaDbContextFactory : IDbContextFactory<Data.ServiceCoreDbContext>
    {
        private readonly string _connectionString;

        public HelporaDbContextFactory(string connectionString)
        {
            if (string.IsNullOrWhiteSpace(connectionString))
                throw new InvalidOperationException("A validated production database connection is required.");
            _connectionString = connectionString;
        }

        public Data.ServiceCoreDbContext CreateDbContext()
        {
            var optionsBuilder = new DbContextOptionsBuilder<Data.ServiceCoreDbContext>();
            optionsBuilder.UseSqlServer(_connectionString, sqlOptions =>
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
