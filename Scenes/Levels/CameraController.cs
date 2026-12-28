using Godot;

public partial class CameraController : SpringArm3D
{
	[Export] public float Sensitivity = 0.003f;
	private bool _dragging;
	[Signal] public delegate void LockChangedEventHandler();
	public bool Locked { get; private set; }
	private Input.MouseModeEnum _previousMode;

	public override void _Ready()
	{
		AddExcludedObject(GetParent<CharacterBody3D>().GetRid());
	}

	public override void _Input(InputEvent input)
	{
		if (GetParent<PlayerController>().Health <= 0) return;
		if (input is InputEventKey { Pressed: true, Echo: false } key)
		{
			if (key.Keycode == Key.Shift && key.Location == KeyLocation.Left)
			{
				if (Locked) ReleaseMouse();
				else
				{
					if (!_dragging) _previousMode = Input.MouseMode;
					_dragging = false;
					Locked = true;
					Input.MouseMode = Input.MouseModeEnum.Captured;
					EmitSignal(SignalName.LockChanged);
				}
			}
			else if (key.Keycode == Key.Escape) ReleaseMouse();
		}
		else if (input is InputEventMouseButton button)
		{
			if (button.ButtonIndex == MouseButton.Right)
			{
				if (Locked) return;
				if (button.Pressed && !_dragging)
				{
					_previousMode = Input.MouseMode;
					_dragging = true;
					Input.MouseMode = Input.MouseModeEnum.Captured;
				}
				else if (!button.Pressed)
					StopDrag();
			}
			else if (button.Pressed && button.ButtonIndex is MouseButton.WheelUp or MouseButton.WheelDown)
			{
				float step = button.ButtonIndex == MouseButton.WheelUp ? -0.5f : 0.5f;
				SpringLength = Mathf.Clamp(SpringLength + step, 1.5f, 6f);
			}
		}
		else if ((_dragging || Locked) && input is InputEventMouseMotion motion)
		{
			float pitch = Mathf.Clamp(Rotation.X - motion.Relative.Y * Sensitivity,
				Mathf.DegToRad(-60), Mathf.DegToRad(15));
			Rotation = new Vector3(pitch, Rotation.Y - motion.Relative.X * Sensitivity, 0);
		}
	}

	private void StopDrag()
	{
		if (!_dragging) return;
		_dragging = false;
		Input.MouseMode = _previousMode;
	}

	public void ReleaseMouse()
	{
		StopDrag();
		if (!Locked) return;
		Locked = false;
		Input.MouseMode = _previousMode;
		if (IsInsideTree()) EmitSignal(SignalName.LockChanged);
	}

	public override void _Notification(int what)
	{
		if (what == NotificationApplicationFocusOut || what == NotificationExitTree)
			ReleaseMouse();
	}
}
