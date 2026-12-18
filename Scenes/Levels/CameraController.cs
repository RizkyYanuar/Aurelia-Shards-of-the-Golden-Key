using Godot;

public partial class CameraController : SpringArm3D
{
	[Export] public float Sensitivity = 0.003f;
	private bool _dragging;
	private Input.MouseModeEnum _previousMode;

	public override void _Ready()
	{
		AddExcludedObject(GetParent<CharacterBody3D>().GetRid());
	}

	public override void _Input(InputEvent input)
	{
		if (input is InputEventMouseButton button)
		{
			if (button.ButtonIndex == MouseButton.Right)
			{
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
		else if (_dragging && input is InputEventMouseMotion motion)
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

	public override void _Notification(int what)
	{
		if (what == NotificationApplicationFocusOut || what == NotificationExitTree)
			StopDrag();
	}
}
