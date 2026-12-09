using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ServiceDesk.Core.Entities;
using ServiceDesk.Infrastructure.Identity;

namespace ServiceDesk.Infrastructure.Data.Configurations
{
    /// <summary>
    /// Fluent API configuration for the Ticket table,index
    /// </summary>
    public class TicketConfiguration : IEntityTypeConfiguration<Ticket>
    {
        public void Configure(EntityTypeBuilder<Ticket> builder)
        {
            builder.Property(t => t.TicketNumber).HasMaxLength(20).IsRequired();
            builder.HasIndex(t => t.TicketNumber).IsUnique();

            builder.Property(t => t.Title).HasMaxLength(200).IsRequired();
            builder.Property(t => t.Description).IsRequired();

            // Maps byte[] to SQL Server 'rowversion' for optimistic concurrency checks
            builder.Property(t => t.RowVersion).IsRowVersion();

            // Indexes for the most common agent queue filters and sorting
            builder.HasIndex(t => t.Status);
            builder.HasIndex(t => t.Priority);
            builder.HasIndex(t => t.AssignedToId);
            builder.HasIndex(t => t.CreatedAt);

            // Restrict delete so removing a category cannot orphan or wipe existing tickets
            builder.HasOne(t => t.Category)
                .WithMany(c => c.Tickets)
                .HasForeignKey(t => t.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);

            // Restrict delete on both user FKs to avoid SQL Server's "multiple cascade paths" error
            builder.HasOne<ApplicationUser>()
                .WithMany()
                .HasForeignKey(t => t.CreatedById)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne<ApplicationUser>()
                .WithMany()
                .HasForeignKey(t => t.AssignedToId)
                .IsRequired(false)
                .OnDelete(DeleteBehavior.Restrict);
        }

    }
}
