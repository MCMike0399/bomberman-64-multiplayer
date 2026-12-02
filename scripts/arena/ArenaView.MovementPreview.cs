using System.Diagnostics;
using System.Text.Json;
using Bomber.Client.Sessions;
using Bomber.Game.Matches;
using Bomber.Game.Simulation.Stages;
using Bomber.Game.Simulation.State;
using Godot;

namespace BlastCircuit.Arena;

public partial class ArenaView
{
    private string? _previewPlayer;
    private int _previewGeneration;
    private PlayerInput _previewInput;
    private InputSendObservation? _previewSend;
    private long _previewAcknowledgment, _previewSnapshotAt;
    private Vector3 _previewOffset;
    private Vector3? _previewBase;
    private readonly List<(Vector2 Center, float Radius)> _previewBlasts = [];

    internal void ObserveMovementPreview(string? player, int generation, PlayerInput input, InputSendObservation? send)
    {
        string? key = player is null ? null : "p:" + player;
        if (key != _previewPlayer || generation != _previewGeneration)
            ClearMovementPreview();
        _previewPlayer = key;
        _previewGeneration = generation;
        _previewInput = input;
        _previewSend = send;
    }

    private void ClearMovementPreview()
    {
        _previewSnapshotAt = 0;
        _previewOffset = Vector3.Zero;
        _previewBase = null;
        _previewBlasts.Clear();
    }

    private void ObserveMovementPreviewState(JsonElement state)
    {
        if (_previewPlayer is null) return;
        _previewSnapshotAt = 0;
        _previewBlasts.Clear();
        if (_stage != BlastStages.RockGarden || state.GetProperty("phase").GetInt32() != (int)RoundPhase.Fight) return;
        foreach (var blast in state.GetProperty("hazards").EnumerateArray())
            _previewBlasts.Add((new(F(blast, "x"), F(blast, "z")), F(blast, "r")));
        foreach (var player in state.GetProperty("players").EnumerateArray())
        {
            if ("p:" + player.GetProperty("id").GetString() != _previewPlayer) continue;
            if (player.GetProperty("alive").GetBoolean() && !player.GetProperty("ghost").GetBoolean() &&
                !player.GetProperty("stunned").GetBoolean() && !player.GetProperty("airborne").GetBoolean() &&
                player.GetProperty("carrying").ValueKind == JsonValueKind.Null &&
                player.GetProperty("carriedBy").ValueKind == JsonValueKind.Null &&
                player.GetProperty("statusEffect").GetString() == "none" &&
                F(player, "kickWindup") == 0 && F(player, "kickRecovery") == 0 &&
                F(player, "y") == 0 && player.GetProperty("ack") is { ValueKind: JsonValueKind.Number } ack &&
                ack.TryGetInt64(out _previewAcknowledgment))
                _previewSnapshotAt = Stopwatch.GetTimestamp();
            return;
        }
    }

    internal Vector3? RenderedPlayerPosition(string id) =>
        _entities.TryGetValue("p:" + id, out var node) ? node.Position : null;

    private Vector3 PreviewMovement(Vector3 interpolated, Vector3 authority, float dt)
    {
        if (_terrain is null)
        {
            ClearMovementPreview();
            return interpolated;
        }
        var lead = LocalMovementPreview.Offset(_previewInput, _previewGeneration, _previewAcknowledgment,
            _previewSend, _previewSnapshotAt, Stopwatch.GetTimestamp());
        foreach (var (center, radius) in _previewBlasts)
        {
            var start = new Vector2(authority.X, authority.Z);
            float clearance = radius + .7f;
            if (start.DistanceSquaredTo(center) <= clearance * clearance)
            {
                lead = System.Numerics.Vector2.Zero;
                break;
            }
        }
        Vector3 advance = _previewBase is { } previous ? interpolated - previous : Vector3.Zero;
        _previewBase = interpolated;
        var reconciled = LocalMovementPreview.Reconcile(new(_previewOffset.X, _previewOffset.Z), lead,
            new(advance.X, advance.Z), dt);
        _previewOffset = new(reconciled.X, 0, reconciled.Y);
        if (_previewOffset == Vector3.Zero) return interpolated;
        if (!Allowed(_previewOffset))
        {
            float safe = 0;
            if (Allowed(Vector3.Zero))
            {
                float blocked = 1;
                for (int i = 0; i < 5; i++)
                {
                    float candidate = (safe + blocked) * .5f;
                    if (Allowed(_previewOffset * candidate)) safe = candidate;
                    else blocked = candidate;
                }
            }
            _previewOffset *= safe;
        }
        return interpolated + _previewOffset;

        bool Allowed(Vector3 offset) => ClearPreviewPath(interpolated, interpolated + offset) &&
            ClearPreviewPath(authority, authority + offset);
    }

    private bool ClearPreviewPath(Vector3 from, Vector3 to)
    {
        const float margin = .4f;
        var layout = _terrain!.Layout;
        for (int z = Mathf.FloorToInt(Math.Min(from.Z, to.Z) - margin); z <= Mathf.FloorToInt(Math.Max(from.Z, to.Z) + margin); z++)
        for (int x = Mathf.FloorToInt(Math.Min(from.X, to.X) - margin); x <= Mathf.FloorToInt(Math.Max(from.X, to.X) + margin); x++)
        {
            var cell = layout.At(x, z);
            if (cell.Kind != CellKind.Floor || cell.Tier != 0 || _blocks.ContainsKey(z * layout.Width + x))
                return false;
        }
        // Use conservative clearance around the entire short path for dynamic objects.
        foreach (var (id, point) in _targets)
            if (id != _previewPlayer && (id.StartsWith("p:", StringComparison.Ordinal) || id.StartsWith("b:", StringComparison.Ordinal)) &&
                (point.DistanceSquaredTo(from) < 1.44f || point.DistanceSquaredTo(to) < 1.44f))
                return false;
        return true;
    }
}
