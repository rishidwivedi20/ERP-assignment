using Microsoft.EntityFrameworkCore;
using ItemProcessing.Models;

namespace ItemProcessing.Data
{
    /// <summary>
    /// Application database context with self-referencing Item entity configuration.
    /// </summary>
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        public DbSet<Item> Items => Set<Item>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<Item>(entity =>
            {
                // Self-referencing relationship: Parent → Children
                entity.HasOne(i => i.ParentItem)
                      .WithMany(i => i.ChildItems)
                      .HasForeignKey(i => i.ParentItemId)
                      .OnDelete(DeleteBehavior.Restrict) // Prevent cascading delete of tree
                      .IsRequired(false);

                // Indexes for performance
                entity.HasIndex(i => i.ParentItemId);
                entity.HasIndex(i => i.IsProcessed);

                // Precision for weight column
                entity.Property(i => i.Weight)
                      .HasColumnType("decimal(18,4)");

                // CreatedAt is set via C# default in the model (DateTime.UtcNow)
            });
        }
    }
}
