using CourseRegistration.DataStructures;
using CourseRegistration.Models;
using CourseRegistration.Patterns.Adapter;
using CourseRegistration.Patterns.Composite;
using CourseRegistration.Patterns.State;
using CourseRegistration.Patterns.TemplateMethod;
using CourseRegistration.Services;

namespace CourseRegistration.Tests;

public class SortedLinkedListTests
{
    [Fact]
    public void Insert_KeepsItemsSortedByComparison()
    {
        var list = new SortedLinkedList<int>((a, b) => a.CompareTo(b));
        list.Insert(5);
        list.Insert(1);
        list.Insert(3);
        list.Insert(2);

        Assert.Equal(new[] { 1, 2, 3, 5 }, list.ToArray());
    }

    [Fact]
    public void FindAdjacentConflicts_DetectsOnlyOverlappingNeighbours()
    {
        var mon = new TimeSlot(DayOfWeek.Monday, new TimeOnly(9, 0), new TimeOnly(10, 0));
        var monOverlap = new TimeSlot(DayOfWeek.Monday, new TimeOnly(9, 30), new TimeOnly(10, 30));
        var tue = new TimeSlot(DayOfWeek.Tuesday, new TimeOnly(9, 0), new TimeOnly(10, 0));

        Course a = MakeCourse("A", mon, 10);
        Course b = MakeCourse("B", monOverlap, 10);
        Course c = MakeCourse("C", tue, 10);

        var list = new SortedLinkedList<Course>((x, y) => x.Schedule.CompareTo(y.Schedule));
        list.Insert(c);
        list.Insert(b);
        list.Insert(a);

        var conflicts = list.FindAdjacentConflicts((x, y) => x.Schedule.Overlaps(y.Schedule));
        Assert.Single(conflicts);
        Assert.Contains(conflicts, pair => pair.Left.Code == "A" && pair.Right.Code == "B");
    }

    private static Course MakeCourse(string code, TimeSlot slot, int capacity) =>
        new(code, code, capacity, slot);
}

public class PrerequisiteTests
{
    [Fact]
    public void MeetsPrerequisites_UsesIsSubsetOf()
    {
        var course = new Course(
            "CS201",
            "Data Structures",
            30,
            new TimeSlot(DayOfWeek.Tuesday, new TimeOnly(11, 0), new TimeOnly(12, 30)),
            new[] { "CS101", "MATH101" });

        var ready = new Student("S1", "Ready", new[] { "CS101", "MATH101", "PHYS101" });
        var missing = new Student("S2", "Missing", new[] { "CS101" });

        Assert.True(course.Prerequisites.IsSubsetOf(ready.CompletedCourses));
        Assert.True(ready.MeetsPrerequisites(course));
        Assert.False(course.Prerequisites.IsSubsetOf(missing.CompletedCourses));
        Assert.False(missing.MeetsPrerequisites(course));
        Assert.Equal(new[] { "MATH101" }, missing.MissingPrerequisites(course).ToArray());
    }

    [Fact]
    public void RegisterForCourse_RejectsOneOfTwoPrereqs_AcceptsWhenBothComplete()
    {
        // Stronger HashSet.IsSubsetOf evidence through the real registration API:
        // course needs 2 prereqs → only 1 rejects; both accepts.
        var platform = new RegistrationPlatform();
        platform.LoadCourses(new InlineCourseSource(
            new Course(
                "CS201",
                "Data Structures",
                3,
                new TimeSlot(DayOfWeek.Tuesday, new TimeOnly(11, 0), new TimeOnly(12, 30)),
                new[] { "CS101", "MATH101" })));

        platform.RegisterStudent("S_PARTIAL", "One Prereq", new[] { "CS101" });
        platform.RegisterStudent("S_READY", "Both Prereqs", new[] { "CS101", "MATH101" });

        Assert.Equal(
            RegistrationOutcome.RejectedPrerequisites,
            platform.RegisterForCourse("S_PARTIAL", "CS201").Outcome);
        Assert.False(platform.GetStudent("S_PARTIAL").IsRegisteredFor("CS201"));

        Assert.Equal(
            RegistrationOutcome.Enrolled,
            platform.RegisterForCourse("S_READY", "CS201").Outcome);
        Assert.True(platform.GetStudent("S_READY").IsRegisteredFor("CS201"));
    }
}

