using Microsoft.EntityFrameworkCore;
using ServiceCore.Models;

namespace ServiceCore.Data
{
    public class VacanciesDbContext : DbContext
    {
        public VacanciesDbContext(DbContextOptions<VacanciesDbContext> options) : base(options)
        {
        }

        public DbSet<OpenVacancy> OpenVacancies { get; set; } = null!;
        public DbSet<VacancyApplication> VacancyApplications { get; set; } = null!;

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Ignore<User>();
            modelBuilder.Ignore<Location>();

            modelBuilder.Entity<OpenVacancy>()
                .Ignore(v => v.Location)
                .Ignore(v => v.CreatedBy);

            modelBuilder.Entity<VacancyApplication>()
                .HasOne(a => a.OpenVacancy)
                .WithMany(v => v.Applications)
                .HasForeignKey(a => a.OpenVacancyId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
