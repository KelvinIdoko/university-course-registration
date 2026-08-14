using System.Text;
using CourseRegistration.Models;

namespace CourseRegistration.Patterns.TemplateMethod;

// TEMPLATE METHOD PATTERN — Abstract class.
//
// Generate() is the fixed algorithm / skeleton that subclasses must not reorder:
// header → body → footer
//
// Subclasses only customize ReportTitle and GenerateBody().
// Shared framing (header/footer style) stays in this base class.
public abstract class AbstractReport
{
    protected IReadOnlyDictionary<string, Course> Catalogue { get; }

    protected AbstractReport(IReadOnlyDictionary<string, Course> catalogue)
    {
        Catalogue = catalogue ?? throw new ArgumentNullException(nameof(catalogue));
    }

    // Template method — do NOT override in subclasses.
    // Locks the report structure so all reports look consistent.
    public string Generate()
    {
        var sb = new StringBuilder();
        sb.AppendLine(GenerateHeader());          // step 1 — shared
        sb.AppendLine(new string('-', 60));
        sb.AppendLine(GenerateBody());            // step 2 — customized by subclass
        sb.AppendLine(new string('-', 60));
        sb.Append(GenerateFooter());              // step 3 — shared
        return sb.ToString();
    }

    protected virtual string GenerateHeader() =>
        $"{ReportTitle} — Generated {DateTime.Now:yyyy-MM-dd HH:mm}";

    protected abstract string ReportTitle { get; }

    // Subclasses MUST provide their own body content.
    protected abstract string GenerateBody();

    protected virtual string GenerateFooter() =>
        $"End of report | Courses listed: {Catalogue.Count}";
}
