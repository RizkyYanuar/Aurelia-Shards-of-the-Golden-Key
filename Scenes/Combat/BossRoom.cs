using Godot;
using System.Collections.Generic;

// Origin at the approach connector. Local -Z goes into the arena.
public partial class BossRoom : Node3D
{
    [Export] public FloorProgress Progress;
    [Export] public PackedScene BossScene;
    [Signal] public delegate void BossDefeatedEventHandler();
    public bool HasExit => GetNodeOrNull<FloorExit>("FloorExit") != null;
    public bool Open { get; private set; }
    public bool Defeated { get; private set; }
    private bool _opening;
    private Label _prompt;
    private PlayerController _hero;
    private Node3D _panel;
    public EnemyBody Boss { get; private set; }
    [Signal] public delegate void BattleUpdatedEventHandler();
    private CollisionShape3D _floor;

    public override void _Ready()
    {
        _floor = GetNode<CollisionShape3D>("Arena/RoomCollision/Floor");
        _prompt = GetNode<Label>("UI/Prompt");
        _panel = GetNode<Node3D>("Gate/Panel");
        SplitGate();
        var zone = GetNode<Area3D>("Interaction");
        zone.BodyEntered += body => { if (body is PlayerController hero) _hero = hero; };
        zone.BodyExited += body => { if (body == _hero) _hero = null; };
    }

    // The imported GLB combines stone, wood and hardware into one mesh.
    // Preserve the original mesh resource and split only this instance.
    private void SplitGate()
    {
        var original = GetNode<MeshInstance3D>("Gate/Art/Gerbang_Boss_A10");
        var mesh = original.Mesh;
        var frame = new ArrayMesh();
        var door = new ArrayMesh();
        for (int i = 0; i < mesh.GetSurfaceCount(); i++)
        {
            var material = mesh.SurfaceGetMaterial(i);
            var arrays = mesh.SurfaceGetArrays(i);
            var vertices = arrays[(int)Mesh.ArrayType.Vertex].AsVector3Array();
            var indices = arrays[(int)Mesh.ArrayType.Index].AsInt32Array();
            var fixedPart = new List<int>();
            var moving = new List<int>();
            // Gold trim above the wooden panel belongs to the arch.
            for (int j = 0; j < indices.Length; j += 3)
            {
                float y = (original.Transform * vertices[indices[j]]).Y;
                var part = material.ResourceName.Contains("Stone") || y > 10 ? fixedPart : moving;
                part.Add(indices[j]);
                part.Add(indices[j+1]);
                part.Add(indices[j+2]);
            }
            void Append(ArrayMesh target, List<int> triangles)
            {
                if (triangles.Count == 0) return;
                arrays[(int)Mesh.ArrayType.Index] = triangles.ToArray();
                target.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
                target.SurfaceSetMaterial(target.GetSurfaceCount()-1, material);
            }
            Append(frame, fixedPart);
            Append(door, moving);
        }
        original.Mesh = frame;
        _panel.AddChild(new MeshInstance3D { Mesh = door, Transform = original.Transform });
    }

    public bool InsideArena(Vector3 world)
    {
        var p = _floor.ToLocal(world);
        var half = ((BoxShape3D)_floor.Shape).Size / 2;
        return Open && Mathf.Abs(p.Z) < half.Z && Mathf.Abs(p.X) < half.X
            && p.Y > half.Y && p.Y < half.Y + 9;
    }

    public override void _PhysicsProcess(double delta)
    {
        _prompt.Visible = !_opening && !Open && _hero != null && _hero.Health > 0;
        if (!_prompt.Visible) return;
        if (Progress == null || BossScene == null)
        {
            _prompt.Text = "Gerbang belum terhubung";
            return;
        }
        if (Progress.ClearedRooms < Progress.RequiredRooms)
        {
            _prompt.Text = $"Gerbang terkunci   ·   Ruangan {Progress.ClearedRooms}/{Progress.RequiredRooms}";
            return;
        }
        _prompt.Text = "[E] Buka gerbang boss";
        if (!Input.IsActionJustPressed("interact")) return;
        _opening = true;
        _prompt.Hide();
        var tween = CreateTween().SetProcessMode(Tween.TweenProcessMode.Physics);
        tween.TweenProperty(_panel, "position:y", -10f, 1.4)
            .SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
        tween.TweenCallback(Callable.From(EnterBattle));
    }

    private void EnterBattle()
    {
        Boss = BossScene.Instantiate<EnemyBody>();
        Boss.Transform = GetNode<Marker3D>("BossSpawn").Transform;
        Boss.HealthChanged += (_, _) => EmitSignal(SignalName.BattleUpdated);
        Boss.Died += () =>
        {
            Defeated = true;
            EmitSignal(SignalName.BattleUpdated);
            EmitSignal(SignalName.BossDefeated);
        };
        AddChild(Boss);
        GetNode<CollisionShape3D>("Barrier/Shape").SetDeferred("disabled", true);
        Open = true;
        EmitSignal(SignalName.BattleUpdated);
        SetPhysicsProcess(false);
    }
}
