using Godot;
using System.Collections.Generic;

[Tool]
public partial class MobRoomGenerator : Node3D
{
	[Export(PropertyHint.Range, "3,64")] public int WidthTiles = 12;
	[Export(PropertyHint.Range, "1,64")] public int DepthTiles = 12;
	[Export(PropertyHint.Range, "2,8")] public int WallLevels = 2;
	[ExportGroup("Doors")]
	[Export] public bool NorthEnabled = true;
	[Export(PropertyHint.Range, "1,62")] public int NorthIndex = 6;
	[Export] public bool SouthEnabled;
	[Export(PropertyHint.Range, "1,62")] public int SouthIndex = 6;
	[Export] public bool WestEnabled;
	[Export(PropertyHint.Range, "1,62")] public int WestIndex = 6;
	[Export] public bool EastEnabled;
	[Export(PropertyHint.Range, "1,62")] public int EastIndex = 6;

	[ExportGroup("Build")]

	[Export]
	public bool GenerateRoom
	{
		get => false;
		set
		{
			if (value && Engine.IsEditorHint() && IsInsideTree() &&
				GetTree().EditedSceneRoot == this)
				Rebuild();
		}
	}

	public void Rebuild()
	{
		static bool Valid(bool enabled, int index, int count) =>
			!enabled || (index >= 1 && index <= count - 2);

		if (WidthTiles < 3 || DepthTiles < 1 || WallLevels < 2 ||
			!(NorthEnabled || SouthEnabled || WestEnabled || EastEnabled) ||
			!Valid(NorthEnabled, NorthIndex, WidthTiles) ||
			!Valid(SouthEnabled, SouthIndex, WidthTiles) ||
			!Valid(WestEnabled, WestIndex, DepthTiles) ||
			!Valid(EastEnabled, EastIndex, DepthTiles))
		{
			GD.PushWarning("Aktifkan minimal satu pintu. Indeks harus 1 hingga jumlah ubin sisi dikurangi 2.");
			return;
		}

		var floor = GetNode<GridMap>("GridMapLantai");
		var wall = GetNode<GridMap>("GridMapDinding");
		var floorRot = RememberRotations(floor);
		var wallRot = RememberRotations(wall);
		int start = -(WidthTiles / 2);
		int end = start + WidthTiles;
		int roof = WallLevels * 15; // 4.5 m / 0.3 m per level

		floor.Clear();
		wall.Clear();
		for (int x = start; x < end; x++)
		{
			for (int z = 0; z < DepthTiles; z++)
			{
				Tile(new Vector3I(x, 0, z));
				Tile(new Vector3I(x, roof, z));
			}
		}

		// Wall grid steps are half a tile. Odd coordinates are segment centers.
		for (int y = 0; y < WallLevels; y++)
		{
			for (int x = start; x < end; x++)
			{
				if (y != 0 || !NorthEnabled || x != start + NorthIndex)
					Segment(new Vector3I(2*x+1, y, 0), 0);
				if (y != 0 || !SouthEnabled || x != start + SouthIndex)
					Segment(new Vector3I(2*x+1, y, DepthTiles*2), 10);
			}
			for (int z = 0; z < DepthTiles; z++)
			{
				if (y != 0 || !WestEnabled || z != WestIndex)
					Segment(new Vector3I(start*2, y, 2*z+1), 16);
				if (y != 0 || !EastEnabled || z != EastIndex)
					Segment(new Vector3I(end*2, y, 2*z+1), 22);
			}
		}

		float left = start*4, right = end*4, depth = DepthTiles*4;
		float height = WallLevels*4.5f;
		Box("Floor", left, right, -0.3f, 0, 0, depth);
		Box("Ceiling", left, right, height-0.3f, height, 0, depth);
		Side("North", "Front", NorthEnabled, NorthIndex, false, 0, 0);
		Side("South", "Back", SouthEnabled, SouthIndex, false, depth, Mathf.Pi);
		Side("West", "Left", WestEnabled, WestIndex, true, left, Mathf.Pi/2);
		Side("East", "Right", EastEnabled, EastIndex, true, right, -Mathf.Pi/2);

		void Side(string side, string prefix, bool enabled, int index, bool alongZ, float axis, float yaw)
		{
			float from = alongZ ? 0 : left, to = alongZ ? depth : right;
			float gap = from + 4*index;
			var body = GetNode("RoomCollision");
			var connectors = GetNode("Connectors");
			string markerName = side + "Connector";
			string doorName = side == "North" ? "pintu_ruangan" : side + "Door";

			// Replace a continuous wall with two jamb sections and one upper section.
			if (!enabled)
			{
				RemoveGenerated(this, doorName);
				RemoveGenerated(connectors, markerName);
				foreach (string suffix in new[] { "Left", "Right", "Top" })
					RemoveGenerated(body, prefix + suffix);
				Span(prefix, from, to, 0);
				return;
			}

			RemoveGenerated(body, prefix);
			Span(prefix+"Left", from, gap, 0);
			Span(prefix+"Right", gap+4, to, 0);
			Span(prefix+"Top", gap, gap+4, 4.5f);

			var center = alongZ ? new Vector3(axis, 0, gap+2) : new Vector3(gap+2, 0, axis);
			var pose = new Transform3D(new Basis(Vector3.Up, yaw), center);
			var door = GetNodeOrNull<Node3D>(doorName);
			if (door == null)
			{
				var scene = GD.Load<PackedScene>("res://Scenes/pintu_ruangan.tscn");
				var mode = Engine.IsEditorHint() ? PackedScene.GenEditState.Instance : PackedScene.GenEditState.Disabled;
				door = Attach(this, doorName, scene.Instantiate<Node3D>(mode));
			}
			door.Transform = pose;
			var marker = connectors.GetNodeOrNull<Marker3D>(markerName)
				?? Attach(connectors, markerName, new Marker3D());
			marker.Transform = pose;

			void Span(string name, float a, float b, float bottom)
			{
				if (alongZ)
					Box(name, axis-0.25f, axis+0.25f, bottom, height, a, b);
				else
					Box(name, a, b, bottom, height, axis-0.25f, axis+0.25f);
			}
		}

		void Tile(Vector3I cell) => floor.SetCellItem(cell, 0, floorRot.GetValueOrDefault(cell));
		void Segment(Vector3I cell, int orientation) =>
			wall.SetCellItem(cell, 1, wallRot.GetValueOrDefault(cell, orientation));
	}

	private static Dictionary<Vector3I, int> RememberRotations(GridMap grid)
	{
		var rotations = new Dictionary<Vector3I, int>();
		foreach (var cell in grid.GetUsedCells())
			rotations[cell] = grid.GetCellItemOrientation(cell);
		return rotations;
	}

	private T Attach<T>(Node parent, string name, T node) where T : Node
	{
		node.Name = name;
		parent.AddChild(node);
		node.Owner = this; // Persist generated children when the room is saved.
		return node;
	}

	private static void RemoveGenerated(Node parent, string name)
	{
		var child = parent.GetNodeOrNull<Node>(name);
		if (child == null) return;
		parent.RemoveChild(child);
		child.QueueFree();
	}

	private void Box(string name, float x0, float x1, float y0, float y1, float z0, float z1)
	{
		var node = GetNodeOrNull<CollisionShape3D>("RoomCollision/" + name)
			?? Attach(GetNode("RoomCollision"), name, new CollisionShape3D());
		node.Position = new Vector3(x0+x1, y0+y1, z0+z1) / 2;
		node.Shape = new BoxShape3D { Size = new Vector3(x1-x0, y1-y0, z1-z0) };
	}
}
