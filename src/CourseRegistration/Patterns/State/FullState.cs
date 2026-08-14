using CourseRegistration.Models;

namespace CourseRegistration.Patterns.State;

// STATE PATTERN — Full.
// No seats left, so Register() enqueues the student on Queue<Student> Waitlist.
// When someone drops, PromoteFromWaitlist() dequeues FIFO and enrols them.
public sealed class FullState : ISectionState
{
    public static FullState Instance { get; } = new();
    private FullState() { }

    public string Name => "Full";

    public RegistrationResult Register(Course section, Student student)
    {
        // Safety: if seats opened somehow before RefreshState ran, enrol instead.
        if (!section.IsManuallyClosed && section.EnrolmentCount < section.Capacity)
        {
            section.EnrollStudent(student);
            return RegistrationResult.Enrolled(section.Code);
        }

        // Avoid adding the same student twice to the waitlist Queue.
        if (section.Waitlist.Contains(student))
            return RegistrationResult.DuplicateWaitlist(section.Code);

        section.AddToWaitlist(student);
        return RegistrationResult.Waitlisted(
            section.Code,
            section.Waitlist.Count,
            section.EnrolmentCount,
            section.Capacity);
    }
}