public class StatePatternTests
{
    [Fact]
    public void OpenState_EnrollsUntilCapacityReached_ThenBecomesFull()
    {
        var course = new Course(
            "CS101",
            "Intro",
            2,
            new TimeSlot(DayOfWeek.Monday, new TimeOnly(9, 0), new TimeOnly(10, 0)));

        var s1 = new Student("S1", "One");
        var s2 = new Student("S2", "Two");
        var s3 = new Student("S3", "Three");

        Assert.Equal("Open", course.StateName);
        Assert.Equal(RegistrationOutcome.Enrolled, course.Register(s1).Outcome);
        Assert.Equal(RegistrationOutcome.Enrolled, course.Register(s2).Outcome);
        Assert.Equal("Full", course.StateName);
        Assert.Equal(RegistrationOutcome.Waitlisted, course.Register(s3).Outcome);
        Assert.Single(course.Waitlist);
    }

    [Fact]
    public void ClosedState_RejectsRegistration()
    {
        var course = new Course(
            "BUS101",
            "Business",
            5,
            new TimeSlot(DayOfWeek.Tuesday, new TimeOnly(9, 0), new TimeOnly(10, 0)));
        course.CloseRegistration();

        var result = course.Register(new Student("S9", "Closed Out"));
        Assert.Equal("Closed", course.StateName);
        Assert.Equal(RegistrationOutcome.RejectedClosed, result.Outcome);
        Assert.Equal(ClosedState.Instance.Name, course.StateName);
    }
}

public class WaitlistAndUndoTests
{
    private static RegistrationPlatform CreatePlatform()
    {
        var platform = new RegistrationPlatform();
        platform.LoadCourses(new InlineCourseSource(
            new Course("CS101", "Intro", 1,
                new TimeSlot(DayOfWeek.Monday, new TimeOnly(9, 0), new TimeOnly(10, 0))),
            new Course("STAT110", "Stats", 5,
                new TimeSlot(DayOfWeek.Monday, new TimeOnly(9, 30), new TimeOnly(10, 30)))));
        platform.RegisterStudent("S1", "Alice");
        platform.RegisterStudent("S2", "Bob");
        return platform;
    }

    [Fact]
    public void Drop_PromotesFrontOfWaitlistQueue()
    {
        var platform = CreatePlatform();
        Assert.Equal(RegistrationOutcome.Enrolled, platform.RegisterForCourse("S1", "CS101").Outcome);
        Assert.Equal(RegistrationOutcome.Waitlisted, platform.RegisterForCourse("S2", "CS101").Outcome);

        RegistrationResult drop = platform.DropCourse("S1", "CS101");
        Assert.Equal(RegistrationOutcome.Dropped, drop.Outcome);
        Assert.Contains("Auto-enrolled", drop.Message);
        Assert.True(platform.GetStudent("S2").IsRegisteredFor("CS101"));
        Assert.Empty(platform.GetCourse("CS101").Waitlist);
    }

    [Fact]
    public void Undo_ReversesLastAddUsingStack()
    {
        var platform = CreatePlatform();
        platform.RegisterForCourse("S1", "CS101");
        Assert.True(platform.GetStudent("S1").IsRegisteredFor("CS101"));

        RegistrationResult undo = platform.UndoLastAction("S1");
        Assert.Equal(RegistrationOutcome.Undone, undo.Outcome);
        Assert.False(platform.GetStudent("S1").IsRegisteredFor("CS101"));
        Assert.Empty(platform.GetStudent("S1").RegistrationHistory);
    }

