using HelpDeskService.Api.Entities;
using Microsoft.EntityFrameworkCore;

namespace HelpDeskService.Api.Data;

/// <summary>
/// Entity Framework Core database context for tickets and comments.
/// </summary>
public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Ticket> Tickets => Set<Ticket>();

    public DbSet<Comment> Comments => Set<Comment>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Ticket>(entity =>
        {
            entity.ToTable("tickets");
            entity.HasKey(t => t.Id);

            entity.Property(t => t.Title)
                .IsRequired()
                .HasMaxLength(200);

            entity.Property(t => t.Description)
                .IsRequired()
                .HasMaxLength(4000);

            entity.Property(t => t.Status)
                .IsRequired()
                .HasMaxLength(32)
                .HasConversion(
                    v => v.ToApiString(),
                    v => ParseStatus(v));

            entity.Property(t => t.CreatedAt)
                .IsRequired();

            entity.Property(t => t.UpdatedAt)
                .IsRequired();

            entity.HasMany(t => t.Comments)
                .WithOne(c => c.Ticket)
                .HasForeignKey(c => c.TicketId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Comment>(entity =>
        {
            entity.ToTable("comments");
            entity.HasKey(c => c.Id);

            entity.Property(c => c.Text)
                .IsRequired()
                .HasMaxLength(2000);

            entity.Property(c => c.CreatedAt)
                .IsRequired();

            entity.HasIndex(c => c.TicketId);
        });
    }

    private static TicketStatus ParseStatus(string value)
    {
        return TicketStatusExtensions.TryParseApiString(value, out var status)
            ? status
            : throw new InvalidOperationException($"Unknown ticket status '{value}' in database.");
    }
}
