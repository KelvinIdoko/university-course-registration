namespace CourseRegistration.Patterns.Adapter;

// ADAPTER PATTERN — Adaptee / legacy DTO.
//
// Field names match the old CSV columns, NOT our Course class properties.
// Example CSV row:
// CS201|Data Structures|3|Tuesday|11:00|12:30|CS101
public sealed class LegacyCourseRecord
{
    public string CourseCode { get; init; } = string.Empty;
    public string CourseName { get; init; } = string.Empty;
    public string MaxStudents { get; init; } = string.Empty;
    public string Weekday { get; init; } = string.Empty;
    public string BeginTime { get; init; } = string.Empty;
    public string FinishTime { get; init; } = string.Empty;

    // Semicolon-separated prerequisite codes from the CSV (e.g. "CS101;MATH101").
    public string RequiredCourses { get; init; } = string.Empty;
}
