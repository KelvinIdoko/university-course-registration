using CourseRegistration.Patterns.Composite;
using CourseRegistration.Patterns.State;

namespace CourseRegistration.Models;

// One course section in the catalogue.
//
// Pattern roles:
// 1) COMPOSITE leaf — implements ICatalogueComponent inside the Department tree
// 2) STATE context  — delegates Register() to Open / Full / Closed behaviour objects
//
// Data structures (3.3):
// - HashSet<string> Prerequisites — required prior course codes
// - Queue<Student> Waitlist — FIFO when the section is Full
// - List<Student> EnrolledStudents — current enrolment roster
public sealed class Course : ICatalogueComponent
{
    // STATE PATTERN: current behaviour (OpenState, FullState, or ClosedState).
    private ISectionState _state;

    public string Code { get; }
    public string Title { get; }
    public int Capacity { get; }

    // How many students are currently enrolled (kept in sync with EnrolledStudents).
    public int EnrolmentCount { get; private set; }

    public TimeSlot Schedule { get; }

    // DATA STRUCTURE: HashSet of prerequisite course codes.
    // Checked with Prerequisites.IsSubsetOf(student.CompletedCourses).
    public HashSet<string> Prerequisites { get; }

    // DATA STRUCTURE: Queue — first student waiting is first promoted when a seat opens.
    public Queue<Student> Waitlist { get; } = new();

    // DATA STRUCTURE: List of students currently enrolled in this section.
    public List<Student> EnrolledStudents { get; } = new();

    // True when an admin forced the section Closed (overrides seat-based Open/Full).
    public bool IsManuallyClosed { get; private set; }

    public string Name => $"{Code} - {Title}";
    public string StateName => _state.Name;
    public int AvailableSeats => Math.Max(0, Capacity - EnrolmentCount);

    // Set whenever TransitionTo actually changes Open/Full/Closed (for UI / demos).
    public string? LastStateChange { get; private set; }

    public Course(
        string code,
        string title,
        int capacity,
        TimeSlot schedule,
        IEnumerable<string>? prerequisites = null)
    {
        if (string.IsNullOrWhiteSpace(code))
            throw new ArgumentException("Course code is required.", nameof(code));
        if (capacity < 0)
            throw new ArgumentOutOfRangeException(nameof(capacity));

        Code = code.Trim().ToUpperInvariant();
        Title = title?.Trim() ?? string.Empty;
        Capacity = capacity;
        Schedule = schedule ?? throw new ArgumentNullException(nameof(schedule));
        Prerequisites = new HashSet<string>(
            (prerequisites ?? Enumerable.Empty<string>())
                .Where(p => !string.IsNullOrWhiteSpace(p))
                .Select(p => p.Trim().ToUpperInvariant()),
            StringComparer.OrdinalIgnoreCase);

        // Start Open unless capacity is zero (then there are never seats → Full).
        _state = capacity == 0 ? FullState.Instance : OpenState.Instance;
    }

    // Entry point for registration. RefreshState() first so we never waitlist
    // when seats are free, then delegate to the current state's Register().
    public RegistrationResult Register(Student student)
    {
        RefreshState();
        return _state.Register(this, student);
    }

    // Admin action: force the section into Closed state (rejects all registers).
    public void CloseRegistration()
    {
        IsManuallyClosed = true;
        TransitionTo(ClosedState.Instance);
    }

    // Admin action: clear the manual close flag and restore Open/Full from seats.
    public void ReopenRegistration()
    {
        IsManuallyClosed = false;
        RefreshState();
    }

    // Called by OpenState (or FullState fallback) when a seat is available.
    internal void EnrollStudent(Student student)
    {
        if (EnrolledStudents.Contains(student))
            return;

        EnrolledStudents.Add(student);
        EnrolmentCount = EnrolledStudents.Count;
        RefreshState(); // may switch Open → Full when last seat is taken
    }

    // Called by FullState to enqueue a student on the waitlist.
    internal void AddToWaitlist(Student student)
    {
        Waitlist.Enqueue(student);
    }

    // Removes an enrolled student and refreshes Open/Full state.
    internal bool RemoveEnrolment(Student student)
    {
        bool removed = EnrolledStudents.Remove(student);
        if (removed)
        {
            EnrolmentCount = EnrolledStudents.Count;
            RefreshState(); // may switch Full → Open when a seat frees
        }
        return removed;
    }

    // When a student drops and a seat opens, dequeue the front waitlist student
    // and enrol them automatically (Queue FIFO).
    internal Student? PromoteFromWaitlist()
    {
        while (Waitlist.Count > 0 && EnrolmentCount < Capacity && !IsManuallyClosed)
        {
            Student next = Waitlist.Dequeue();
            if (EnrolledStudents.Contains(next))
                continue;

            EnrollStudent(next);
            return next;
        }

        RefreshState();
        return null;
    }

    // Keep the State object aligned with reality:
    // manual close → Closed; otherwise Full if at capacity, else Open.
    private void RefreshState()
    {
        if (IsManuallyClosed)
        {
            TransitionTo(ClosedState.Instance);
            return;
        }

        if (EnrolmentCount >= Capacity)
            TransitionTo(FullState.Instance);
        else
            TransitionTo(OpenState.Instance);
    }

    private void TransitionTo(ISectionState newState)
    {
        if (!ReferenceEquals(_state, newState))
            LastStateChange = $"{_state.Name} → {newState.Name}";
        else
            LastStateChange = null;

        _state = newState;
    }

    // ----- COMPOSITE leaf: a Course is a tiny node that reports its own seats -----
    public int CountTotalSeats() => Capacity;
    public int CountEnrolledSeats() => EnrolmentCount;
    public int CountAvailableSeats() => AvailableSeats;

    public IEnumerable<Course> GetAllCourses()
    {
        yield return this;
    }

    public string Describe(int indent = 0)
    {
        string pad = new(' ', indent * 2);
        return $"{pad}- [Course] {Code}: {Title} | {Schedule} | {EnrolmentCount}/{Capacity} ({StateName})";
    }

    public override string ToString() =>
        $"{Code}: {Title} [{Schedule}] {EnrolmentCount}/{Capacity} [{StateName}]";

    public override bool Equals(object? obj) => obj is Course other && Code == other.Code;
    public override int GetHashCode() => StringComparer.OrdinalIgnoreCase.GetHashCode(Code);
}
