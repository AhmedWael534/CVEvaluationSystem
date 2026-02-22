using Microsoft.EntityFrameworkCore;

namespace CvEvaluationSystem
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        public DbSet<EvaluationRule> EvaluationRules { get; set; }
        public DbSet<UserSubmission> UserSubmissions { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            // Enable Vector Extension
            modelBuilder.HasPostgresExtension("vector");
        }
    }
}