using CourseRegistration.Models;

namespace CourseRegistration.Patterns.State;

// STATE PATTERN — Open.
// Seats are available, so Register() enrols the student immediately.
// When the last seat is taken, Course.RefreshState() switches to FullState.
public sealed class OpenState : ISectionState
{
    // Singleton — one shared OpenState instance is enough (stateless behaviour).
    public static OpenState Instance { get; } = new();
    private OpenState() { }

    public string Name => "Open";

    public RegistrationResult Register(Course section, Student student)
    {
        section.EnrollStudent(student);
        return RegistrationResult.Enrolled(section.Code);
    }
}
