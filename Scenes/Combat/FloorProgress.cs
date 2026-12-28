using Godot;
using System.Collections.Generic;

public partial class FloorProgress : Node
{
    [Export(PropertyHint.Range, "1,64")] public int RequiredRooms = 3;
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
