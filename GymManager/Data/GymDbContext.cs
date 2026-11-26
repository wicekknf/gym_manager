using Microsoft.EntityFrameworkCore;

namespace GymManager.Data;

public sealed class GymDbContext(DbContextOptions<GymDbContext> options) : DbContext(options)
{
    public DbSet<ClassSession> ClassSessions => Set<ClassSession>();
    public DbSet<Instructor> Instructors => Set<Instructor>();
    public DbSet<Member> Members => Set<Member>();
    public DbSet<Booking> Bookings => Set<Booking>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ClassSession>()
            .HasOne(session => session.Instructor)
            .WithMany()
            .HasForeignKey(session => session.InstructorId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Booking>()
            .HasIndex(booking => new { booking.ClassSessionId, booking.MemberId })
            .IsUnique();

        modelBuilder.Entity<Booking>()
            .HasOne(booking => booking.ClassSession)
            .WithMany(session => session.Bookings)
            .HasForeignKey(booking => booking.ClassSessionId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Booking>()
            .HasOne(booking => booking.Member)
            .WithMany()
            .HasForeignKey(booking => booking.MemberId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Member>()
            .HasIndex(member => member.Email)
            .IsUnique();
    }
}
