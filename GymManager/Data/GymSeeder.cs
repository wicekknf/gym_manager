using Microsoft.EntityFrameworkCore;

namespace GymManager.Data;

public static class GymSeeder
{
    public static async Task InitializeAsync(IDbContextFactory<GymDbContext> contextFactory)
    {
        await using var db = await contextFactory.CreateDbContextAsync();
        await db.Database.EnsureCreatedAsync();
        if (await db.ClassSessions.AnyAsync())
        {
            return;
        }

        var instructors = new[]
        {
            new Instructor { Name = "Anna Kowalska", Specialty = "Joga i mobility" },
            new Instructor { Name = "Michał Nowak", Specialty = "Trening siłowy" },
            new Instructor { Name = "Ola Wiśniewska", Specialty = "Indoor cycling" }
        };
        var members = new[]
        {
            new Member { Name = "Kasia Zielińska", Email = "kasia@example.com" },
            new Member { Name = "Tomek Lewandowski", Email = "tomek@example.com" },
            new Member { Name = "Maja Wójcik", Email = "maja@example.com" }
        };
        db.Instructors.AddRange(instructors);
        db.Members.AddRange(members);
        await db.SaveChangesAsync();

        var tomorrow = DateTime.Today.AddDays(1);
        var sessions = new[]
        {
            new ClassSession { Name = "Poranna joga", StartsAt = tomorrow.AddHours(8), DurationMinutes = 60, Capacity = 12, Room = "Studio A", InstructorId = instructors[0].Id },
            new ClassSession { Name = "Trening obwodowy", StartsAt = tomorrow.AddHours(17), DurationMinutes = 45, Capacity = 10, Room = "Sala główna", InstructorId = instructors[1].Id },
            new ClassSession { Name = "Indoor cycling", StartsAt = tomorrow.AddDays(1).AddHours(18), DurationMinutes = 50, Capacity = 14, Room = "Studio B", InstructorId = instructors[2].Id },
            new ClassSession { Name = "Mobility & stretch", StartsAt = tomorrow.AddDays(2).AddHours(9), DurationMinutes = 45, Capacity = 12, Room = "Studio A", InstructorId = instructors[0].Id }
        };
        db.ClassSessions.AddRange(sessions);
        await db.SaveChangesAsync();

        db.Bookings.AddRange(
            new Booking { ClassSessionId = sessions[0].Id, MemberId = members[0].Id, CreatedAt = DateTime.Now.AddDays(-2) },
            new Booking { ClassSessionId = sessions[0].Id, MemberId = members[1].Id, CreatedAt = DateTime.Now.AddDays(-1) },
            new Booking { ClassSessionId = sessions[1].Id, MemberId = members[2].Id, CreatedAt = DateTime.Now.AddHours(-12) },
            new Booking { ClassSessionId = sessions[2].Id, MemberId = members[0].Id, CreatedAt = DateTime.Now.AddHours(-8) });
        await db.SaveChangesAsync();
    }
}
