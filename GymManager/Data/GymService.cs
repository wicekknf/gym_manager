using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

namespace GymManager.Data;

public sealed class GymService(IDbContextFactory<GymDbContext> contextFactory)
{
    public async Task<GymSnapshot> GetSnapshotAsync()
    {
        await using var db = await contextFactory.CreateDbContextAsync();
        var sessions = await db.ClassSessions
            .AsNoTracking()
            .Include(session => session.Instructor)
            .Include(session => session.Bookings)
                .ThenInclude(booking => booking.Member)
            .OrderBy(session => session.StartsAt)
            .ToListAsync();
        var instructors = await db.Instructors.AsNoTracking().OrderBy(x => x.Name).ToListAsync();
        var members = await db.Members.AsNoTracking().OrderBy(x => x.Name).ToListAsync();
        return new GymSnapshot(sessions, instructors, members);
    }

    public async Task SaveSessionAsync(SessionInput input)
    {
        if (string.IsNullOrWhiteSpace(input.Name) || string.IsNullOrWhiteSpace(input.Room))
        {
            throw new InvalidOperationException("Podaj nazwę zajęć i salę.");
        }
        if (input.StartsAt <= DateTime.Now)
        {
            throw new InvalidOperationException("Data zajęć musi przypadać w przyszłości.");
        }
        if (input.DurationMinutes is < 15 or > 240 || input.Capacity is < 1 or > 100)
        {
            throw new InvalidOperationException("Sprawdź czas trwania i limit miejsc.");
        }

        await using var db = await contextFactory.CreateDbContextAsync();
        var session = input.Id == 0
            ? new ClassSession()
            : await db.ClassSessions.FindAsync(input.Id)
                ?? throw new InvalidOperationException("Nie znaleziono zajęć.");

        session.Name = input.Name.Trim();
        session.StartsAt = input.StartsAt;
        session.DurationMinutes = input.DurationMinutes;
        session.Capacity = input.Capacity;
        session.Room = input.Room.Trim();
        session.InstructorId = input.InstructorId;

        if (!await db.Instructors.AnyAsync(instructor => instructor.Id == input.InstructorId))
        {
            throw new InvalidOperationException("Wybierz instruktora.");
        }
        if (input.Id != 0 && await db.Bookings.CountAsync(booking =>
                booking.ClassSessionId == input.Id && !booking.IsWaitlisted) > input.Capacity)
        {
            throw new InvalidOperationException("Limit miejsc nie może być mniejszy niż liczba zapisanych klientów.");
        }

        if (input.Id == 0)
        {
            db.ClassSessions.Add(session);
        }

        await db.SaveChangesAsync();
    }

    public async Task DeleteSessionAsync(int id)
    {
        await using var db = await contextFactory.CreateDbContextAsync();
        var session = await db.ClassSessions.FindAsync(id)
            ?? throw new InvalidOperationException("Nie znaleziono zajęć.");
        db.ClassSessions.Remove(session);
        await db.SaveChangesAsync();
    }

    public async Task SaveInstructorAsync(PersonInput input)
    {
        if (string.IsNullOrWhiteSpace(input.Name) || string.IsNullOrWhiteSpace(input.SecondaryValue))
        {
            throw new InvalidOperationException("Podaj imię i nazwisko oraz specjalizację.");
        }

        await using var db = await contextFactory.CreateDbContextAsync();
        var instructor = input.Id == 0
            ? new Instructor()
            : await db.Instructors.FindAsync(input.Id)
                ?? throw new InvalidOperationException("Nie znaleziono instruktora.");
        instructor.Name = input.Name.Trim();
        instructor.Specialty = input.SecondaryValue.Trim();
        if (input.Id == 0)
        {
            db.Instructors.Add(instructor);
        }
        await db.SaveChangesAsync();
    }

    public async Task DeleteInstructorAsync(int id)
    {
        await using var db = await contextFactory.CreateDbContextAsync();
        if (await db.ClassSessions.AnyAsync(session => session.InstructorId == id))
        {
            throw new InvalidOperationException("Nie można usunąć instruktora przypisanego do zajęć. Najpierw zmień instruktora tych zajęć.");
        }

        var instructor = await db.Instructors.FindAsync(id)
            ?? throw new InvalidOperationException("Nie znaleziono instruktora.");
        db.Instructors.Remove(instructor);
        await db.SaveChangesAsync();
    }

