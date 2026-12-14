using Microsoft.EntityFrameworkCore;
using OrderManagement.Domain.Entities;

namespace OrderManagement.Infrastructure.Persistence
{
    public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
    {
        public DbSet<WorkOrder> WorkOrders => Set<WorkOrder>();
        public DbSet<Technician> Technicians => Set<Technician>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<WorkOrder>(entity =>
            {
                entity.ToTable("WorkOrders");
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Title).IsRequired().HasMaxLength(200).IsRequired();
                entity.Property(e => e.Description).HasMaxLength(1000);
                entity.Property(e => e.Status).HasConversion<string>().HasMaxLength(32);
                entity.Property(e => e.Priority).HasConversion<string>().HasMaxLength(32);
                entity.Property(e => e.AssignedTo).HasMaxLength(100);
                entity.HasIndex(e => e.Status);
                entity.HasIndex(e => e.CreatedAt);
                entity.HasOne<Technician>()
                    .WithMany()
                    .HasForeignKey(x => x.TechnicianId)
                    .OnDelete(DeleteBehavior.SetNull);
                entity.HasIndex(x => x.TechnicianId);
            });

            modelBuilder.Entity<Technician>(entity =>
            {
                entity.ToTable("Technicians");
                entity.HasKey(e => e.Id);
                entity.Property(e => e.FullName).IsRequired().HasMaxLength(100);
                entity.OwnsOne(e => e.Email, email =>
                {
                    email.Property(value => value.Value)
                        .HasColumnName("Email")
                        .IsRequired()
                        .HasMaxLength(100);
                    email.HasIndex(value => value.Value).IsUnique();
                });
                entity.Navigation(e => e.Email).IsRequired();
                entity.Property(e => e.Specialty).HasMaxLength(100);
                entity.Property(e => e.Status).HasConversion<string>().HasMaxLength(32);
                entity.HasIndex(e => e.Status);
                entity.HasIndex(e => e.CreatedAt);
            });
        }
    }
}
