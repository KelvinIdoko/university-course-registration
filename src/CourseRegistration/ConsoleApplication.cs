using CourseRegistration.Models;
using CourseRegistration.Patterns.Adapter;
using CourseRegistration.Patterns.Composite;
using CourseRegistration.Services;

namespace CourseRegistration;

// Console UI for the Course Registration platform.
//
// Two separate portals (roles):
// - Student — register/drop, timetable, undo, conflict alerts
// - Admin   — oversee students/waitlists, reports, Composite seats, close/reopen sections
//
// Business logic lives in RegistrationPlatform; this class only handles menus and I/O.
public sealed class ConsoleApplication
{
    private readonly RegistrationPlatform _platform = new();

    // ----- Session state -----
    // Student ID of the logged-in student, or null when logged out / admin session.
    private string? _loggedInStudentId;

    // True when the separate Admin account is logged in.
    private bool _isAdminLoggedIn;

    // Set by Admin menu option 0 to leave the main loop cleanly.
    private bool _requestExit;

    // Demo admin credentials (not a student account).
    private const string AdminId = "ADMIN";
    private const string AdminPassword = "admin123";
    private const string AdminName = "System Administrator";

    // Main loop: bootstrap CSV + Composite tree → seed students →
    // login screen → student portal OR admin portal until exit.
    public void Run(string[] args)
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;

        try
        {
            Bootstrap(ResolveCsvPath(args));
        }
        catch (Exception ex)
        {
            Console.WriteLine("Could not start: " + ex.Message);
            return;
        }

        SeedDemoStudents();

        while (!_requestExit)
        {
            if (!_isAdminLoggedIn && _loggedInStudentId is null)
            {
                PrintLoginMenu();
                Console.Write("Choice: ");
                string? choice = Console.ReadLine()?.Trim();
                Console.WriteLine();

                if (choice == "0")
                {
                    Console.WriteLine("Goodbye.");
                    return;
                }

                if (choice == "1")
                {
                    LoginStudent();
                    if (_loggedInStudentId is null)
                        Pause();
                }
                else if (choice == "2")
                {
                    LoginAdmin();
                    if (!_isAdminLoggedIn)
                        Pause();
                }
                else
                {
                    Console.WriteLine("Invalid choice.");
                    Pause();
                }

                continue;
            }

            if (_isAdminLoggedIn)
            {
                RunAdminSession();
                continue;
            }

            // Student session
            PrintStudentMainMenu();
            Console.Write("Choice: ");
            string? mainChoice = Console.ReadLine()?.Trim();
            Console.WriteLine();

            try
            {
                if (mainChoice == "0")
                {
                    Console.WriteLine("Goodbye.");
                    return;
                }

                switch (mainChoice)
                {
                    case "1": CoursesMenu(); break;
                    case "2": ScheduleMenu(); break;
                    case "3": Logout(); Pause(); break;
                    default:
                        Console.WriteLine("Invalid choice.");
                        Pause();
                        break;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("Error: " + ex.Message);
                Pause();
            }
        }
    }

    // =========================================================================
    // Admin portal
    // =========================================================================

