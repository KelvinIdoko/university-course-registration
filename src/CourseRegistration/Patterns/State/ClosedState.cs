using CourseRegistration.Models;

namespace CourseRegistration.Patterns.State;

// STATE PATTERN — Closed.
// Registration is rejected for everyone.
// Entered when an admin calls CloseRegistration() (or capacity rules keep it closed).
public sealed class ClosedState : ISectionState
{
    public static ClosedState Instance { get; } = new();
    private ClosedState() { }

    public string Name => "Closed";

    public RegistrationResult Register(Course section, Student student) =>
        RegistrationResult.Closed(section.Code);
}
