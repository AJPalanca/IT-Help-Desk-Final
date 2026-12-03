using ITHelpDesk.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace ITHelpDesk.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Ticket> Tickets => Set<Ticket>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // SQLite does not store DateTimeKind; timestamps are always saved as UTC,
        // so mark them as UTC when they are read back.
        var utcConverter = new ValueConverter<DateTime, DateTime>(
            value => value,
            value => DateTime.SpecifyKind(value, DateTimeKind.Utc));

        modelBuilder.Entity<Ticket>(ticket =>
        {
            ticket.HasKey(t => t.Id);

            ticket.Property(t => t.Title).IsRequired().HasMaxLength(Ticket.TitleMaxLength);
            ticket.Property(t => t.Description).IsRequired().HasMaxLength(Ticket.DescriptionMaxLength);
            ticket.Property(t => t.RequesterName).IsRequired().HasMaxLength(Ticket.RequesterNameMaxLength);
            ticket.Property(t => t.RequesterEmail).IsRequired().HasMaxLength(Ticket.RequesterEmailMaxLength);

            // Enums are stored as readable strings.
            ticket.Property(t => t.Category).HasConversion<string>().HasMaxLength(20);
            ticket.Property(t => t.Priority).HasConversion<string>().HasMaxLength(20);
            ticket.Property(t => t.Status).HasConversion<string>().HasMaxLength(20);

            ticket.Property(t => t.CreatedAt).HasConversion(utcConverter);
            ticket.Property(t => t.UpdatedAt).HasConversion(utcConverter);
        });
    }
}
