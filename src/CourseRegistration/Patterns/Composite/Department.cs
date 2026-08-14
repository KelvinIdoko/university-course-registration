using CourseRegistration.Models;

namespace CourseRegistration.Patterns.Composite;

// COMPOSITE PATTERN — Composite node.
//
// A Department can contain other Departments OR Courses (leaves).
// Recursive methods roll up seat counts for faculties, e.g.
// "count all seats in the Faculty of Science".
//
// DATA STRUCTURE used for children: List<ICatalogueComponent>.
public sealed class Department : ICatalogueComponent
{
    // Children may be Departments or Courses — that is the point of Composite.
    private readonly List<ICatalogueComponent> _children = new();

    public string Name { get; }

    public Department(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Department name is required.", nameof(name));
        Name = name.Trim();
    }

    public IReadOnlyList<ICatalogueComponent> Children => _children;

    // Adds a child department or course leaf (ignores duplicates).
    public void Add(ICatalogueComponent component)
    {
        ArgumentNullException.ThrowIfNull(component);
        if (!_children.Contains(component))
            _children.Add(component);
    }

    public bool Remove(ICatalogueComponent component) => _children.Remove(component);

    // Recursion: ask every child, then sum the answers (leaf Course returns its own Capacity).
    public int CountTotalSeats() => _children.Sum(c => c.CountTotalSeats());

    public int CountEnrolledSeats() => _children.Sum(c => c.CountEnrolledSeats());

    public int CountAvailableSeats() => _children.Sum(c => c.CountAvailableSeats());

    public IEnumerable<Course> GetAllCourses() => _children.SelectMany(c => c.GetAllCourses());

    // Prints this node, then recursively prints each child indented one level deeper.
    public string Describe(int indent = 0)
    {
        string pad = new(' ', indent * 2);
        var lines = new List<string>
        {
            $"{pad}+ [Department] {Name} — seats {CountEnrolledSeats()}/{CountTotalSeats()}"
        };
        lines.AddRange(_children.Select(child => child.Describe(indent + 1)));
        return string.Join(Environment.NewLine, lines);
    }

    public override string ToString() => Name;
}
