using CourseRegistration.Models;

namespace CourseRegistration.Patterns.State;

// STATE PATTERN — State interface.
//
// Each concrete state (Open / Full / Closed) encapsulates a different
// Register() behaviour so Course does not need a big if/else on status.
public interface ISectionState
{
    string Name { get; }

    // Perform registration according to this state's rules.
    RegistrationResult Register(Course section, Student student);
}
