using CourseRegistration.Models;
using CourseRegistration.Patterns.Adapter;
using CourseRegistration.Patterns.Composite;
using CourseRegistration.Patterns.TemplateMethod;

namespace CourseRegistration.Services;

// Application service / "brain" of the platform.
// Wires every required data structure and design pattern into one workflow API
// that the console UI calls.
//
// Data structures:
// - Dictionary<string, Course>  → catalogue keyed by course code
// - Dictionary<string, Student> → students keyed by ID
// - Queue<Student>              → waitlists (owned by each Course)
// - Stack<RegistrationAction>  → undo history (owned by each Student)
// - SortedLinkedList<Course>   → student timetables
// - HashSet<string>            → prerequisites / completed courses
//
// Patterns used here:
// - Adapter target (LoadCourses)
// - State (Course.Register)
// - Composite (hierarchy + seat roll-ups)
// - Template Method (enrolment / waitlist reports)
public sealed class RegistrationPlatform
{
    // DATA STRUCTURE: Dictionary — O(1) average lookup by course code.
    private readonly Dictionary<string, Course> _catalogue = new(StringComparer.OrdinalIgnoreCase);

    // DATA STRUCTURE: Dictionary — students keyed by student ID.
    private readonly Dictionary<string, Student> _students = new(StringComparer.OrdinalIgnoreCase);

    // COMPOSITE root: University → Faculties → Departments → Courses.
    private Department? _rootHierarchy;

    public IReadOnlyDictionary<string, Course> Catalogue => _catalogue;
    public IReadOnlyDictionary<string, Student> Students => _students;
    public Department? RootHierarchy => _rootHierarchy;

    // Loads courses through the Adapter target interface.
    // Today the source is CsvCourseAdapter; callers never parse CSV themselves.
    public void LoadCourses(ICourseDataSource source)
    {
        ArgumentNullException.ThrowIfNull(source);
        foreach (Course course in source.LoadCourses())
            _catalogue[course.Code] = course;
    }

    // Attaches the Composite department tree built at startup.
    public void SetHierarchy(Department root) => _rootHierarchy = root;

    // Creates a student account and stores it in the students Dictionary.
    public Student RegisterStudent(
        string id,
        string name,
        IEnumerable<string>? completed = null,
        string password = "pass")
    {
        var student = new Student(id, name, completed, password);
        _students[student.Id] = student;
        return student;
    }

    public Student GetStudent(string id) =>
        _students.TryGetValue(id, out Student? student)
            ? student
            : throw new KeyNotFoundException($"Student '{id}' not found.");

    public Course GetCourse(string code) =>
        _catalogue.TryGetValue(code, out Course? course)
            ? course
            : throw new KeyNotFoundException($"Course '{code}' not found.");

    // Search returns a List of matching courses (code contains query, or a title word starts with it).
    // Blank query returns the full catalogue.
    public List<Course> SearchCourses(string query)
    {
        if (string.IsNullOrWhiteSpace(query))
            return _catalogue.Values.OrderBy(c => c.Code).ToList();

        string q = query.Trim();
        return _catalogue.Values
            .Where(c =>
                c.Code.Contains(q, StringComparison.OrdinalIgnoreCase)
                || TitleHasWordStartingWith(c.Title, q))
            .OrderBy(c => c.Code)
            .ToList();
    }

    private static bool TitleHasWordStartingWith(string title, string query) =>
        title.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Any(word => word.StartsWith(query, StringComparison.OrdinalIgnoreCase));

    // Splits courses into Eligible vs MissingPrerequisites using HashSet.IsSubsetOf
    // (via Student.MeetsPrerequisites). Used by the catalogue UI tables.
    public (List<Course> Eligible, List<Course> MissingPrerequisites) CategorizeByPrerequisites(
        string studentId,
        IEnumerable<Course>? courses = null)
    {
        Student student = GetStudent(studentId);
        IEnumerable<Course> source = courses ?? _catalogue.Values;

        var eligible = new List<Course>();
        var missing = new List<Course>();

        foreach (Course course in source.OrderBy(c => c.Code))
        {
            // Spec: course.Prerequisites.IsSubsetOf(student.CompletedCourses)
            if (student.MeetsPrerequisites(course))
                eligible.Add(course);
            else
                missing.Add(course);
        }

        return (eligible, missing);
    }

    // Full registration flow:
    // 1) already registered?
    // 2) prerequisites (IsSubsetOf) — hard block if missing
    // 3) soft schedule-conflict warning (still allows enrol)
    // 4) Course.Register → State pattern (Open / Full / Closed)
    // 5) update SortedLinkedList timetable + push Stack undo action
    public RegistrationResult RegisterForCourse(string studentId, string courseCode)
    {
        Student student = GetStudent(studentId);
        Course course = GetCourse(courseCode);

        if (student.IsRegisteredFor(course.Code))
            return RegistrationResult.AlreadyRegistered(course.Code);

        // Hard block: prerequisites must be a subset of completed courses.
        if (!student.MeetsPrerequisites(course))
            return RegistrationResult.MissingPrerequisites(course.Code, student.MissingPrerequisites(course));

        // Soft conflict: still allow enrol, but warn about overlapping times.
        var wouldConflict = student.Timetable
            .Where(c => c.Schedule.Overlaps(course.Schedule))
            .Select(c => c.Code)
            .ToList();

        // State pattern decides: Enrolled / Waitlisted / RejectedClosed.
        RegistrationResult result = course.Register(student);
        string message = WithStateChange(course, result.Message);

        if (result.Outcome == RegistrationOutcome.Enrolled)
        {
            student.Timetable.Insert(course); // sorted linked list
            student.RegistrationHistory.Push( // undo stack
                new RegistrationAction(RegistrationActionType.Add, course.Code));

            if (wouldConflict.Count > 0)
            {
                return new RegistrationResult(
                    RegistrationOutcome.Enrolled,
                    $"{message} WARNING: schedule conflict with {string.Join(", ", wouldConflict)}.");
            }

            return new RegistrationResult(result.Outcome, message);
        }

        if (result.Outcome == RegistrationOutcome.Waitlisted)
        {
            // Record undo info for waitlist joins as well (undo removes from Queue).
            student.RegistrationHistory.Push(
                new RegistrationAction(RegistrationActionType.Add, course.Code));
        }

        return new RegistrationResult(result.Outcome, message);
    }

