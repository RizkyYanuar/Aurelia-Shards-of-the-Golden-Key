using Godot;

public partial class EnemyBody : CharacterBody3D
{
	[Signal] public delegate void DiedEventHandler();
	[Signal] public delegate void HealthChangedEventHandler(int current, int maximum);
	[Export(PropertyHint.Range, "1,10000")] public int MaxHealth = 100;
	[Export] public string DisplayName = "Skeleton";
	public int Health { get; private set; }
	public Vector3 HitCenter => _shape.GlobalPosition;

	private CollisionShape3D _shape;
	private Label3D _label;
	private Node3D _model;
	private Tween _reaction;

	public override void _Ready()
	{
		_shape = GetNode<CollisionShape3D>("CollisionShape3D");
		_model = GetNode<Node3D>("Model");
		_label = GetNode<Label3D>("Health");
		Health = MaxHealth;
		UpdateLabel();
		var player = _model.GetNodeOrNull<AnimationPlayer>("AnimationPlayer");
		if (player != null && player.HasAnimation("Idle"))
		{
			player.GetAnimation("Idle").LoopMode = Animation.LoopModeEnum.Linear;
			player.Play("Idle");
		}
	}

	private void UpdateLabel()
	{
		_label.Text = $"{DisplayName}  {Health}/{MaxHealth}";
	}

	public void TakeDamage(int amount)
	{
		if (amount <= 0 || Health <= 0) return;
		Health = Mathf.Max(0, Health - amount);
		UpdateLabel();
		EmitSignal(SignalName.HealthChanged, Health, MaxHealth);
		_reaction?.Kill();
		_reaction = CreateTween();
		if (Health == 0)
		{
			CollisionLayer = 0;
			CollisionMask = 0;
			_shape.SetDeferred("disabled", true);
			EmitSignal(SignalName.Died);
			_reaction.TweenProperty(_model, "scale", Vector3.One * 0.01f, 0.35);
			_reaction.TweenCallback(Callable.From(QueueFree));
			return;
		}
		_label.Modulate = new Color(1f, 0.22f, 0.12f);
		_reaction.TweenProperty(_model, "rotation:x", -0.13f, 0.07);
		_reaction.TweenProperty(_model, "rotation:x", 0f, 0.16);
		_reaction.Parallel().TweenProperty(_label, "modulate", Colors.White, 0.16);
	}
}
