namespace Bomber.Game.Online.Rooms;

/// <summary>Operational lobby transitions, separate from real-time frames and match results.</summary>
public sealed record LobbyTrace(Action<LobbyEvent> Write);

public readonly record struct LobbyEvent(string Event, string RoomId, string Kind, string Policy, string? Authority,
    int Match, int Connected, int? OwnerSlot, int? AuthoritySlot, int? AffectedSlot, string? Reason, long? WaitMilliseconds);
