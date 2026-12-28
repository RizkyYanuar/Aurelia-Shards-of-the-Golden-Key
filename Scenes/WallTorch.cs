using Godot;

public partial class WallTorch : Node3D
{
	[Export(PropertyHint.Range, "0,12,0.1")] public float Energy = 4.2f;
	[Export(PropertyHint.Range, "1,18,0.5")] public float Radius = 9f;
	[Export] public Color FlameColor = new(1f, 0.52f, 0.21f);
	[Export(PropertyHint.Range, "0,0.3,0.01")] public float Flicker = 0.075f;
	[Export] public bool CastShadows = true;

	private OmniLight3D _light;
	private TorchManager _manager;
	private CpuParticles3D _sparks;
	private float _offset;
	private double _localTime;
	private float _lightEnd, _shadowEnd, _sparkEnd;
	private bool _lit, _shadow, _emitting;

	public override void _Ready()
	{
		_light = GetNode<OmniLight3D>("Firelight");
		_light.LightColor = FlameColor;
		_light.OmniRange = Radius;
		_light.LightEnergy = Energy;
		_light.ShadowEnabled = CastShadows;
		_offset = GD.Randf() * Mathf.Tau;
		_sparks = GetNode<CpuParticles3D>("Sparks");
		_lightEnd = _light.DistanceFadeBegin + _light.DistanceFadeLength;
		_shadowEnd = _light.DistanceFadeShadow + _light.DistanceFadeLength;
		_sparkEnd = _sparks.VisibilityRangeEnd;
		_lit = _light.Visible = true;
		_shadow = CastShadows;
		_emitting = _sparks.Emitting = true;
		foreach (MeshInstance3D mesh in GetNode("Model").FindChildren("*", "MeshInstance3D", true, false))
		{
			mesh.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
			mesh.VisibilityRangeEnd = 48f;
			mesh.VisibilityRangeEndMargin = 2f;
		}
		for (Node parent = GetParent(); parent != null; parent = parent.GetParent())
		{
			if (parent is not TorchManager manager) continue;
			_manager = manager;
			manager.Register(this);
			break;
		}
		SetProcess(_manager == null && Flicker > 0);
	}

	public override void _ExitTree()
	{
		_manager?.Unregister(this);
		_manager = null;
		RequestReady();
	}

	// Keep a margin beyond Godot's fade and a 2 m hysteresis to avoid toggling
	// repeatedly at a boundary. Start sparks early so they have time to fill.
	internal bool UpdateRange(Vector3 eye)
	{
		float distance = eye.DistanceTo(_light.GlobalPosition);
		bool lit = distance < _lightEnd + (_lit ? 4f : 2f);
		bool shadow = CastShadows && distance < _shadowEnd + (_shadow ? 4f : 2f);
		bool emitting = distance < _sparkEnd + (_emitting ? 9f : 7f);
		if (lit != _lit) _light.Visible = _lit = lit;
		if (shadow != _shadow) _light.ShadowEnabled = _shadow = shadow;
		if (emitting != _emitting) _sparks.Emitting = _emitting = emitting;
		return lit && Flicker > 0;
	}

	public override void _Process(double delta)
	{
		_localTime += delta;
		UpdateFlame(_localTime);
	}

	internal void UpdateFlame(double time)
	{
		float phase = (float)((time + _offset) % (Mathf.Tau * 10));
		float flame = 0.55f * Mathf.Sin(phase * 7.3f)
			+ 0.30f * Mathf.Sin(phase * 17.7f) + 0.15f * Mathf.Sin(phase * 29.1f);
		_light.LightEnergy = Energy * (1 + Flicker * flame);
	}
}
