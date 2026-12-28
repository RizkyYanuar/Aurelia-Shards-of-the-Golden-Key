using Godot;
using System.Collections.Generic;

// Query the blade only during the damaging part of the original clip.
public partial class SwordHitbox : Node
{
	[Export(PropertyHint.Range, "1,500")] public int Damage = 25;
	[Export] public float HitStart = 0.43f;
	[Export] public float HitEnd = 0.74f;
	[Export(PropertyHint.Layers3DPhysics)] public uint EnemyMask = 2;
	[Export(PropertyHint.Layers3DPhysics)] public uint ObstacleMask = 1;
	[Export] public Skeleton3D Rig { get; set; }
	[Export] public string BladeBone = "Pedang_Bilah";

	private readonly HashSet<ulong> _struck = new();
	private PhysicsShapeQueryParameters3D _query;
	private PhysicsRayQueryParameters3D _ray;
	private int _bone;
	private float _time = -1;
	private Transform3D _previous;
	private bool _sampling;

	public override void _Ready()
	{
		_bone = Rig.FindBone(BladeBone);
		if (_bone < 0) GD.PushError($"Missing sword bone: {BladeBone}");
		_query = new PhysicsShapeQueryParameters3D
		{
			Shape = new BoxShape3D(), CollisionMask = EnemyMask
		};
		_ray = new PhysicsRayQueryParameters3D
		{
			CollisionMask = ObstacleMask,
			Exclude = new Godot.Collections.Array<Rid> { GetParent<CharacterBody3D>().GetRid() }
		};
	}

	public void BeginSwing()
	{
		_struck.Clear();
		_time = 0;
		_sampling = false;
	}

	public void Advance(float clipDelta)
	{
		if (_time < 0 || _bone < 0) return;
		_time += clipDelta;
		if (_time < HitStart) return;
		if (_time > HitEnd)
		{
			_time = -1;
			return;
		}

		var blade = Rig.GlobalTransform * Rig.GetBoneGlobalPose(_bone);
		// Blade mesh spans local Y = 0.22 ... 1.62. Use an unscaled physics transform.
		float scale = blade.Basis.Y.Length();
		var pose = new Transform3D(blade.Basis.Orthonormalized(), blade * new Vector3(0, 0.92f, 0));
		var box = (BoxShape3D)_query.Shape;
		var size = new Vector3(0.23f, 1.4f, 0.12f) * scale;
		if (!box.Size.IsEqualApprox(size)) box.Size = size;
		var space = Rig.GetWorld3D().DirectSpaceState;
		if (_sampling)
			Check(space, _previous.InterpolateWith(pose, 0.5f));
		Check(space, pose);
		_previous = pose;
		_sampling = true;
	}

	private void Check(PhysicsDirectSpaceState3D space, Transform3D pose)
	{
		_query.Transform = pose;
		foreach (var result in space.IntersectShape(_query))
		{
			if (result["collider"].AsGodotObject() is not EnemyBody target ||
				_struck.Contains(target.GetInstanceId())) continue;
			_ray.From = GetParent<Node3D>().GlobalPosition;
			_ray.To = target.HitCenter;
			if (space.IntersectRay(_ray).Count != 0) continue;
			_struck.Add(target.GetInstanceId());
			target.TakeDamage(Damage);
		}
	}
}
