using CourseRegistration.Models;

namespace CourseRegistration.Patterns.Adapter;

// ADAPTER PATTERN — Target interface.
//
// The rest of the application depends only on this contract.
// It never reads CSV (or any other format) directly.
public interface ICourseDataSource
{
    // Returns modern Course objects ready for the catalogue Dictionary.
    IEnumerable<Course> LoadCourses();
}
