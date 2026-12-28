using Godot;
using System.Collections.Generic;

public partial class FloorProgress : Node
{
    [Export(PropertyHint.Range, "1,64")] public int RequiredRooms = 3;
    [Export(PropertyHint.Range, "1,4")] public int Floor = 1;
    // Only floor IDs survive a scene change. Retrying rolls back this floor.
    private static readonly HashSet<int> Shards = new();
    public int Fragments => Shards.Count;
    public bool HasShard => Shards.Contains(Floor);

    public override void _EnterTree() => Shards.RemoveWhere(number => number >= Floor);

    public void CollectShard()
    {
        if (Floor <= 3 && Shards.Add(Floor)) EmitSignal(SignalName.Updated);
    }

    [Signal] public delegate void UpdatedEventHandler();
    public int ClearedRooms => _cleared.Count;
    public RoomEncounter Current { get; private set; }
    private readonly HashSet<RoomEncounter> _cleared = new();

    public override void _Ready()
    {
        foreach (var node in GetParent().FindChildren("*", "Node3D", true, false))
        {
            if (node is not RoomEncounter room) continue;
            Current ??= room;
            room.Progress += _ => UpdateRoom(room);
            if (room.IsCleared) UpdateRoom(room);
        }
    }

    private void UpdateRoom(RoomEncounter room)
    {
        Current = room;
        if (room.IsCleared) _cleared.Add(room);
        EmitSignal(SignalName.Updated);
    }
}
