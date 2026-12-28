using Godot;

public partial class MeleeAI : Node
{
    [Export] public float Detection = 16f;
    [Export] public float Speed = 3.2f;
    [Export] public float Reach = 1.65f;
    [Export] public int Damage = 10;
    [Export] public float Cooldown = 1.8f;
    [Export(PropertyHint.Range,"0,1")] public float Impact = 0.48f;
    private EnemyBody _body;
    private PlayerController _player;
    private float _contactDistance;
    private RoomEncounter _room;
    private BossRoom _arena;
    private bool InRoom() => _room?.Contains(_player.GlobalPosition)
        ?? _arena?.InsideArena(_player.GlobalPosition) ?? true;
    private AnimationPlayer _anim;
    private float _cooldown, _swing, _duration, _scan;
    private bool _pending, _alert;
    private string _clip = "Idle";

    public override void _Ready()
    {
        _body = GetParent<EnemyBody>();
        _room = _body.GetParent() as RoomEncounter;
        _arena = _body.GetParent() as BossRoom;
        _anim = _body.GetNode<AnimationPlayer>("Model/AnimationPlayer");
        _anim.GetAnimation("Chase").LoopMode = Animation.LoopModeEnum.Linear;
        _duration = _anim.GetAnimation("Attack").Length;
        _scan = GD.Randf()*0.2f;
    }

    private void Play(string clip)
    {
        if (_clip == clip && clip != "Attack") return;
        _clip = clip;
        _anim.Play(clip, 0.12);
    }

    private bool VisibleTarget()
    {
        var ray = PhysicsRayQueryParameters3D.Create(_body.HitCenter, _player.GlobalPosition, 1);
        var hit = _body.GetWorld3D().DirectSpaceState.IntersectRay(ray);
        return hit.Count == 0 || hit["collider"].AsGodotObject() == _player;
    }

    public override void _PhysicsProcess(double delta)
    {
        if (_body.Health <= 0) return;
        float dt = (float)delta;
        _cooldown -= dt;
        _scan -= dt;
        if (!_alert && _scan > 0) return;
        if (_player == null)
        {
            _player = GetTree().GetFirstNodeInGroup("hero") as PlayerController;
            if (_player == null) return;
            if (_body.GetNode<CollisionShape3D>("CollisionShape3D").Shape is CapsuleShape3D mob &&
                _player.GetNode<CollisionShape3D>("CollisionShape3D").Shape is CapsuleShape3D hero)
                _contactDistance = mob.Radius + hero.Radius;
        }
        var dir = _player.GlobalPosition - _body.GlobalPosition;
        dir.Y = 0;
        float distance = dir.Length();
        if (_scan <= 0)
        {
            _scan = 0.2f;
            _alert = InRoom()
                && distance <= Detection * (_alert ? 1.5f : 1f) && VisibleTarget();
        }
        if (!_alert || _player.Health <= 0)
        {
            _alert = false;
            _swing = 0;
            _body.Velocity = Vector3.Zero;
            Play("Idle");
            return;
        }
        if (_swing > 0)
        {
            _swing -= dt;
            if (_pending && _swing <= _duration*(1-Impact))
            {
                _pending = false;
                if (distance <= Reach && _body.GlobalBasis.Z.Dot(dir.Normalized()) > 0.45f
                    && InRoom() && VisibleTarget())
                    _player.TakeDamage(Damage);
            }
            return;
        }
        _body.Rotation = Vector3.Up * Mathf.Atan2(dir.X,dir.Z);
        // Leave space for physics separation without extending the actual hit range.
        float startRange = Mathf.Clamp(Reach * 0.86f, Mathf.Min(_contactDistance + 0.05f, Reach), Reach);
        if (distance > startRange)
        {
            Play("Chase");
            _body.Velocity = dir.Normalized()*Speed;
            _body.MoveAndSlide();
            return;
        }
        _body.Velocity = Vector3.Zero;
        if (_cooldown > 0) { Play("Idle"); return; }
        _pending = true;
        _swing = _duration;
        _cooldown = Cooldown;
        Play("Attack");
    }
}
