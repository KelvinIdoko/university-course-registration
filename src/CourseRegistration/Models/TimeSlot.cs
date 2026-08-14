namespace CourseRegistration.Models;

// Day + start/end time for a course meeting.
//
// Used by:
// - SortedLinkedList comparison (order timetable by day, then start time)
// - Overlaps() for schedule conflict detection
public sealed class TimeSlot : IComparable<TimeSlot>
{
    public DayOfWeek Day { get; }
    public TimeOnly Start { get; }
    public TimeOnly End { get; }

    public TimeSlot(DayOfWeek day, TimeOnly start, TimeOnly end)
    {
        if (end <= start)
            throw new ArgumentException("End time must be after start time.", nameof(end));

        Day = day;
        Start = start;
        End = end;
    }

    // Two slots conflict only if they share the same day AND their time ranges overlap.
    // Half-open style: touching edges (e.g. 10:00–11:00 and 11:00–12:00) do not overlap.
    public bool Overlaps(TimeSlot other)
    {
        if (Day != other.Day)
            return false;

        // Standard interval overlap: A.start < B.end AND B.start < A.end
        return Start < other.End && other.Start < End;
    }

    // Ordering used by the sorted linked list: day first, then start time.
    public int CompareTo(TimeSlot? other)
    {
        if (other is null) return 1;
        int dayCompare = Day.CompareTo(other.Day);
        if (dayCompare != 0) return dayCompare;
        return Start.CompareTo(other.Start);
    }

    public override string ToString() => $"{Day} {Start:HH:mm}-{End:HH:mm}";
}