    [Fact]
    public void Drop_PromotesFrontOfMultipleWaitlistedStudents_FifoOrder()
    {
        // Capacity 1: enrol S1, then put S2/S3/S4 on the waitlist Queue.
        // Dropping S1 must auto-enrol the front (S2); S3 then S4 remain waiting (FIFO).
        var platform = new RegistrationPlatform();
        platform.LoadCourses(new InlineCourseSource(
            new Course("CS101", "Intro", 1,
                new TimeSlot(DayOfWeek.Monday, new TimeOnly(9, 0), new TimeOnly(10, 0)))));
        platform.RegisterStudent("S1", "Alice");
        platform.RegisterStudent("S2", "Bob");
        platform.RegisterStudent("S3", "Cara");
        platform.RegisterStudent("S4", "Dan");

        Assert.Equal(RegistrationOutcome.Enrolled, platform.RegisterForCourse("S1", "CS101").Outcome);
        Assert.Equal(RegistrationOutcome.Waitlisted, platform.RegisterForCourse("S2", "CS101").Outcome);
        Assert.Equal(RegistrationOutcome.Waitlisted, platform.RegisterForCourse("S3", "CS101").Outcome);
        Assert.Equal(RegistrationOutcome.Waitlisted, platform.RegisterForCourse("S4", "CS101").Outcome);

        Course course = platform.GetCourse("CS101");
        Assert.Equal(3, course.Waitlist.Count);
        Assert.Equal(new[] { "S2", "S3", "S4" }, course.Waitlist.Select(s => s.Id).ToArray());

        RegistrationResult drop = platform.DropCourse("S1", "CS101");
        Assert.Equal(RegistrationOutcome.Dropped, drop.Outcome);
        Assert.Contains("Auto-enrolled", drop.Message);
        Assert.Contains("S2", drop.Message);

        Assert.False(platform.GetStudent("S1").IsRegisteredFor("CS101"));
        Assert.True(platform.GetStudent("S2").IsRegisteredFor("CS101"));
        Assert.False(platform.GetStudent("S3").IsRegisteredFor("CS101"));
        Assert.False(platform.GetStudent("S4").IsRegisteredFor("CS101"));

        Assert.Equal(2, course.Waitlist.Count);
        Assert.Equal(new[] { "S3", "S4" }, course.Waitlist.Select(s => s.Id).ToArray());
    }

    [Fact]
    public void Undo_AfterDrop_RestoresEnrolmentUsingStack()
    {
        // Proves Stack<RegistrationAction> undoes Drop as well as Add:
        // register → drop → undo → course is restored on the timetable.
        var platform = CreatePlatform();
        Assert.Equal(RegistrationOutcome.Enrolled, platform.RegisterForCourse("S1", "CS101").Outcome);
        Assert.True(platform.GetStudent("S1").IsRegisteredFor("CS101"));

        Assert.Equal(RegistrationOutcome.Dropped, platform.DropCourse("S1", "CS101").Outcome);
        Assert.False(platform.GetStudent("S1").IsRegisteredFor("CS101"));

        RegistrationResult undo = platform.UndoLastAction("S1");
        Assert.Equal(RegistrationOutcome.Undone, undo.Outcome);
        Assert.Contains("DROP", undo.Message);
        Assert.True(platform.GetStudent("S1").IsRegisteredFor("CS101"));
        Assert.Contains(platform.GetStudent("S1").Timetable, c => c.Code == "CS101");
    }
}

public class CompositeAndAdapterTests
{
    [Fact]
    public void Department_CountsSeatsRecursively()
    {
        var cs101 = new Course("CS101", "Intro", 10,
            new TimeSlot(DayOfWeek.Monday, new TimeOnly(9, 0), new TimeOnly(10, 0)));
        var cs201 = new Course("CS201", "DS", 20,
            new TimeSlot(DayOfWeek.Tuesday, new TimeOnly(9, 0), new TimeOnly(10, 0)));
        var math = new Course("MATH101", "Calc", 15,
            new TimeSlot(DayOfWeek.Wednesday, new TimeOnly(9, 0), new TimeOnly(10, 0)));

        cs101.Register(new Student("S1", "A"));
        cs101.Register(new Student("S2", "B"));

        var cs = new Department("Computer Science");
        cs.Add(cs101);
        cs.Add(cs201);

        var science = new Department("Faculty of Science");
        science.Add(cs);
        science.Add(math);

        Assert.Equal(45, science.CountTotalSeats());
        Assert.Equal(2, science.CountEnrolledSeats());
        Assert.Equal(43, science.CountAvailableSeats());
        Assert.Equal(3, science.GetAllCourses().Count());
    }

    [Fact]
    public void CsvCourseAdapter_ConvertsLegacyRowsIntoCourses()
    {
        string temp = Path.Combine(Path.GetTempPath(), $"courses_{Guid.NewGuid():N}.csv");
        File.WriteAllText(temp,
            "# header\n" +
            "COURSE_CODE|COURSE_NAME|MAX_STUDENTS|WEEKDAY|BEGIN|FINISH|REQUIRED_COURSES\n" +
            "CS201|Data Structures|25|Tuesday|11:00|12:30|CS101;MATH101\n");

        try
        {
            var adapter = new CsvCourseAdapter(temp);
            Course course = Assert.Single(adapter.LoadCourses());
            Assert.Equal("CS201", course.Code);
            Assert.Equal(25, course.Capacity);
            Assert.Equal(DayOfWeek.Tuesday, course.Schedule.Day);
            Assert.True(course.Prerequisites.SetEquals(new[] { "CS101", "MATH101" }));
        }
        finally
        {
            File.Delete(temp);
        }
    }
}