    // One iteration of the Admin menu (oversight + section control).
    private void RunAdminSession()
    {
        PrintAdminMainMenu();
        Console.Write("Choice: ");
        string? choice = Console.ReadLine()?.Trim();
        Console.WriteLine();

        try
        {
            switch (choice)
            {
                case "1": ViewAllStudents(); Pause(); break;
                case "2": ViewWaitlists(); Pause(); break;
                case "3": ShowHierarchy(); Pause(); break;
                case "4":
                    Console.WriteLine(_platform.GenerateEnrolmentReport());
                    Pause();
                    break;
                case "5":
                    Console.WriteLine(_platform.GenerateWaitlistReport());
                    Pause();
                    break;
                case "6": CloseOrReopen(); Pause(); break;
                case "7": Logout(); Pause(); break;
                case "0":
                    Console.WriteLine("Goodbye.");
                    _requestExit = true;
                    break;
                default:
                    Console.WriteLine("Invalid choice.");
                    Pause();
                    break;
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine("Error: " + ex.Message);
            Pause();
        }
    }

    // =========================================================================
    // Menus
    // =========================================================================

    private void PrintLoginMenu()
    {
        Console.WriteLine();
        Console.WriteLine("------------------------------------------------");
        Console.WriteLine("           Course Registration");
        Console.WriteLine("------------------------------------------------");
        Console.WriteLine("Status: Not logged in");
        Console.WriteLine("------------------------------------------------");
        Console.WriteLine("1. Student login");
        Console.WriteLine("2. Admin login");
        Console.WriteLine("0. Exit");
        Console.WriteLine("------------------------------------------------");
        Console.WriteLine();
    }

    private void PrintStudentMainMenu()
    {
        Student s = CurrentStudent();
        Console.WriteLine();
        Console.WriteLine("------------------------------------------------");
        Console.WriteLine("           Student Portal");
        Console.WriteLine("------------------------------------------------");
        Console.WriteLine($"Logged in: {s.Name} ({s.Id})");
        Console.WriteLine("------------------------------------------------");
        Console.WriteLine("1. Courses");
        Console.WriteLine("2. My schedule");
        Console.WriteLine("3. Log out");
        Console.WriteLine("0. Exit");
        Console.WriteLine("------------------------------------------------");
        Console.WriteLine();
    }

    private void PrintAdminMainMenu()
    {
        Console.WriteLine();
        Console.WriteLine("------------------------------------------------");
        Console.WriteLine("           Admin Portal");
        Console.WriteLine("------------------------------------------------");
        Console.WriteLine($"Logged in: {AdminName} ({AdminId})");
        Console.WriteLine("------------------------------------------------");
        Console.WriteLine("1. View all students");
        Console.WriteLine("2. View waitlists");
        Console.WriteLine("3. Department seats");
        Console.WriteLine("4. Enrolment report");
        Console.WriteLine("5. Waitlist report");
        Console.WriteLine("6. Close/reopen section");
        Console.WriteLine("7. Log out");
        Console.WriteLine("0. Exit");
        Console.WriteLine("------------------------------------------------");
        Console.WriteLine();
    }

    // =========================================================================
    // Authentication
    // =========================================================================

    // Student portal login — verifies ID + password against seeded students.
    private void LoginStudent()
    {
        while (true)
        {
            Console.Write("Student ID: ");
            string? id = Console.ReadLine()?.Trim();
            if (string.IsNullOrWhiteSpace(id))
            {
                Console.WriteLine("Login cancelled.");
                return;
            }

            Console.Write("Password: ");
            string? password = Console.ReadLine();

            if (password is not null
                && _platform.Students.TryGetValue(id, out Student? student)
                && string.Equals(student.Password, password, StringComparison.Ordinal))
            {
                _isAdminLoggedIn = false;
                _loggedInStudentId = student.Id;
                Console.WriteLine();
                Console.WriteLine("------------------------------------------------");
                Console.WriteLine($"Welcome, {student.Name}.");
                Console.WriteLine($"Registered courses: {student.Timetable.Count}");
                Console.WriteLine("------------------------------------------------");
                return;
            }

            Console.WriteLine();
            Console.WriteLine("------------------------------------------------");
            Console.WriteLine("Incorrect Student ID or password.");
            Console.WriteLine("------------------------------------------------");
            Console.Write("Try again? (Y/N): ");
            string? again = Console.ReadLine()?.Trim();
            Console.WriteLine();

            if (!string.Equals(again, "Y", StringComparison.OrdinalIgnoreCase)
                && !string.Equals(again, "YES", StringComparison.OrdinalIgnoreCase))
            {
                Console.WriteLine("Login cancelled.");
                return;
            }
        }
    }

    // Admin portal login — separate credentials from student accounts.
    private void LoginAdmin()
    {
        while (true)
        {
            Console.Write("Admin ID: ");
            string? id = Console.ReadLine()?.Trim();
            if (string.IsNullOrWhiteSpace(id))
            {
                Console.WriteLine("Login cancelled.");
                return;
            }

            Console.Write("Password: ");
            string? password = Console.ReadLine();

            if (string.Equals(id, AdminId, StringComparison.OrdinalIgnoreCase)
                && string.Equals(password, AdminPassword, StringComparison.Ordinal))
            {
                _loggedInStudentId = null;
                _isAdminLoggedIn = true;
                Console.WriteLine();
                Console.WriteLine("------------------------------------------------");
                Console.WriteLine($"Welcome, {AdminName}.");
                Console.WriteLine("You have admin access over students and courses.");
                Console.WriteLine("------------------------------------------------");
                return;
            }

            Console.WriteLine();
            Console.WriteLine("------------------------------------------------");
            Console.WriteLine("Incorrect Admin ID or password.");
            Console.WriteLine("------------------------------------------------");
            Console.Write("Try again? (Y/N): ");
            string? again = Console.ReadLine()?.Trim();
            Console.WriteLine();

            if (!string.Equals(again, "Y", StringComparison.OrdinalIgnoreCase)
                && !string.Equals(again, "YES", StringComparison.OrdinalIgnoreCase))
            {
                Console.WriteLine("Login cancelled.");
                return;
            }
        }
    }

    // Clears either admin or student session and returns to the login screen.
    private void Logout()
    {
        if (_isAdminLoggedIn)
        {
            _isAdminLoggedIn = false;
            Console.WriteLine($"{AdminName} logged out.");
            return;
        }

        if (_loggedInStudentId is null)
        {
            Console.WriteLine("Nobody is logged in.");
            return;
        }

        string name = CurrentStudent().Name;
        _loggedInStudentId = null;
        Console.WriteLine($"{name} logged out. Your data is saved for when you log back in.");
    }

    // Admin oversight: list every student with completed codes and enrolled count.
    private void ViewAllStudents()
    {
        Console.WriteLine("All students:");
        Console.WriteLine($"{"ID",-8} {"Name",-22} {"Completed",-28} {"Enrolled",-8}");
        Console.WriteLine(new string('-', 70));

        foreach (Student s in _platform.Students.Values.OrderBy(x => x.Id))
        {
            string completed = s.CompletedCourses.Count == 0
                ? "none"
                : string.Join(", ", s.CompletedCourses.OrderBy(c => c));
            if (completed.Length > 28)
                completed = completed[..27] + "…";

            Console.WriteLine(
                $"{s.Id,-8} {s.Name,-22} {completed,-28} {s.Timetable.Count,-8}");
        }
    }

    // =========================================================================
    // Student menus
    // =========================================================================

    // Student submenu: search, view, register, drop.
    private void CoursesMenu()
    {
        while (_loggedInStudentId is not null)
        {
            PrintSubHeader("Courses");
            Console.WriteLine("1. Search courses");
            Console.WriteLine("2. View my courses");
            Console.WriteLine("3. Register");
            Console.WriteLine("4. Drop");
            Console.WriteLine("0. Back");
            Console.WriteLine();
            Console.Write("Choice: ");
            string? choice = Console.ReadLine()?.Trim();
            Console.WriteLine();

            if (choice == "0") return;
            else if (choice == "1") SearchCourses();
            else if (choice == "2") ViewTimetable();
            else if (choice == "3") RegisterCourse();
            else if (choice == "4") DropCourse();
            else Console.WriteLine("Invalid choice.");
            Pause();
        }
    }

    // Student submenu: timetable, Stack undo, adjacent-node conflict alerts.
    private void ScheduleMenu()
    {
        while (_loggedInStudentId is not null)
        {
            PrintSubHeader("My schedule");
            Console.WriteLine("1. View my courses");
            Console.WriteLine("2. Undo last action");
            Console.WriteLine("3. Conflict alerts");
            Console.WriteLine("0. Back");
            Console.WriteLine();
            Console.Write("Choice: ");
            string? choice = Console.ReadLine()?.Trim();
            Console.WriteLine();

            if (choice == "0") return;
            else if (choice == "1") ViewTimetable();
            else if (choice == "2") UndoAction();
            else if (choice == "3") ShowConflicts();
            else Console.WriteLine("Invalid choice.");
            Pause();
        }
    }

    private void PrintSubHeader(string title)
    {
        Student s = CurrentStudent();
        Console.WriteLine();
        Console.WriteLine("------------------------------------------------");
        Console.WriteLine($"  {title}");
        Console.WriteLine("------------------------------------------------");
        Console.WriteLine($"Logged in: {s.Name} ({s.Id})");
        Console.WriteLine("------------------------------------------------");
        Console.WriteLine();
    }

    private static void Barrier() =>
        Console.WriteLine("------------------------------------------------");

    private Student CurrentStudent()
    {
        if (_loggedInStudentId is null)
            throw new InvalidOperationException("Please log in first.");
        return _platform.GetStudent(_loggedInStudentId);
    }

    private string CurrentStudentId() => CurrentStudent().Id;

    private static void Pause()
    {
        Console.WriteLine();
        Console.WriteLine("------------------------------------------------");
        Console.WriteLine("Press Enter to continue...");
        Console.ReadLine();
    }

    // =========================================================================
    // Student actions (delegate to RegistrationPlatform)
    // =========================================================================

    // Search catalogue, then show Eligible vs Blocked using IsSubsetOf.
    private void SearchCourses()
    {
        Console.Write("Search (blank = all): ");
        string? query = Console.ReadLine();
        List<Course> results = _platform.SearchCourses(query ?? "");

        if (results.Count == 0)
        {
            Console.WriteLine("No courses found.");
            return;
        }

        PrintCoursesByPrerequisiteCategory(results);
    }

    // Register for a course (platform enforces prereqs, State, timetable, Stack).
    private void RegisterCourse()
    {
        List<Course> courses = _platform.SearchCourses("");
        PrintCoursesByPrerequisiteCategory(courses);

        Console.WriteLine();
        Console.Write("Enter number or course code: ");
        string? input = Console.ReadLine()?.Trim();
        if (string.IsNullOrWhiteSpace(input)) return;

        var (eligible, missing) = _platform.CategorizeByPrerequisites(CurrentStudentId(), courses);
        List<Course> numbered = eligible.Concat(missing).ToList();

        string? code = ResolveCourseCode(input, numbered);
        if (code is null)
        {
            Console.WriteLine("Course not found.");
            return;
        }

        Console.WriteLine(_platform.RegisterForCourse(CurrentStudentId(), code).Message);
    }

    // Shows courses in two tables using HashSet.IsSubsetOf eligibility:
    // "You can register" vs "Blocked — missing prerequisites".
    private void PrintCoursesByPrerequisiteCategory(List<Course> courses)
    {
        var (eligible, missing) = _platform.CategorizeByPrerequisites(CurrentStudentId(), courses);
        Student student = CurrentStudent();
        int number = 1;

        Console.WriteLine();
        Console.WriteLine($"Your completed courses: {(student.CompletedCourses.Count == 0 ? "none" : string.Join(", ", student.CompletedCourses.OrderBy(c => c)))}");

        Console.WriteLine();
        Barrier();
        Console.WriteLine("You can register (prerequisites met):");
        Barrier();
        if (eligible.Count == 0)
        {
            Console.WriteLine("  (none)");
        }
        else
        {
            PrintCourseTableHeader(includeStillNeed: false);
            foreach (Course c in eligible)
            {
                string prereq = c.Prerequisites.Count == 0
                    ? "None"
                    : string.Join(", ", c.Prerequisites.OrderBy(p => p));
                PrintCourseTableRow(number++, c, prereq, stillNeed: null);
            }
        }

        Console.WriteLine();
        Barrier();
        Console.WriteLine("Blocked — missing prerequisites (cannot register yet):");
        Barrier();
        if (missing.Count == 0)
        {
            Console.WriteLine("  (none)");
        }
        else
        {
            PrintCourseTableHeader(includeStillNeed: true);
            foreach (Course c in missing)
            {
                string required = string.Join(", ", c.Prerequisites.OrderBy(p => p));
                string needed = string.Join(", ", student.MissingPrerequisites(c).OrderBy(p => p));
                PrintCourseTableRow(number++, c, required, needed);
            }
        }
    }

    private static void PrintCourseTableHeader(bool includeStillNeed)
    {
        if (includeStillNeed)
        {
            Console.WriteLine(
                $"{"#",-3} {"Code",-8} {"Title",-28} {"Schedule",-22} {"Seats",-5} {"Status",-7} {"Requires",-14} {"Still need",-14}");
            Console.WriteLine(new string('-', 110));
        }
        else
        {
            Console.WriteLine(
                $"{"#",-3} {"Code",-8} {"Title",-28} {"Schedule",-22} {"Seats",-5} {"Status",-7} {"Requires",-14}");
            Console.WriteLine(new string('-', 95));
        }
    }

    private static void PrintCourseTableRow(int number, Course c, string requires, string? stillNeed)
    {
        string title = Truncate(c.Title, 28);
        string seats = $"{c.EnrolmentCount}/{c.Capacity}";

        if (stillNeed is null)
        {
            Console.WriteLine(
                $"{number,-3} {c.Code,-8} {title,-28} {c.Schedule.ToString(),-22} {seats,-5} {c.StateName,-7} {requires,-14}");
        }
        else
        {
            Console.WriteLine(
                $"{number,-3} {c.Code,-8} {title,-28} {c.Schedule.ToString(),-22} {seats,-5} {c.StateName,-7} {requires,-14} {stillNeed,-14}");
        }
    }

    // Drop an enrolled course; may auto-promote the front waitlisted student.
    private void DropCourse()
    {
        Student student = CurrentStudent();
        List<Course> registered = student.Timetable.ToList();
        if (registered.Count == 0)
        {
            Console.WriteLine("You are not registered for any courses.");
            return;
        }

        Console.WriteLine("Your enrolled courses:");
        Console.WriteLine($"{"#",-3} {"Code",-8} {"Title",-28} {"Schedule",-22} {"Seats",-5}");
        Console.WriteLine(new string('-', 70));
        for (int i = 0; i < registered.Count; i++)
        {
            Course c = registered[i];
            Console.WriteLine(
                $"{i + 1,-3} {c.Code,-8} {Truncate(c.Title, 28),-28} {c.Schedule.ToString(),-22} {c.EnrolmentCount}/{c.Capacity}");
        }

        Console.WriteLine();
        Console.Write("Enter number or course code: ");
        string? input = Console.ReadLine()?.Trim();
        if (string.IsNullOrWhiteSpace(input)) return;

        string? code = ResolveCourseCode(input, registered);
        if (code is null)
        {
            Console.WriteLine("Course not found.");
            return;
        }

        Console.WriteLine(_platform.DropCourse(CurrentStudentId(), code).Message);
    }

    // Accept either a table row number (1-based) or a course code.
    private static string? ResolveCourseCode(string input, List<Course> courses)
    {
        if (int.TryParse(input, out int number) && number >= 1 && number <= courses.Count)
            return courses[number - 1].Code;

        return courses.Any(c => c.Code.Equals(input, StringComparison.OrdinalIgnoreCase))
            ? input
            : null;
    }

    // Shows enrolled courses (SortedLinkedList order) plus any waitlist positions,
    // and prints conflicts if adjacent timetable nodes overlap.
    private void ViewTimetable()
    {
        Student student = CurrentStudent();

        List<Course> enrolled = student.Timetable.ToList();
        List<Course> waiting = _platform.Catalogue.Values
            .Where(c => c.Waitlist.Any(s => s.Id == student.Id))
            .OrderBy(c => c.Code)
            .ToList();

        if (enrolled.Count == 0 && waiting.Count == 0)
        {
            Console.WriteLine("No courses yet.");
            return;
        }

        Barrier();
        Console.WriteLine($"Enrolled ({enrolled.Count}):");
        Barrier();
        if (enrolled.Count == 0)
        {
            Console.WriteLine("  (none)");
        }
        else
        {
            Console.WriteLine($"{"#",-3} {"Code",-8} {"Title",-28} {"Schedule",-22} {"Seats",-5} {"Status",-7}");
            Console.WriteLine(new string('-', 80));
            for (int i = 0; i < enrolled.Count; i++)
            {
                Course c = enrolled[i];
                Console.WriteLine(
                    $"{i + 1,-3} {c.Code,-8} {Truncate(c.Title, 28),-28} {c.Schedule.ToString(),-22} " +
                    $"{($"{c.EnrolmentCount}/{c.Capacity}"),-5} {c.StateName,-7}");
            }
        }

        Console.WriteLine();
        Barrier();
        Console.WriteLine($"Waitlisted ({waiting.Count}):");
        Barrier();
        if (waiting.Count == 0)
        {
            Console.WriteLine("  (none)");
        }
        else
        {
            Console.WriteLine($"{"#",-3} {"Code",-8} {"Title",-28} {"Position",-8} {"Seats",-5}");
            Console.WriteLine(new string('-', 60));
            for (int i = 0; i < waiting.Count; i++)
            {
                Course c = waiting[i];
                int position = 1;
                foreach (Student s in c.Waitlist)
                {
                    if (s.Id == student.Id) break;
                    position++;
                }
                Console.WriteLine(
                    $"{i + 1,-3} {c.Code,-8} {Truncate(c.Title, 28),-28} {position,-8} {c.EnrolmentCount}/{c.Capacity}");
            }
        }

        var conflicts = student.DetectConflicts();
        if (conflicts.Count > 0)
        {
            Console.WriteLine();
            Barrier();
            Console.WriteLine("Conflicts:");
            Barrier();
            Console.WriteLine($"{"Course A",-10} {"Schedule",-22} {"Course B",-10} {"Schedule",-22}");
            Console.WriteLine(new string('-', 68));
            foreach (var (left, right) in conflicts)
            {
                Console.WriteLine(
                    $"{left.Code,-10} {left.Schedule.ToString(),-22} {right.Code,-10} {right.Schedule.ToString(),-22}");
            }
        }
    }

    // Undo the top Stack<RegistrationAction> (LIFO add/drop reverse).
    private void UndoAction()
    {
        Student student = CurrentStudent();
        if (student.RegistrationHistory.Count == 0)
        {
            Console.WriteLine("Nothing to undo.");
            return;
        }

        RegistrationAction latest = student.RegistrationHistory.Peek();
        Console.WriteLine($"Last action: {latest.Type} {latest.CourseCode}");
        Console.WriteLine(_platform.UndoLastAction(CurrentStudentId()).Message);
    }

    // =========================================================================
    // Admin actions
    // =========================================================================

    // Admin: show every non-empty waitlist Queue in FIFO order.
    private void ViewWaitlists()
    {
        var waitlisted = _platform.Catalogue.Values
            .Where(c => c.Waitlist.Count > 0)
            .OrderBy(c => c.Code)
            .ToList();

        if (waitlisted.Count == 0)
        {
            Console.WriteLine("No waitlists.");
            return;
        }

        Console.WriteLine($"{"Course",-8} {"Title",-28} {"Pos",-4} {"Student ID",-10} {"Name",-20}");
        Console.WriteLine(new string('-', 75));

        foreach (Course c in waitlisted)
        {
            int pos = 1;
            foreach (Student s in c.Waitlist)
            {
                Console.WriteLine(
                    $"{c.Code,-8} {Truncate(c.Title, 28),-28} {pos,-4} {s.Id,-10} {s.Name,-20}");
                pos++;
            }
        }
    }

    // Student: list pairs of enrolled courses whose TimeSlots overlap.
    private void ShowConflicts()
    {
        var conflicts = _platform.GetScheduleConflicts(CurrentStudentId());
        if (conflicts.Count == 0)
        {
            Console.WriteLine("No conflicts.");
            return;
        }

        Console.WriteLine($"{"Course A",-10} {"Schedule",-22} {"Course B",-10} {"Schedule",-22}");
        Console.WriteLine(new string('-', 68));
        foreach (var (left, right) in conflicts)
        {
            Console.WriteLine(
                $"{left.Code,-10} {left.Schedule.ToString(),-22} {right.Code,-10} {right.Schedule.ToString(),-22}");
        }
    }

    // Admin: Composite tree + recursive Faculty/Department seat totals.
    private void ShowHierarchy()
    {
        Console.WriteLine(_platform.DescribeHierarchy());
        if (_platform.RootHierarchy is not null)
        {
            Console.WriteLine();
            Console.WriteLine($"{"Metric",-18} {"Value",-10}");
            Console.WriteLine(new string('-', 30));
            Console.WriteLine($"{"Enrolled seats",-18} {_platform.RootHierarchy.CountEnrolledSeats(),-10}");
            Console.WriteLine($"{"Total seats",-18} {_platform.RootHierarchy.CountTotalSeats(),-10}");
            Console.WriteLine($"{"Available seats",-18} {_platform.RootHierarchy.CountAvailableSeats(),-10}");
        }
    }

    // Admin: force a section Closed (State) or reopen to Open/Full from seats.
    private void CloseOrReopen()
    {
        List<Course> courses = _platform.SearchCourses("");
        Console.WriteLine("Courses:");
        Console.WriteLine($"{"#",-3} {"Code",-8} {"Title",-28} {"Seats",-5} {"Status",-7}");
        Console.WriteLine(new string('-', 55));
        for (int i = 0; i < courses.Count; i++)
        {
            Course c = courses[i];
            Console.WriteLine(
                $"{i + 1,-3} {c.Code,-8} {Truncate(c.Title, 28),-28} " +
                $"{($"{c.EnrolmentCount}/{c.Capacity}"),-5} {c.StateName,-7}");
        }

        Console.WriteLine();
        Console.Write("Enter number or course code: ");
        string? input = Console.ReadLine()?.Trim();
        if (string.IsNullOrWhiteSpace(input)) return;

        string? code = ResolveCourseCode(input, courses);
        if (code is null)
        {
            Console.WriteLine("Course not found.");
            return;
        }

        Course course = _platform.GetCourse(code);
        Console.WriteLine($"Current state: {course.StateName} ({course.EnrolmentCount}/{course.Capacity} seats)");
        Console.Write("C = close, R = reopen: ");
        string? action = Console.ReadLine()?.Trim().ToUpperInvariant();

        if (action == "C")
        {
            string before = course.StateName;
            course.CloseRegistration();
            Console.WriteLine($"{course.Code}: {before} → Closed (registration rejected until reopen).");
        }
        else if (action == "R")
        {
            course.ReopenRegistration();
            Console.WriteLine(
                string.IsNullOrEmpty(course.LastStateChange)
                    ? $"{course.Code} is now {course.StateName}."
                    : $"{course.Code}: {course.LastStateChange}.");
        }
        else
        {
            Console.WriteLine("Cancelled.");
        }
    }

    private static string Truncate(string value, int max) =>
        value.Length <= max ? value : value[..(max - 1)] + "…";

    // =========================================================================
    // Startup helpers
    // =========================================================================

    // Load catalogue via Adapter, then attach the Composite hierarchy.
    private void Bootstrap(string csvPath)
    {
        _platform.LoadCourses(new CsvCourseAdapter(csvPath));
        _platform.SetHierarchy(BuildHierarchy());
        Console.WriteLine("Loaded " + _platform.Catalogue.Count + " courses.");
    }

    // Builds University → Faculty → Department → Course Composite tree
    // so Admin can count seats recursively (e.g. Faculty of Science).
    private Department BuildHierarchy()
    {
        Course Get(string code) => _platform.GetCourse(code);

        var cs = new Department("Computer Science");
        cs.Add(Get("CS101"));
        cs.Add(Get("CS201"));
        cs.Add(Get("CS301"));

        var math = new Department("Mathematics");
        math.Add(Get("MATH101"));
        math.Add(Get("MATH201"));

        var physics = new Department("Physics");
        physics.Add(Get("PHYS101"));

        var science = new Department("Faculty of Science");
        science.Add(cs);
        science.Add(math);
        science.Add(physics);

        var business = new Department("Faculty of Business");
        business.Add(Get("BUS101"));
        business.Add(Get("BUS210"));

        var university = new Department("University");
        university.Add(science);
        university.Add(business);
        return university;
    }

    // Seeds demo student accounts with passwords and completed course HashSets.
    private void SeedDemoStudents()
    {
        _platform.RegisterStudent("S1001", "Kelvin Idoko", new[] { "CS101", "MATH101" }, "kelvin123");
        _platform.RegisterStudent("S1002", "Hassana Abdullahi", new[] { "CS101" }, "hassana123");
        _platform.RegisterStudent("S1003", "Sahasri Nunemuntala", Array.Empty<string>(), "sahasri123");
        _platform.RegisterStudent("S1004", "Parth Patel", new[] { "CS101", "CS201", "MATH101" }, "parth123");
        _platform.RegisterStudent("S1005", "Brian Ano-os", new[] { "BUS101" }, "brian123");
    }

    // Finds data/courses.csv from args, output folder, or project root.
    private static string ResolveCsvPath(string[] args)
    {
        if (args.Length > 0 && File.Exists(args[0]))
            return args[0];

        string[] candidates =
        {
            Path.Combine(AppContext.BaseDirectory, "data", "courses.csv"),
            Path.Combine(Directory.GetCurrentDirectory(), "data", "courses.csv"),
            Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "data", "courses.csv")),
            Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), "..", "..", "data", "courses.csv"))
        };

        foreach (string path in candidates)
        {
            if (File.Exists(path))
                return path;
        }

        throw new FileNotFoundException("Could not find data/courses.csv");
    }
}
