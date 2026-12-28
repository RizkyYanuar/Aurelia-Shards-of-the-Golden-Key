using Godot;

public partial class RoomEncounter : Node3D
{
    [Export] public PackedScene EnemyScene;
    [Export(PropertyHint.Range, "1,64")] public int Count = 8;
    [Export] public Vector2 RoomSize = new(48,48);
    [Export] public string RoomName = "Guard Hall";
    [Signal] public delegate void ProgressEventHandler(int defeated);
    public int Defeated { get; private set; }

    public bool IsCleared => Defeated >= Count;

    public bool Contains(Vector3 world)
    {
        var p = ToLocal(world);
        return Mathf.Abs(p.X) < RoomSize.X/2 && Mathf.Abs(p.Z) < RoomSize.Y/2
            && p.Y > 0 && p.Y < 4;
    }

    public override void _Ready()
    {
        // Shuffle cells without replacement. Jitter only in the middle half.
        int columns = Mathf.CeilToInt(Mathf.Sqrt(Count * RoomSize.X / RoomSize.Y));
        int rows = Mathf.CeilToInt((float)Count / columns);
        var cells = new Godot.Collections.Array<Vector2>();
        for (int x=0; x<columns; x++)
            for (int z=0; z<rows; z++)
                cells.Add(new Vector2(x+0.5f,z+0.5f));
        cells.Shuffle();
        var size = RoomSize / new Vector2(columns,rows);
        for (int i=0; i<Count; i++)
        {
            var offset = new Vector2(GD.Randf()-0.5f, GD.Randf()-0.5f) * 0.5f;
            var p = (cells[i]+offset)*size - RoomSize/2;
            var enemy = EnemyScene.Instantiate<EnemyBody>();
            enemy.Position = new Vector3(p.X,0,p.Y);
            enemy.Died += () => EmitSignal(SignalName.Progress, ++Defeated);
            AddChild(enemy);
        }
    }
}
