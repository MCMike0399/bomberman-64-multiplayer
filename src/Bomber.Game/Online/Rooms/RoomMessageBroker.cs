using Burbuja.Realtime.Abstractions;

namespace Bomber.Game.Online.Rooms;

/// <summary>Reliable server messages and bounded catch-up for one room.</summary>
internal sealed class RoomMessageBroker
{
    private const int Capacity = 32;
    private readonly Queue<Message> _history = new();
    private long _sequence;

    private sealed record Message(long Id, DateTimeOffset At, string Code, DateTimeOffset? Deadline);
    private static object ToWire(Message message, DateTimeOffset now) => new
    {
        id = message.Id,
        at = message.At.ToUnixTimeMilliseconds(),
        kind = "system",
        code = message.Code,
        args = message.Deadline is { } deadline
            ? new { remainingMs = Math.Max(0L, (long)(deadline - now).TotalMilliseconds) }
            : null,
    };

    public void Post(ISessionContext room, string code, DateTimeOffset? deadline = null)
    {
        var message = new Message(++_sequence, room.Now, code, deadline);
        if (_history.Count == Capacity) _history.Dequeue();
        _history.Enqueue(message);
        room.Broadcast("room.message", ToWire(message, room.Now));
    }

    public void SendHistory(ISessionContext room, string playerId)
    {
        if (_history.Count == 0) return;
        var now = room.Now;
        room.Send(playerId, "room.messages", new { messages = _history.Select(message => ToWire(message, now)).ToArray() });
    }
}
