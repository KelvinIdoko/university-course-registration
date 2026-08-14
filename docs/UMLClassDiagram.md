# UML Class Diagram

Primary relationships for the Course Registration & Scheduling Platform.

```mermaid
classDiagram
    direction TB

    class ICatalogueComponent {
        <<interface>>
        +Name: string
        +CountTotalSeats() int
        +CountEnrolledSeats() int
        +GetAllCourses() Course[*]
        +Describe(indent) string
    }

    class Department {
        -children: List~ICatalogueComponent~
        +Add(component)
        +Remove(component) bool
    }

    class Course {
        +Code: string
        +Title: string
        +Capacity: int
        +EnrolmentCount: int
        +Schedule: TimeSlot
        +Prerequisites: HashSet~string~
        +Waitlist: Queue~Student~
        +EnrolledStudents: List~Student~
        -state: ISectionState
        +Register(student) RegistrationResult
        +CloseRegistration()
        +ReopenRegistration()
    }

    class ISectionState {
        <<interface>>
        +Name: string
        +Register(section, student) RegistrationResult
    }

    class OpenState
    class FullState
    class ClosedState

    class Student {
        +Id: string
        +Name: string
        +CompletedCourses: HashSet~string~
        +Timetable: SortedLinkedList~Course~
        +RegistrationHistory: Stack~RegistrationAction~
        +MeetsPrerequisites(course) bool
        +DetectConflicts() List
    }

    class TimeSlot {
        +Day: DayOfWeek
        +Start: TimeOnly
        +End: TimeOnly
        +Overlaps(other) bool
    }

    class RegistrationAction {
        +Type: RegistrationActionType
        +CourseCode: string
        +Timestamp: DateTime
    }

    class SortedLinkedList~T~ {
        +Insert(item)
        +Remove(item) bool
        +FindAdjacentConflicts(predicate) List
    }

    class ICourseDataSource {
        <<interface>>
        +LoadCourses() Course[*]
    }

    class CsvCourseAdapter {
        -csvPath: string
        +LoadCourses() Course[*]
        +Adapt(record)$ Course
    }

    class LegacyCourseRecord {
        +CourseCode: string
        +CourseName: string
        +MaxStudents: string
        +Weekday: string
        +BeginTime: string
        +FinishTime: string
        +RequiredCourses: string
    }

    class AbstractReport {
        <<abstract>>
        +Generate() string
        #GenerateHeader() string
        #GenerateBody()* string
        #GenerateFooter() string
    }

    class EnrolmentReport
    class WaitlistReport

    class RegistrationPlatform {
        -catalogue: Dictionary~string,Course~
        -students: Dictionary~string,Student~
        -rootHierarchy: Department
        +LoadCourses(source)
        +RegisterForCourse(studentId, code) RegistrationResult
        +DropCourse(studentId, code) RegistrationResult
        +UndoLastAction(studentId) RegistrationResult
        +SearchCourses(query) List~Course~
        +GenerateEnrolmentReport() string
        +GenerateWaitlistReport() string
    }

    ICatalogueComponent <|.. Department : Composite
    ICatalogueComponent <|.. Course : Leaf
    Department o--> ICatalogueComponent : children

    ISectionState <|.. OpenState
    ISectionState <|.. FullState
    ISectionState <|.. ClosedState
    Course o--> ISectionState : state
    OpenState ..> Course : enrolls
    FullState ..> Course : waitlists
    ClosedState ..> Course : rejects

    Course --> TimeSlot
    Course --> Student : waitlist / enrolled
    Student --> SortedLinkedList~T~
    Student --> RegistrationAction : history stack
    Student --> Course : timetable nodes

    ICourseDataSource <|.. CsvCourseAdapter : Adapter
    CsvCourseAdapter ..> LegacyCourseRecord : adaptee DTO
    CsvCourseAdapter ..> Course : creates

    AbstractReport <|-- EnrolmentReport : Template Method
    AbstractReport <|-- WaitlistReport
    AbstractReport o--> Course : catalogue

    RegistrationPlatform o--> Course : Dictionary catalogue
    RegistrationPlatform o--> Student
    RegistrationPlatform o--> Department
    RegistrationPlatform ..> ICourseDataSource
    RegistrationPlatform ..> AbstractReport
```

## Pattern mapping (for viva / marking)

| Pattern | Key types |
|---------|-----------|
| Composite | `ICatalogueComponent`, `Department`, `Course` |
| State | `ISectionState`, `OpenState`, `FullState`, `ClosedState`, `Course` |
| Adapter | `ICourseDataSource`, `CsvCourseAdapter`, `LegacyCourseRecord` |
| Template Method | `AbstractReport`, `EnrolmentReport`, `WaitlistReport` |

## Sequence sketch — Register for course

```mermaid
sequenceDiagram
    actor User
    participant UI as ConsoleApplication
    participant P as RegistrationPlatform
    participant S as Student
    participant C as Course
    participant St as ISectionState

    User->>UI: Register CS201
    UI->>P: RegisterForCourse(S1001, CS201)
    P->>S: MeetsPrerequisites(course)
    S-->>P: true (IsSubsetOf)
    P->>C: Register(student)
    C->>St: Register(section, student)
    alt Open
        St-->>C: EnrollStudent
        P->>S: Timetable.Insert + History.Push(Add)
    else Full
        St-->>C: Waitlist.Enqueue
        P->>S: History.Push(Add)
    else Closed
        St-->>P: RejectedClosed
    end
    P-->>UI: RegistrationResult
    UI-->>User: Message (+ conflict warning)
```
