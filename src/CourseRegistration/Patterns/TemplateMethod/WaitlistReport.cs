using System.Text;
using CourseRegistration.Models;

namespace CourseRegistration.Patterns.TemplateMethod;

// TEMPLATE METHOD — concrete report #2.
// Body lists every non-empty waitlist and the students waiting in Queue order.
public sealed class WaitlistReport : AbstractReport
{
    public WaitlistReport(IReadOnlyDictionary<string, Course> catalogue) : base(catalogue) { }

    protected override string ReportTitle => "Waitlist Report";

    protected override string GenerateBody()
    {
        var sb = new StringBuilder();
        var waitlisted = Catalogue.Values
            .Where(c => c.Waitlist.Count > 0)
            .OrderBy(c => c.Code)
            .ToList();

        if (waitlisted.Count == 0)
        {
            sb.Append("No students currently on any waitlist.");
            return sb.ToString();
        }

        foreach (Course course in waitlisted)
        {
            sb.AppendLine($"{course.Code} ({course.Title}) — waitlist size: {course.Waitlist.Count}");
            int position = 1;
            // Queue enumerates in FIFO order (front of queue = position 1).
            foreach (Student student in course.Waitlist)
            {
                sb.AppendLine($"  {position,2}. {student.Id} - {student.Name}");
                position++;
            }
            sb.AppendLine();
        }

        return sb.ToString().TrimEnd();
    }
}
