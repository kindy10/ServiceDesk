using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using ServiceDesk.Core.Entities;
using ServiceDesk.Infrastructure.Identity;

namespace ServiceDesk.Infrastructure.Data
{
    /// <summary>
    /// Primary EF Core database content combining ASP.NET Core Identity
    /// tables with ServiceDesk domain tables.
    /// </summary>
    public class AppDbContext(DbContextOptions<AppDbContext> options)
    : IdentityDbContext<ApplicationUser>(options)
    {
        public DbSet<Ticket> Tickets => Set<Ticket>();
        public DbSet<Category> Categories => Set<Category>();
        public DbSet<SlaPolicy> SlaPolicies => Set<SlaPolicy>();
        public DbSet<TicketComment> TicketComments => Set<TicketComment>();
        public DbSet<TicketAttachment> TicketAttachments => Set<TicketAttachment>();
        public DbSet<TicketHistory> TicketHistories => Set<TicketHistory>();

        protected override void OnModelCreating(ModelBuilder builder)
        {
            // Must call base first so Identity configures its own keys and tables
            base.OnModelCreating(builder);

            // Automatically discovers and applies all IEntityTypeConfiguration<T> classes in this assembly
            builder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
        }
    }
}