    // Drop a course from the timetable, then auto-enrol the front waitlisted student if any
    // (Queue FIFO via Course.PromoteFromWaitlist).
    public RegistrationResult DropCourse(string studentId, string courseCode)
    {
        Student student = GetStudent(studentId);
        Course course = GetCourse(courseCode);

        if (!student.IsRegisteredFor(course.Code))
            return RegistrationResult.Failed($"Not registered for {course.Code}.");

        course.RemoveEnrolment(student);
        student.Timetable.Remove(course);
        student.RegistrationHistory.Push(new RegistrationAction(RegistrationActionType.Drop, course.Code));

        // Queue promotion: first person waiting gets the freed seat.
        Student? promoted = course.PromoteFromWaitlist();
        if (promoted is not null)
        {
            promoted.Timetable.Insert(course);
            promoted.RegistrationHistory.Push(new RegistrationAction(RegistrationActionType.Add, course.Code));
            return new RegistrationResult(
                RegistrationOutcome.Dropped,
                WithStateChange(
                    course,
                    $"Dropped {course.Code}. Auto-enrolled waitlisted student {promoted.Id} ({promoted.Name})."));
        }

        return new RegistrationResult(
            RegistrationOutcome.Dropped,
            WithStateChange(course, RegistrationResult.Dropped(course.Code).Message));
    }

    private static string WithStateChange(Course course, string message) =>
        string.IsNullOrEmpty(course.LastStateChange)
            ? message
            : $"{message} [{course.Code}: {course.LastStateChange}]";

    // Undo uses Stack LIFO: Pop the latest RegistrationAction and reverse it.
    // Undo of ADD removes enrolment/waitlist; undo of DROP tries to re-register.
    public RegistrationResult UndoLastAction(string studentId)
    {
        Student student = GetStudent(studentId);
        if (student.RegistrationHistory.Count == 0)
            return RegistrationResult.Failed("No registration actions to undo.");

        RegistrationAction action = student.RegistrationHistory.Pop();

        if (action.Type == RegistrationActionType.Add)
        {
            // Undo ADD = remove enrolment / waitlist entry (do not push another history item).
            Course course = GetCourse(action.CourseCode);
            if (student.IsRegisteredFor(course.Code))
            {
                course.RemoveEnrolment(student);
                student.Timetable.Remove(course);
                Student? promoted = course.PromoteFromWaitlist();
                if (promoted is not null)
                {
                    promoted.Timetable.Insert(course);
                    promoted.RegistrationHistory.Push(new RegistrationAction(RegistrationActionType.Add, course.Code));
                }

                return new RegistrationResult(
                    RegistrationOutcome.Undone,
                    $"Undid ADD of {course.Code}.");
            }

            if (RemoveFromWaitlist(course, student))
                return new RegistrationResult(RegistrationOutcome.Undone, $"Undid waitlist join for {course.Code}.");

            return RegistrationResult.Failed($"Could not undo ADD of {action.CourseCode}.");
        }

        // Undo DROP = try to put the student back into the course.
        Course rejoin = GetCourse(action.CourseCode);
        if (student.IsRegisteredFor(rejoin.Code))
            return new RegistrationResult(RegistrationOutcome.Undone, $"Already enrolled in {rejoin.Code}; undo drop skipped.");

        RegistrationResult result = rejoin.Register(student);
        if (result.Outcome == RegistrationOutcome.Enrolled)
        {
            student.Timetable.Insert(rejoin);
            return new RegistrationResult(RegistrationOutcome.Undone, $"Undid DROP of {rejoin.Code} (re-enrolled).");
        }

        if (result.Outcome == RegistrationOutcome.Waitlisted)
            return new RegistrationResult(RegistrationOutcome.Undone, $"Undid DROP of {rejoin.Code} (now waitlisted).");

        return RegistrationResult.Failed($"Could not undo DROP of {action.CourseCode}: {result.Message}");
    }

    // Returns overlapping enrolled course pairs for the student.
    public List<(Course Left, Course Right)> GetScheduleConflicts(string studentId) =>
        GetStudent(studentId).DetectConflicts();

    // TEMPLATE METHOD: enrolment summary report.
    public string GenerateEnrolmentReport() => new EnrolmentReport(_catalogue).Generate();

    // TEMPLATE METHOD: waitlist summary report.
    public string GenerateWaitlistReport() => new WaitlistReport(_catalogue).Generate();

    // COMPOSITE: printable department tree with recursive seat counts.
    public string DescribeHierarchy() =>
        _rootHierarchy?.Describe() ?? "No department hierarchy configured.";

    // Rebuilds the waitlist Queue without the given student.
    // Queue has no built-in Remove, so we filter via dequeue → enqueue.
    private static bool RemoveFromWaitlist(Course course, Student student)
    {
        if (!course.Waitlist.Contains(student))
            return false;

        var remaining = new Queue<Student>();
        while (course.Waitlist.Count > 0)
        {
            Student s = course.Waitlist.Dequeue();
            if (!s.Equals(student))
                remaining.Enqueue(s);
        }

        while (remaining.Count > 0)
            course.Waitlist.Enqueue(remaining.Dequeue());

        return true;
    }
}
