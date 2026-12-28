using Godot;

public partial class PlayerController : CharacterBody3D
{
	[Export] public float Speed = 6.0f;
	[Export] public float SprintSpeed = 10.0f;
	[Export(PropertyHint.Range, "0.05,0.5,0.01")] public float SprintTransition = 0.16f;
	private float _sprintWeight;
	[Export] public float Gravity = 19.6f;
	private CameraController _arm;
	private Node3D _facing;
	private AnimationTree _tree;
	private float _walkWeight;
	private const float AttackSpeed = 1.2f;
	private SwordHitbox _sword;
	private bool _attackRequested;
	[Export(PropertyHint.Range,"1,10000")] public int MaxHealth = 100;
	[Export] public float ImmunitySeconds = 0.65f;
	[Signal] public delegate void HealthChangedEventHandler(int hp);
	public int Health { get; private set; }
	private double _immunity, _regenWait, _regenPoints;
	[Export] public float RegenDelay = 4f;
	[Export] public float RegenPerSecond = 10f;

	private void Regenerate(double delta)
	{
		if (Health >= MaxHealth || RegenPerSecond <= 0) return;
		double waiting = System.Math.Min(delta, _regenWait);
		_regenWait -= waiting;
		_regenPoints += (delta - waiting) * RegenPerSecond;
		int points = (int)(_regenPoints + 1e-8);
		if (points <= 0) return;
		_regenPoints -= points;
		Health = Mathf.Min(MaxHealth, Health + points);
		EmitSignal(SignalName.HealthChanged, Health);
	}

	public void TakeDamage(int amount)
	{
		if (Health <= 0 || amount <= 0 || _immunity > 0) return;
		Health = Mathf.Max(0, Health - amount);
		_immunity = ImmunitySeconds;
		_regenWait = Mathf.Max(0, RegenDelay);
		_regenPoints = 0;
		if (Health == 0)
		{
			Velocity = Vector3.Zero;
			_arm.ReleaseMouse();
		}
		EmitSignal(SignalName.HealthChanged, Health);
	}

	public override void _Ready()
	{
		Health = MaxHealth;
		AddToGroup("hero");
		_arm = GetNode<CameraController>("SpringArm3D");
		_sword = GetNode<SwordHitbox>("SwordHitbox");
		_facing = GetNode<Node3D>("Facing");
		var knight = _facing.GetNode<Node3D>("Knight");
		var graph = new AnimationNodeBlendTree();
		graph.AddNode("Idle", new AnimationNodeAnimation { Animation = "Idle" });
		graph.AddNode("Walk", new AnimationNodeAnimation { Animation = "Walk" });
		graph.AddNode("Run", new AnimationNodeAnimation { Animation = "Sprint/Run" });
		// Match foot contact phases when switching gait, including during a swing.
		graph.AddNode("Gait", new AnimationNodeBlend2 { Sync = true });
		graph.ConnectNode("Gait", 0, "Walk");
		graph.ConnectNode("Gait", 1, "Run");
		graph.AddNode("Stride", new AnimationNodeTimeScale());
		graph.ConnectNode("Stride", 0, "Gait");
		graph.AddNode("Movement", new AnimationNodeBlend2());
		graph.ConnectNode("Movement", 0, "Idle");
		graph.ConnectNode("Movement", 1, "Stride");

		// Keep pelvis and legs on the movement timeline throughout the swing.
		var swing = new AnimationNodeOneShot
		{
			FilterEnabled = true, FadeInTime = 0.08f, FadeOutTime = 0.14f
		};
		foreach (string bone in new[] { "Chest", "Head", "Shoulder_L", "Shoulder_R",
			"UpperArm_L", "UpperArm_R", "Forearm_R", "Pedang_Root" })
			swing.SetFilterPath("Ksatria_Root_Rig/Skeleton3D:" + bone, true);

		graph.AddNode("Attack", new AnimationNodeAnimation { Animation = "Attack" });
		graph.AddNode("AttackSpeed", new AnimationNodeTimeScale());
		graph.ConnectNode("AttackSpeed", 0, "Attack");
		graph.AddNode("Swing", swing);
		graph.ConnectNode("Swing", 0, "Movement");
		graph.ConnectNode("Swing", 1, "AttackSpeed");
		graph.ConnectNode("output", 0, "Swing");

		_tree = new AnimationTree { Name = "AnimationTree", TreeRoot = graph };
		knight.AddChild(_tree);
		_tree.AnimPlayer = "../AnimationPlayer";
		_tree.Set("parameters/AttackSpeed/scale", AttackSpeed);
		_tree.CallbackModeProcess = AnimationMixer.AnimationCallbackModeProcess.Manual;
		_tree.Active = true;
	}

