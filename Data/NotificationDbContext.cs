using Microsoft.EntityFrameworkCore;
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
            modelBuilder.Entity<PaymentNotificationModel>()
                .HasIndex(n => n.TransID)
                .IsUnique(); // Prevent duplicate transactions
        }


    }
}