    public async Task SaveMemberAsync(PersonInput input)
    {
        if (string.IsNullOrWhiteSpace(input.Name)
            || !System.Net.Mail.MailAddress.TryCreate(input.SecondaryValue.Trim(), out var address)
            || !string.Equals(address.Address, input.SecondaryValue.Trim(), StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Podaj imię i nazwisko oraz prawidłowy adres e-mail.");
        }

        await using var db = await contextFactory.CreateDbContextAsync();
        var member = input.Id == 0
            ? new Member()
            : await db.Members.FindAsync(input.Id)
                ?? throw new InvalidOperationException("Nie znaleziono klienta.");
        member.Name = input.Name.Trim();
        member.Email = input.SecondaryValue.Trim();
        if (input.Id == 0)
        {
            db.Members.Add(member);
        }
        await db.SaveChangesAsync();
    }

    public async Task DeleteMemberAsync(int id)
    {
        await using var db = await contextFactory.CreateDbContextAsync();
        if (await db.Bookings.AnyAsync(booking => booking.MemberId == id))
        {
            throw new InvalidOperationException("Nie można usunąć klienta z zapisami na zajęcia. Najpierw anuluj jego zapisy.");
        }

        var member = await db.Members.FindAsync(id)
            ?? throw new InvalidOperationException("Nie znaleziono klienta.");
        db.Members.Remove(member);
        await db.SaveChangesAsync();
    }

    public async Task<bool> BookAsync(int sessionId, int memberId)
    {
        await using var db = await contextFactory.CreateDbContextAsync();
        await using var transaction = await db.Database.BeginTransactionAsync();

        var session = await db.ClassSessions.FindAsync(sessionId)
            ?? throw new InvalidOperationException("Nie znaleziono zajęć.");
        if (session.StartsAt <= DateTime.Now)
        {
            throw new InvalidOperationException("Nie można zapisać się na zajęcia, które już się rozpoczęły.");
        }

        if (!await db.Members.AnyAsync(member => member.Id == memberId))
        {
            throw new InvalidOperationException("Nie znaleziono klienta.");
        }

        if (await db.Bookings.AnyAsync(booking =>
                booking.ClassSessionId == sessionId && booking.MemberId == memberId))
        {
            throw new InvalidOperationException("Ten klient jest już zapisany na te zajęcia.");
        }

        var isWaitlisted = await db.Bookings.CountAsync(booking =>
            booking.ClassSessionId == sessionId && !booking.IsWaitlisted) >= session.Capacity;

        db.Bookings.Add(new Booking
        {
            ClassSessionId = sessionId,
            MemberId = memberId,
            CreatedAt = DateTime.Now,
            IsWaitlisted = isWaitlisted
        });
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return isWaitlisted;
    }

    public async Task CancelBookingAsync(int bookingId)
    {
        await using var db = await contextFactory.CreateDbContextAsync();
        await using var transaction = await db.Database.BeginTransactionAsync();

        var booking = await db.Bookings.FindAsync(bookingId)
            ?? throw new InvalidOperationException("Nie znaleziono zapisu.");
        var sessionId = booking.ClassSessionId;
        var wasWaitlisted = booking.IsWaitlisted;
        db.Bookings.Remove(booking);

        if (!wasWaitlisted)
        {
            var nextInLine = await db.Bookings
                .Where(item => item.ClassSessionId == sessionId && item.IsWaitlisted)
                .OrderBy(item => item.CreatedAt)
                .FirstOrDefaultAsync();
            if (nextInLine is not null)
            {
                nextInLine.IsWaitlisted = false;
            }
        }

        await db.SaveChangesAsync();
        await transaction.CommitAsync();
    }
}

public sealed record GymSnapshot(
    IReadOnlyList<ClassSession> Sessions,
    IReadOnlyList<Instructor> Instructors,
    IReadOnlyList<Member> Members);

public sealed class SessionInput
{
    public int Id { get; set; }
    [Required(ErrorMessage = "Podaj nazwę zajęć.")]
    public string Name { get; set; } = "";
    [Required]
    public DateTime StartsAt { get; set; } = DateTime.Now.AddDays(1).Date.AddHours(9);
    [Range(15, 240, ErrorMessage = "Czas trwania musi wynosić od 15 do 240 minut.")]
    public int DurationMinutes { get; set; } = 60;
    [Range(1, 100, ErrorMessage = "Limit miejsc musi wynosić od 1 do 100.")]
    public int Capacity { get; set; } = 12;
    [Required(ErrorMessage = "Podaj nazwę sali.")]
    public string Room { get; set; } = "";
    [Range(1, int.MaxValue, ErrorMessage = "Wybierz instruktora.")]
    public int InstructorId { get; set; }
}

public sealed class PersonInput
{
    public int Id { get; set; }
    [Required(ErrorMessage = "Podaj imię i nazwisko.")]
    public string Name { get; set; } = "";
    [Required(ErrorMessage = "To pole jest wymagane.")]
    public string SecondaryValue { get; set; } = "";
}