	public override void _UnhandledInput(InputEvent input)
	{
		if (Health == 0)
		{
			if (input is InputEventKey { Keycode: Key.R, Pressed: true, Echo: false })
				GetTree().CallDeferred(SceneTree.MethodName.ReloadCurrentScene);
			return;
		}
		if (input is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true }
			&& IsOnFloor() && !_tree.Get("parameters/Swing/active").AsBool())
			_attackRequested = true;
	}

	public override void _PhysicsProcess(double delta)
	{
		if (Health == 0) return;
		_immunity -= delta;
		Regenerate(delta);
		Vector3 velocity = Velocity;

		if (!IsOnFloor())
			velocity.Y -= Gravity * (float)delta;

		Vector2 inputDir = Vector2.Zero;
		if (Input.IsKeyPressed(Key.A)) inputDir.X -= 1;
		if (Input.IsKeyPressed(Key.D)) inputDir.X += 1;
		if (Input.IsKeyPressed(Key.W)) inputDir.Y -= 1;
		if (Input.IsKeyPressed(Key.S)) inputDir.Y += 1;
		inputDir = inputDir.Normalized();

		Vector3 direction = new Vector3(inputDir.X, 0, inputDir.Y)
			.Rotated(Vector3.Up, _arm.GlobalRotation.Y);
		bool sprint = direction != Vector3.Zero && Input.IsActionPressed("sprint");
		_sprintWeight = Mathf.MoveToward(_sprintWeight, sprint ? 1f : 0f,
			(float)delta / SprintTransition);
		float speed = Mathf.Lerp(Speed, SprintSpeed, Mathf.SmoothStep(0, 1, _sprintWeight));
		velocity.X = direction.X * speed;
		velocity.Z = direction.Z * speed;

		Velocity = velocity;
		MoveAndSlide();

		// The imported knight faces local +Z. Keep the camera outside the yaw pivot.
		var look = _arm.Locked ? Vector3.Forward.Rotated(Vector3.Up, _arm.GlobalRotation.Y) : direction;
		if (look != Vector3.Zero)
		{
			float yaw = Mathf.Atan2(look.X, look.Z);
			float blend = 1f - Mathf.Exp(-16f * (float)delta);
			_facing.Rotation = Vector3.Up * Mathf.LerpAngle(_facing.Rotation.Y, yaw, blend);
		}

		Vector3 motion = GetRealVelocity();
		float actualSpeed = new Vector2(motion.X, motion.Z).Length();
		bool walking = actualSpeed > 0.1f;
		float gait = Mathf.Clamp((actualSpeed - Speed) / Mathf.Max(0.01f, SprintSpeed - Speed), 0, 1);
		_tree.Set("parameters/Gait/blend_amount", gait);
		_tree.Set("parameters/Stride/scale", Mathf.Lerp(1.6f, 2.12f, gait));
		_walkWeight = Mathf.MoveToward(_walkWeight, walking ? 1f : 0f, (float)delta / 0.14f);
		_tree.Set("parameters/Movement/blend_amount", Mathf.SmoothStep(0, 1, _walkWeight));
		if (_attackRequested)
		{
			_attackRequested = false;
			_tree.Set("parameters/Swing/request", (int)AnimationNodeOneShot.OneShotRequest.Fire);
			_sword.BeginSwing();
		}
		_tree.Advance(delta);
		_sword.Advance((float)delta * AttackSpeed);
	}
}
