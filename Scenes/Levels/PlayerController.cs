using Godot;

public partial class PlayerController : CharacterBody3D
{
	[Export] public float Speed = 4.0f;
	[Export] public float Gravity = 19.6f;
	private CameraController _arm;

	public override void _Ready()
	{
		_arm = GetNode<CameraController>("SpringArm3D");
	}

	public override void _PhysicsProcess(double delta)
	{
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
		if (direction != Vector3.Zero)
		{
			velocity.X = direction.X * Speed;
			velocity.Z = direction.Z * Speed;
		}
		else
		{
			velocity.X = Mathf.MoveToward(velocity.X, 0, Speed);
			velocity.Z = Mathf.MoveToward(velocity.Z, 0, Speed);
		}

		Velocity = velocity;
		MoveAndSlide();
	}
}
