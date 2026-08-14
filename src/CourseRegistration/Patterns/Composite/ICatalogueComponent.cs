using CourseRegistration.Models;

namespace CourseRegistration.Patterns.Composite;

// COMPOSITE PATTERN — Component (common interface).
//
// Both Department (composite) and Course (leaf) implement this interface so
// clients can call CountTotalSeats() / Describe() on either type without
// knowing which concrete type they have.
public interface ICatalogueComponent
{
    string Name { get; }

    // Total seat capacity under this node (leaf = own capacity; composite = sum of children).
    int CountTotalSeats();

    // Currently enrolled seats under this node.
    int CountEnrolledSeats();

    // Seats still available under this node.
    int CountAvailableSeats();

    // Flattens the subtree into individual Course leaves.
    IEnumerable<Course> GetAllCourses();

    // Indented text tree for console display.
    string Describe(int indent = 0);
}
