using Godot;

[Tool]
public partial class ConnectorSnap : Node
{
	public enum Port { North, South, East, West, Entrance, Exit }

	[Export] public Node3D FixedModule { get; set; }
	[Export] public Port FixedPort { get; set; }
	[Export] public Node3D MovingModule { get; set; }
	[Export] public Port MovingPort { get; set; } = Port.Entrance;
	[Export] public bool SnapNow
	{
		get => false;
		set
		{
			if (value && Engine.IsEditorHint() && IsInsideTree())
				Snap();
		}
	}

	public bool Snap()
	{
		if (!IsInstanceValid(FixedModule) || !IsInstanceValid(MovingModule) ||
			FixedModule == MovingModule || MovingModule.GetParent() != FixedModule.GetParent())
		{
			GD.PushWarning("Pilih dua modul berbeda dengan parent yang sama.");
			return false;
		}
		var target = FixedModule.GetNodeOrNull<Marker3D>($"Connectors/{FixedPort}Connector");
		var source = MovingModule.GetNodeOrNull<Marker3D>($"Connectors/{MovingPort}Connector");
		if (target == null || source == null)
		{
			GD.PushWarning("Connector belum tersedia. Periksa sisi pintu dan layout lorong.");
			return false;
		}

		// Connectors point outwards. Align their centers with opposite forward axes.
		var local = MovingModule.GlobalTransform.AffineInverse() * source.GlobalTransform;
		var flip = new Transform3D(new Basis(Vector3.Up, Mathf.Pi), Vector3.Zero);
		MovingModule.GlobalTransform = target.GlobalTransform * flip * local.AffineInverse();
		return true;
	}
}
