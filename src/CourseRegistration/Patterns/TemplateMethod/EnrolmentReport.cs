using System.Text;
using CourseRegistration.Models;

namespace CourseRegistration.Patterns.TemplateMethod;

// TEMPLATE METHOD — concrete report #1.
// Only the body (enrolment table + totals) is customized here;
// header/footer come from AbstractReport.Generate().
public sealed class EnrolmentReport : AbstractReport
{
    public EnrolmentReport(IReadOnlyDictionary<string, Course> catalogue) : base(catalogue) { }

    protected override string ReportTitle => "Enrolment Report";

    protected override string GenerateBody()
    {
        var sb = new StringBuilder();
        sb.AppendLine($"{"Code",-10} {"Title",-28} {"Enrolled",10} {"Capacity",10} {"State",8}");

        foreach (Course course in Catalogue.Values.OrderBy(c => c.Code))
        {
            sb.AppendLine(
                $"{course.Code,-10} {Truncate(course.Title, 28),-28} {course.EnrolmentCount,10} {course.Capacity,10} {course.StateName,8}");
        }

        int totalEnrolled = Catalogue.Values.Sum(c => c.EnrolmentCount);
        int totalCapacity = Catalogue.Values.Sum(c => c.Capacity);
        sb.AppendLine();
        sb.Append($"TOTAL ENROLLED: {totalEnrolled} / {totalCapacity} seats");
        return sb.ToString();
    }

    private static string Truncate(string value, int max) =>
        value.Length <= max ? value : value[..(max - 1)] + "…";
}
