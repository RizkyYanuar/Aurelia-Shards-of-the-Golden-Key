using Godot;

public partial class DoorController : Node3D
{
	private Node3D _left, _right;
	private Label _prompt;
	private PlayerController _player;
	private bool _open, _moving;

	public override void _Ready()
	{
		_left = GetNode<Node3D>("DaunPintu_Kiri");
		_right = GetNode<Node3D>("DaunPintu_Kanan");
		_prompt = GetNode<Label>("HUD/Prompt");
		var zone = GetNode<Area3D>("InteractionZone");
		zone.BodyEntered += body =>
		{
			if (body is PlayerController player)
				_player = player;
		};
		zone.BodyExited += body =>
		{
			if (body == _player)
				_player = null;
		};
	}

	public override void _PhysicsProcess(double delta)
	{
		_prompt.Visible = !_moving && IsInstanceValid(_player) && _player.Health > 0;
		if (!_prompt.Visible)
			return;

		float z = ToLocal(_player.GlobalPosition).Z;
		// Keep the capsule clear of the swept area when closing.
		if (_open && z * Mathf.Sign(_left.Rotation.Y) is > -1.75f and < 0.56f)
		{
			_prompt.Text = "Mundur dari ayunan pintu";
			return;
		}

		_prompt.Text = _open ? "[E] Tutup Pintu" : "[E] Buka Pintu";
		if (!Input.IsActionJustPressed("interact"))
			return;

		_moving = true;
		_prompt.Hide();
		float angle = _open ? 0 : (z >= 0 ? 1 : -1) * Mathf.Pi / 2;
		var tween = CreateTween().SetParallel().SetProcessMode(Tween.TweenProcessMode.Physics)
			.SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
		tween.TweenProperty(_left, "rotation:y", angle, 0.5);
		tween.TweenProperty(_right, "rotation:y", -angle, 0.5);
		tween.Finished += () =>
		{
			_open = !_open;
			_moving = false;
		};
	}
}
