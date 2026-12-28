using Godot;
using System.Collections.Generic;

// One per level. Torches outside a managed level still work on their own.
public partial class TorchManager : Node3D
{
	private readonly List<WallTorch> _all = new();
	private readonly List<WallTorch> _active = new();
	private Vector3 _previous;
	private double _elapsed;
	private double _time;
	private bool _dirty = true;

	internal void Register(WallTorch torch)
	{
		_all.Add(torch);
		_dirty = true;
	}

	internal void Unregister(WallTorch torch)
	{
		_all.Remove(torch);
		_active.Remove(torch);
	}

	public override void _Process(double delta)
	{
		_time += delta;
		_elapsed += delta;
		var camera = GetViewport().GetCamera3D();
		if (camera == null) return;
		Vector3 eye = camera.GlobalPosition;
		// Recheck early on spring-arm swings, camera cuts and teleports.
		if (_dirty || _elapsed >= 0.2 || eye.DistanceSquaredTo(_previous) >= 1f)
		{
			_dirty = false;
			_elapsed = 0;
			_previous = eye;
			_active.Clear();
			foreach (var torch in _all)
				if (torch.UpdateRange(eye))
					_active.Add(torch);
		}

		foreach (var torch in _active)
			torch.UpdateFlame(_time);
	}
}
