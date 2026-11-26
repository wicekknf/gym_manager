namespace GymManager.Data;

public sealed class ClassSession
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public DateTime StartsAt { get; set; }
    public int DurationMinutes { get; set; }
    public int Capacity { get; set; }
    public string Room { get; set; } = "";
    public int InstructorId { get; set; }
    public Instructor? Instructor { get; set; }
    public List<Booking> Bookings { get; set; } = [];
}

public sealed class Instructor
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Specialty { get; set; } = "";
}

public sealed class Member
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Email { get; set; } = "";
}

public sealed class Booking
{
    public int Id { get; set; }
    public int ClassSessionId { get; set; }
    public ClassSession? ClassSession { get; set; }
    public int MemberId { get; set; }
    public Member? Member { get; set; }
    public DateTime CreatedAt { get; set; }
    public bool IsWaitlisted { get; set; }
}
