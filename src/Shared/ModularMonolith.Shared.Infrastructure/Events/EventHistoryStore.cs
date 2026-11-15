namespace ModularMonolith.Shared.Infrastructure.Events;

public record EventLogEntry(
    Guid EventId,
    string EventType,
    string PayloadJson,
    DateTime TimestampUtc,
    List<string> HandlersExecuted
);

public interface IEventHistoryStore
{
    void AddEntry(EventLogEntry entry);
    IReadOnlyList<EventLogEntry> GetRecentEntries(int count = 50);
}

public class InMemoryEventHistoryStore : IEventHistoryStore
{
    private readonly List<EventLogEntry> _entries = new();
    private readonly object _lock = new();

    public void AddEntry(EventLogEntry entry)
    {
        lock (_lock)
        {
            _entries.Insert(0, entry);
            if (_entries.Count > 200)
            {
                _entries.RemoveAt(_entries.Count - 1);
            }
        }
    }

    public IReadOnlyList<EventLogEntry> GetRecentEntries(int count = 50)
    {
        lock (_lock)
        {
            return _entries.Take(count).ToList();
        }
    }
}
