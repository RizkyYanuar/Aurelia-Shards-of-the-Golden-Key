using Godot;

public partial class WallTorch : Node3D
{
	[Export(PropertyHint.Range, "0,12,0.1")] public float Energy = 4.2f;
	[Export(PropertyHint.Range, "1,18,0.5")] public float Radius = 9f;
	[Export] public Color FlameColor = new(1f, 0.52f, 0.21f);
	[Export(PropertyHint.Range, "0,0.3,0.01")] public float Flicker = 0.075f;
	[Export] public bool CastShadows = true;

	private OmniLight3D _light;
	private float _phase;

	public override void _Ready()
	{
		_light = GetNode<OmniLight3D>("Firelight");
		_light.LightColor = FlameColor;
		_light.OmniRange = Radius;
		_light.LightEnergy = Energy;
		_light.ShadowEnabled = CastShadows;
		_phase = GD.Randf() * Mathf.Tau;
		foreach (MeshInstance3D mesh in GetNode("Model").FindChildren("*", "MeshInstance3D", true, false))
		{
			mesh.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
			mesh.VisibilityRangeEnd = 48f;
			mesh.VisibilityRangeEndMargin = 2f;
		}
		SetProcess(Flicker > 0);
	}

	public override void _Process(double delta)
	{
		_phase = (_phase + (float)delta) % (Mathf.Tau * 10);
		float flame = 0.55f * Mathf.Sin(_phase * 7.3f)
			+ 0.30f * Mathf.Sin(_phase * 17.7f) + 0.15f * Mathf.Sin(_phase * 29.1f);
		_light.LightEnergy = Energy * (1 + Flicker * flame);
	}
}
