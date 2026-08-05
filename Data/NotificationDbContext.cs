using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion; // Required for Enum-to-String conversions
using NCBA.API.Models;

namespace NCBA.API.Data
{
    public class NotificationDbContext : DbContext
    {
        public NotificationDbContext(DbContextOptions<NotificationDbContext> options) : base(options)
        {
        }

        public DbSet<PaymentNotificationModel> PaymentNotifications { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // 1. : Enforces database-level idempotency to block duplicate transaction entries
            modelBuilder.Entity<PaymentNotificationModel>()
                .HasIndex(n => n.TransID)
                .IsUnique();

            // 2. : Converts BcSyncStatus enum to raw text strings inside PostgreSQL
            // modelBuilder.Entity<PaymentNotificationModel>()
            //     .Property(n => n.BcSyncStatus)
            //     .HasConversion<string>(); // Automatically maps "Pending", "Success", etc. to text columns
        }
    }
}
