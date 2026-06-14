using Microsoft.EntityFrameworkCore;
using PromoOS.Web.Models;

namespace PromoOS.Web.Infrastructure.Data;

public class TaskDbContext : DbContext
{
    public TaskDbContext(DbContextOptions<TaskDbContext> options) : base(options) { }

    public DbSet<TaskItem> TasksItems => Set<TaskItem>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<TaskItem>(entity =>
        {
            entity.HasKey(e => e.Id);
            
            entity.Property(e => e.Title)
            .IsRequired()
            .HasMaxLength(200);

            entity.Property(e => e.CompletedAt).IsRequired(false);
            
            entity.Property(e => e.XMin)
            .HasColumnName("xmin")
            .HasColumnType("xid")
            .IsConcurrencyToken()
            .ValueGeneratedOnAddOrUpdate();
        });
    }
}
