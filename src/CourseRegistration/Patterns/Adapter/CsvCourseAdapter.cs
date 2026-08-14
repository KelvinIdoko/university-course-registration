using CourseRegistration.Models;

namespace CourseRegistration.Patterns.Adapter;

// ADAPTER PATTERN — Adapter class.
//
// Converts legacy pipe-delimited CSV rows into the application's Course objects.
//
// Flow:
// Outside world (legacy CSV)
// ↓  ParseLegacyLine → LegacyCourseRecord (adaptee shape)
// ↓  Adapt() maps fields / types
// Course (modern app model) → stored in Dictionary catalogue
public sealed class CsvCourseAdapter : ICourseDataSource
{
    private readonly string _csvPath;

    public CsvCourseAdapter(string csvPath)
    {
        if (string.IsNullOrWhiteSpace(csvPath))
            throw new ArgumentException("CSV path is required.", nameof(csvPath));
        _csvPath = csvPath;
    }

    // Reads the CSV file and returns fully built Course objects.
    public IEnumerable<Course> LoadCourses()
    {
        if (!File.Exists(_csvPath))
            throw new FileNotFoundException("Legacy course CSV not found.", _csvPath);

        var courses = new List<Course>();
        string[] lines = File.ReadAllLines(_csvPath);

        foreach (string raw in lines)
        {
            string line = raw.Trim();
            // Skip blanks, comments (#...), and header rows.
            if (string.IsNullOrWhiteSpace(line) || line.StartsWith('#') || IsHeader(line))
                continue;

            LegacyCourseRecord legacy = ParseLegacyLine(line);
            courses.Add(Adapt(legacy)); // <-- actual adaptation step
        }

        return courses;
    }

    // Maps legacy fields → Course properties (the heart of the Adapter pattern).
    // Parses capacity, weekday, times, and semicolon-separated prerequisites.
    public static Course Adapt(LegacyCourseRecord record)
    {
        if (!int.TryParse(record.MaxStudents, out int capacity))
            throw new FormatException($"Invalid capacity '{record.MaxStudents}' for {record.CourseCode}.");

        DayOfWeek day = ParseDay(record.Weekday);
        TimeOnly start = TimeOnly.Parse(record.BeginTime);
        TimeOnly end = TimeOnly.Parse(record.FinishTime);

        // Prerequisites in CSV are separated by ';' e.g. CS101;MATH101
        IEnumerable<string> prereqs = string.IsNullOrWhiteSpace(record.RequiredCourses)
            ? Enumerable.Empty<string>()
            : record.RequiredCourses.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        return new Course(
            record.CourseCode,
            record.CourseName,
            capacity,
            new TimeSlot(day, start, end),
            prereqs);
    }

    // Legacy format: CODE|NAME|MAX|WEEKDAY|BEGIN|FINISH|PREREQ1;PREREQ2
    private static LegacyCourseRecord ParseLegacyLine(string line)
    {
        string[] parts = line.Split('|');
        if (parts.Length < 6)
            throw new FormatException($"Malformed legacy CSV row: {line}");

        return new LegacyCourseRecord
        {
            CourseCode = parts[0].Trim(),
            CourseName = parts[1].Trim(),
            MaxStudents = parts[2].Trim(),
            Weekday = parts[3].Trim(),
            BeginTime = parts[4].Trim(),
            FinishTime = parts[5].Trim(),
            RequiredCourses = parts.Length > 6 ? parts[6].Trim() : string.Empty
        };
    }

    private static bool IsHeader(string line) =>
        line.StartsWith("COURSE_CODE", StringComparison.OrdinalIgnoreCase)
        || line.StartsWith("CODE|", StringComparison.OrdinalIgnoreCase);

    private static DayOfWeek ParseDay(string weekday) =>
        weekday.Trim().ToLowerInvariant() switch
        {
            "mon" or "monday" => DayOfWeek.Monday,
            "tue" or "tues" or "tuesday" => DayOfWeek.Tuesday,
            "wed" or "wednesday" => DayOfWeek.Wednesday,
            "thu" or "thur" or "thurs" or "thursday" => DayOfWeek.Thursday,
            "fri" or "friday" => DayOfWeek.Friday,
            "sat" or "saturday" => DayOfWeek.Saturday,
            "sun" or "sunday" => DayOfWeek.Sunday,
            _ => throw new FormatException($"Unknown weekday '{weekday}'.")
        };
}
