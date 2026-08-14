using CourseRegistration.DataStructures;

namespace CourseRegistration.Models;

// A student account in the registration system.
//
// Required data structures owned by this class (3.3):
// - HashSet<string> CompletedCourses — past completions for prerequisite checks
// - SortedLinkedList<Course> Timetable — enrolled courses ordered by day/time
// - Stack<RegistrationAction> RegistrationHistory — LIFO undo during add/drop
public sealed class Student
{
    public string Id { get; }
    public string Name { get; }

    // Demo login password (not shown to other users in the UI).
    public string Password { get; }

    // DATA STRUCTURE: HashSet of completed course codes.
    // Combined with Course.Prerequisites via IsSubsetOf() to decide eligibility.
    // Note: enrolling this term does NOT add to CompletedCourses.
    public HashSet<string> CompletedCourses { get; }

    // DATA STRUCTURE: custom sorted singly linked list of enrolled courses.
    // Kept ordered so FindAdjacentConflicts() only needs to check neighbours.
    public SortedLinkedList<Course> Timetable { get; }

    // DATA STRUCTURE: Stack of add/drop actions (most recent on top).
    // UndoLastAction pops and reverses the latest entry.
    public Stack<RegistrationAction> RegistrationHistory { get; } = new();

    public Student(string id, string name, IEnumerable<string>? completedCourses = null, string password = "pass")
    {
        if (string.IsNullOrWhiteSpace(id))
            throw new ArgumentException("Student id is required.", nameof(id));

        Id = id.Trim();
        Name = name?.Trim() ?? string.Empty;
        Password = password ?? string.Empty;

        // HashSet: no duplicates, O(1) average Contains, ready for IsSubsetOf.
        CompletedCourses = new HashSet<string>(
            (completedCourses ?? Enumerable.Empty<string>())
                .Where(c => !string.IsNullOrWhiteSpace(c))
                .Select(c => c.Trim().ToUpperInvariant()),
            StringComparer.OrdinalIgnoreCase);

        // Sort key: day → start time → course code (stable for same slot).
        Timetable = new SortedLinkedList<Course>((a, b) =>
        {
            int scheduleCompare = a.Schedule.CompareTo(b.Schedule);
            return scheduleCompare != 0
                ? scheduleCompare
                : string.Compare(a.Code, b.Code, StringComparison.OrdinalIgnoreCase);
        });
    }

    // True if this course already appears on the student's timetable.
    public bool IsRegisteredFor(string courseCode) =>
        Timetable.Any(c => c.Code.Equals(courseCode, StringComparison.OrdinalIgnoreCase));

    // Prerequisite check from the project brief:
    // course.Prerequisites.IsSubsetOf(student.CompletedCourses).
    // Returns true when every required code is already completed.
    public bool MeetsPrerequisites(Course course)
    {
        return course.Prerequisites.IsSubsetOf(CompletedCourses);
    }

    // Prerequisite codes the student still needs before they can register.
    public IEnumerable<string> MissingPrerequisites(Course course) =>
        course.Prerequisites.Except(CompletedCourses, StringComparer.OrdinalIgnoreCase);

    // Finds overlapping enrolled classes by comparing adjacent timetable nodes only
    // (safe because the list stays sorted by schedule).
    public List<(Course Left, Course Right)> DetectConflicts() =>
        Timetable.FindAdjacentConflicts((a, b) => a.Schedule.Overlaps(b.Schedule));

    public override string ToString() => $"{Id} - {Name}";

    // Equality by ID so Queue.Contains / List.Contains work for waitlist and enrolment.
    public override bool Equals(object? obj) => obj is Student other && Id == other.Id;
    public override int GetHashCode() => StringComparer.OrdinalIgnoreCase.GetHashCode(Id);
}
