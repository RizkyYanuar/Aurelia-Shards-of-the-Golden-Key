using Godot;

// Add one instance under BossRoom on each floor that awards a shard.
public partial class FloorExit : Node3D
{
    [Export(PropertyHint.File, "*.tscn")] public string NextScene = "";
    [Export] public PackedScene StairScene;
    [Export] public PackedScene EndRail;
    private Marker3D _landing;
    private BossRoom _arena;
    private Node3D _shard;
    private Label _prompt;
    private Marker3D _stairs;
    private PlayerController _hero;
    private bool _collected, _leaving;

    public override void _Ready()
    {
        _arena = GetParent<BossRoom>();
        _shard = GetNode<Node3D>("Shard");
        _stairs = GetNode<Marker3D>("Stairs");
        _landing = GetNode<Marker3D>("Stairs/Landing");
        _prompt = GetNode<Label>("UI/Prompt");
        _arena.BossDefeated += Reveal;
        SetPhysicsProcess(false);
    }

    private void Reveal()
    {
        _shard.Show();
        _hero = GetTree().GetFirstNodeInGroup("hero") as PlayerController;
        SetPhysicsProcess(true);
    }

    public override void _PhysicsProcess(double delta)
    {
        if (_hero == null || _hero.Health <= 0 || _leaving)
        {
            _prompt.Hide();
            return;
        }
        var target = _collected ? (Node3D)_landing : _shard;
        if (!_collected) _shard.RotateY((float)delta * 1.4f);
        var offset = target.ToLocal(_hero.GlobalPosition);
        _prompt.Visible = _collected
            ? Mathf.Abs(offset.X) < 0.85f && Mathf.Abs(offset.Z) < 1.25f && Mathf.Abs(offset.Y) < 0.22f && _hero.IsOnFloor()
            : _hero.GlobalPosition.DistanceTo(_shard.GlobalPosition) < 2.2f;
        if (!_prompt.Visible) return;
        bool ready = !string.IsNullOrEmpty(NextScene) && ResourceLoader.Exists(NextScene);
        _prompt.Text = !_collected ? "[E] Ambil Golden Key Shard"
            : ready ? $"[E] Naik ke lantai {_arena.Progress.Floor + 1}" : "Lantai berikutnya belum tersedia";
        if (!Input.IsActionJustPressed("interact")) return;
        if (!_collected)
        {
            _collected = true;
            _shard.Hide();
            _stairs.AddChild(StairScene.Instantiate());
            if (EndRail != null) _stairs.AddChild(EndRail.Instantiate());
            GetNode<Node3D>("Stairs/Beacon").Show();
            _arena.Progress.CollectShard();
            _prompt.Hide();
        }
        else if (ready)
        {
            _leaving = true;
            Callable.From(Travel).CallDeferred();
        }
    }

    private void Travel()
    {
        var result = GetTree().ChangeSceneToFile(NextScene);
        if (result == Error.Ok) return;
        _leaving = false;
        GD.PushError($"Gagal membuka {NextScene}: {result}");
    }
}
