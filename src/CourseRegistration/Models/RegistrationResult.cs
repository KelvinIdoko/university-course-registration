namespace CourseRegistration.Models;

// Possible outcomes of register / drop / undo operations.
// Used so the UI can show a clear message without parsing strings.
public enum RegistrationOutcome
{
    // Student was added to the enrolled list (Open state).
    Enrolled,

    // Section was full; student was enqueued on the waitlist.
    Waitlisted,

    // Admin closed the section (Closed state).
    RejectedClosed,

    // course.Prerequisites.IsSubsetOf(completed) failed.
    RejectedPrerequisites,

    // Student is already on the timetable for this course.
    RejectedAlreadyRegistered,

    // Student is already waiting in this course's Queue.
    RejectedDuplicateWaitlist,

    // Student was removed from the enrolled list.
    Dropped,

    // A waitlisted student was auto-enrolled after a seat opened.
    PromotedFromWaitlist,

    // The top Stack<RegistrationAction> entry was reversed.
    Undone,

    // Generic failure (e.g. nothing to undo).
    Failed
}

// Result object returned by RegistrationPlatform operations.
// Factory helpers keep message text consistent across the app.
public sealed class RegistrationResult
{
    public RegistrationOutcome Outcome { get; }
    public string Message { get; }

    public RegistrationResult(RegistrationOutcome outcome, string message)
    {
        Outcome = outcome;
        Message = message;
    }

    // True when the operation completed in a useful way (including waitlist / undo).
    public bool IsSuccess =>
        Outcome is RegistrationOutcome.Enrolled
            or RegistrationOutcome.Waitlisted
            or RegistrationOutcome.Dropped
            or RegistrationOutcome.PromotedFromWaitlist
            or RegistrationOutcome.Undone;

    public static RegistrationResult Enrolled(string code) =>
        new(RegistrationOutcome.Enrolled, $"Successfully enrolled in {code}.");

    public static RegistrationResult Waitlisted(string code, int position) =>
        new(RegistrationOutcome.Waitlisted,
            $"Course {code} is full. Added to waitlist (position {position}).");

    public static RegistrationResult Waitlisted(string code, int position, int enrolled, int capacity) =>
        new(RegistrationOutcome.Waitlisted,
            $"Course {code} is full ({enrolled}/{capacity}). Added to waitlist (position {position}).");

    public static RegistrationResult Closed(string code) =>
        new(RegistrationOutcome.RejectedClosed, $"Registration for {code} is closed.");

    public static RegistrationResult MissingPrerequisites(string code, IEnumerable<string> missing) =>
        new(RegistrationOutcome.RejectedPrerequisites,
            $"Missing prerequisites for {code}: {string.Join(", ", missing)}.");

    public static RegistrationResult AlreadyRegistered(string code) =>
        new(RegistrationOutcome.RejectedAlreadyRegistered, $"Already registered for {code}.");

    public static RegistrationResult DuplicateWaitlist(string code) =>
        new(RegistrationOutcome.RejectedDuplicateWaitlist, $"Already on the waitlist for {code}.");

    public static RegistrationResult Dropped(string code) =>
        new(RegistrationOutcome.Dropped, $"Dropped {code}.");

    public static RegistrationResult Failed(string message) =>
        new(RegistrationOutcome.Failed, message);
}
