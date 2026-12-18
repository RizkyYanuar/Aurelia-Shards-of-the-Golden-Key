using Godot;

[Tool]
public partial class CorridorGenerator : Node3D
{
	public enum LayoutType { Straight, TurnRight, TurnLeft, Tee, Cross }
	[Export] public LayoutType Layout;
	[Export(PropertyHint.Range, "3,64")] public int LengthTiles = 3;
	[Export(PropertyHint.Range, "1,32")] public int BranchTiles = 2;
	[Export(PropertyHint.Range, "1,4")] public int WallLevels = 1;
	[Export] public bool GenerateCorridor
	{
		get => false;
		set
		{
			if (value && Engine.IsEditorHint() && IsInsideTree() && GetTree().EditedSceneRoot == this)
				Rebuild();
		}
	}

	public void Rebuild()
	{
		if (LengthTiles < 3 || BranchTiles < 1 || WallLevels < 1) return;
		var floor = GetNode<GridMap>("GridMapLantai");
		var walls = GetNode<GridMap>("GridMapDinding");
		var body = GetNode<StaticBody3D>("CorridorCollision");
		var ports = GetNode<Node3D>("Connectors");
		floor.Clear();
		walls.Clear();
		foreach (var parent in new Node[] { body, ports })
			foreach (var child in parent.GetChildren())
			{
				parent.RemoveChild(child);
				child.QueueFree();
			}

		// Integer tile (x,row) has world center (4*x, 0, -4*row-2).
		int junction = Layout == LayoutType.Cross ? LengthTiles/2 : LengthTiles-1;
		bool through = Layout is LayoutType.Straight or LayoutType.Cross;
		bool west = Layout is LayoutType.TurnLeft or LayoutType.Tee or LayoutType.Cross;
		bool east = Layout is LayoutType.TurnRight or LayoutType.Tee or LayoutType.Cross;
		float h = WallLevels*4.5f;
		int length = 4*LengthTiles;
		int line = -4*junction-2;
		for (int row = 0; row < LengthTiles; row++) Tile(0, row);
		Slab("Main", 0, -length/2, 4, length);
		Port("Entrance", 0, 0, Mathf.Pi);
		if (through) Port("Exit", 0, -length, 0);
		else Wall("End", 0, -length, 1, false);

		foreach (int side in new[] { -1, 1 })
		{
			string label = side < 0 ? "West" : "East";
			if (!(side < 0 ? west : east))
			{
				Wall(label, side*2, -length/2, LengthTiles, true);
				continue;
			}
			Wall(label+"Near", side*2, -2*junction, junction, true);
			int remaining = LengthTiles-junction-1;
			if (remaining > 0)
				Wall(label+"Far", side*2, -length+2*remaining, remaining, true);
			for (int i = 1; i <= BranchTiles; i++) Tile(side*i, junction);
			int mid = side*(2+2*BranchTiles);
			Slab(label, mid, line, 4*BranchTiles, 4);
			Wall(label+"South", mid, line+2, BranchTiles, false);
			Wall(label+"North", mid, line-2, BranchTiles, false);
			Port(label, side*(2+4*BranchTiles), line, -side*Mathf.Pi/2);
		}

		void Tile(int x, int row)
		{
			floor.SetCellItem(new Vector3I(x, 0, -row-1), 0);
			floor.SetCellItem(new Vector3I(x, WallLevels*15, -row-1), 0);
		}

		void Slab(string name, int x, int z, int w, int d)
		{
			Box(name+"Floor", new(x,-0.15f,z), new(w,0.3f,d));
			Box(name+"Ceiling", new(x,h-0.15f,z), new(w,0.3f,d));
		}

		void Wall(string name, int x, int z, int count, bool alongZ)
		{
			for (int i = 0; i < count; i++)
			for (int level = 0; level < WallLevels; level++)
			{
				int delta = 2*i-count+1;
				var cell = new Vector3I(x/2, level, z/2);
				cell += (alongZ ? Vector3I.Back : Vector3I.Right)*delta;
				walls.SetCellItem(cell, 1, alongZ ? 16 : 0);
			}
			Box(name, new(x,h/2,z), alongZ ? new(0.5f,h,count*4) : new(count*4,h,0.5f));
		}

		void Box(string name, Vector3 center, Vector3 size)
		{
			var shape = new CollisionShape3D { Name = name, Position = center,
				Shape = new BoxShape3D { Size = size } };
			body.AddChild(shape);
			shape.Owner = this;
		}

		void Port(string name, int x, int z, float yaw)
		{
			var marker = new Marker3D { Name = name+"Connector",
				Transform = new Transform3D(new Basis(Vector3.Up, yaw), new Vector3(x,0,z)) };
			ports.AddChild(marker);
			marker.Owner = this;
		}
	}
}
