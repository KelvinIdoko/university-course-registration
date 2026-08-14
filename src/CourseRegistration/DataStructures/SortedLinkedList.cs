namespace CourseRegistration.DataStructures;

// DATA STRUCTURE: Sorted singly linked list (custom implementation — not List<T>).
//
// Used for each student's timetable, ordered by day then start time.
// Because Insert keeps the list sorted, schedule conflicts can be found by
// comparing each node only with its immediate neighbour (FindAdjacentConflicts).
public sealed class SortedLinkedList<T> : IEnumerable<T>
{
    // One node = one timetable entry + pointer to the next entry.
    private sealed class Node
    {
        public T Value { get; set; }
        public Node? Next { get; set; }

        public Node(T value) => Value = value;
    }

    private Node? _head;                       // earliest day/time (front of list)
    private readonly Comparison<T> _comparison; // caller-supplied sort rule
    private int _count;

    public SortedLinkedList(Comparison<T> comparison)
    {
        _comparison = comparison ?? throw new ArgumentNullException(nameof(comparison));
    }

    public int Count => _count;

    // Inserts an item in sorted order (walks from the head until the correct spot).
    // Time complexity: O(n) — acceptable for a small student timetable.
    public void Insert(T item)
    {
        ArgumentNullException.ThrowIfNull(item);
        var node = new Node(item);

        // Case 1: empty list, or new item belongs at the front.
        if (_head is null || _comparison(item, _head.Value) < 0)
        {
            node.Next = _head;
            _head = node;
            _count++;
            return;
        }

        // Case 2: walk until we find the correct insertion spot, then splice in.
        Node current = _head;
        while (current.Next is not null && _comparison(item, current.Next.Value) >= 0)
            current = current.Next;

        node.Next = current.Next;
        current.Next = node;
        _count++;
    }

    // Removes the first matching item (used when a student drops a course).
    public bool Remove(T item)
    {
        if (_head is null) return false;

        // Removing the head is a special case (update _head pointer).
        if (EqualityComparer<T>.Default.Equals(_head.Value, item))
        {
            _head = _head.Next;
            _count--;
            return true;
        }

        // Otherwise unlink the matching node from the middle/end of the chain.
        Node current = _head;
        while (current.Next is not null)
        {
            if (EqualityComparer<T>.Default.Equals(current.Next.Value, item))
            {
                current.Next = current.Next.Next;
                _count--;
                return true;
            }
            current = current.Next;
        }

        return false;
    }

    public bool Contains(T item)
    {
        foreach (var value in this)
        {
            if (EqualityComparer<T>.Default.Equals(value, item))
                return true;
        }
        return false;
    }

    // Conflict detection: compare each node with its immediate neighbour only.
    // Example: Mon 9–10 and Mon 9:30–10:30 sit next to each other after sorting → overlap found in one pass.
    public List<(T Left, T Right)> FindAdjacentConflicts(Func<T, T, bool> conflictPredicate)
    {
        var conflicts = new List<(T, T)>();
        Node? current = _head;
        while (current?.Next is not null)
        {
            if (conflictPredicate(current.Value, current.Next.Value))
                conflicts.Add((current.Value, current.Next.Value));
            current = current.Next;
        }
        return conflicts;
    }

    // Supports foreach over the timetable in sorted order.
    public IEnumerator<T> GetEnumerator()
    {
        Node? current = _head;
        while (current is not null)
        {
            yield return current.Value;
            current = current.Next;
        }
    }

    System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
}