public class ReportAndIntegrationTests
{
    [Fact]
    public void TemplateMethod_ReportsContainHeaderBodyFooterStructure()
    {
        var catalogue = new Dictionary<string, Course>(StringComparer.OrdinalIgnoreCase)
        {
            ["CS101"] = new Course("CS101", "Intro", 2,
                new TimeSlot(DayOfWeek.Monday, new TimeOnly(9, 0), new TimeOnly(10, 0)))
        };
        catalogue["CS101"].Register(new Student("S1", "One"));

        string enrolment = new EnrolmentReport(catalogue).Generate();
        string waitlist = new WaitlistReport(catalogue).Generate();

        Assert.Contains("Enrolment Report", enrolment);
        Assert.Contains("CS101", enrolment);
        Assert.Contains("End of report", enrolment);
        Assert.Contains("Waitlist Report", waitlist);
        Assert.Contains("End of report", waitlist);
    }

    [Fact]
    public void Integration_RegisterDropConflictAndSearchFlow()
    {
        var platform = new RegistrationPlatform();
        platform.LoadCourses(new InlineCourseSource(
            new Course("CS201", "Data Structures", 2,
                new TimeSlot(DayOfWeek.Tuesday, new TimeOnly(11, 0), new TimeOnly(12, 30)),
                new[] { "CS101" }),
            new Course("STAT110", "Stats", 2,
                new TimeSlot(DayOfWeek.Tuesday, new TimeOnly(11, 30), new TimeOnly(13, 0)))));

        platform.RegisterStudent("S1", "Amina", new[] { "CS101" });

        var blocked = new RegistrationPlatform();
        blocked.LoadCourses(new InlineCourseSource(
            new Course("CS201", "Data Structures", 2,
                new TimeSlot(DayOfWeek.Tuesday, new TimeOnly(11, 0), new TimeOnly(12, 30)),
                new[] { "CS101" })));
        blocked.RegisterStudent("SX", "NoPrereq");
        Assert.Equal(
            RegistrationOutcome.RejectedPrerequisites,
            blocked.RegisterForCourse("SX", "CS201").Outcome);

        var (eligible, missing) = blocked.CategorizeByPrerequisites("SX");
        Assert.DoesNotContain(eligible, c => c.Code == "CS201");
        Assert.Contains(missing, c => c.Code == "CS201");

        RegistrationResult first = platform.RegisterForCourse("S1", "CS201");
        Assert.Equal(RegistrationOutcome.Enrolled, first.Outcome);

        RegistrationResult second = platform.RegisterForCourse("S1", "STAT110");
        Assert.Equal(RegistrationOutcome.Enrolled, second.Outcome);
        Assert.Contains("WARNING", second.Message);
        Assert.NotEmpty(platform.GetScheduleConflicts("S1"));

        List<Course> search = platform.SearchCourses("data");
        Assert.Single(search);
        Assert.Equal("CS201", search[0].Code);

        Assert.Equal(RegistrationOutcome.Dropped, platform.DropCourse("S1", "STAT110").Outcome);
        Assert.Empty(platform.GetScheduleConflicts("S1"));
    }

    [Fact]
    public void Catalogue_IsDictionaryKeyedByCourseCode()
    {
        var platform = new RegistrationPlatform();
        platform.LoadCourses(new InlineCourseSource(
            new Course("MATH101", "Calc", 3,
                new TimeSlot(DayOfWeek.Monday, new TimeOnly(11, 0), new TimeOnly(12, 0)))));

        Assert.IsAssignableFrom<IReadOnlyDictionary<string, Course>>(platform.Catalogue);
        Assert.True(platform.Catalogue.ContainsKey("MATH101"));
        Assert.Equal("MATH101", platform.Catalogue["math101"].Code);
    }
}

// Test double for ICourseDataSource.
file sealed class InlineCourseSource : ICourseDataSource
{
    private readonly Course[] _courses;
    public InlineCourseSource(params Course[] courses) => _courses = courses;
    public IEnumerable<Course> LoadCourses() => _courses;
}
