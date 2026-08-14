namespace CourseRegistration.Models;

// Whether the history entry was an enrolment/waitlist join or a drop.
// Stored on the student's Stack so Undo can reverse the correct action.
public enum RegistrationActionType
{
    // Student registered (enrolled or waitlisted).
    Add,

    // Student dropped an enrolled course.
    Drop
}

// One add/drop event pushed onto Stack<RegistrationAction>.
// Only Type + CourseCode are needed to undo; Timestamp is for display/debug.
public sealed class RegistrationAction
{
    public RegistrationActionType Type { get; }
    public string CourseCode { get; }
    public DateTime Timestamp { get; }

    public RegistrationAction(RegistrationActionType type, string courseCode, DateTime? timestamp = null)
    {
        Type = type;
        CourseCode = courseCode;
        Timestamp = timestamp ?? DateTime.UtcNow;
    }

    public override string ToString() => $"{Type} {CourseCode} @ {Timestamp:u}";
}
