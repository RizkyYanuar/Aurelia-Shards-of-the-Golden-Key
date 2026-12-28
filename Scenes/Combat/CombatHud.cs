using Godot;

public partial class CombatHud : Control
{
    [Export] public PlayerController Hero;
    [Export] public FloorProgress Progress;
    [Export] public BossRoom Arena;
    private CameraController _camera;
    [Export] public string Objective = "Bersihkan 3 ruangan dan kalahkan boss.";
    private readonly Color _gold = new("ffda80"), _soft = new("cbd6e1");
    private readonly StyleBoxFlat _panel = new()
    {
        BgColor = new Color("0b121eeb"), BorderColor = new Color("8293a8"),
        CornerRadiusBottomLeft = 10, CornerRadiusBottomRight = 10,
        CornerRadiusTopLeft = 10, CornerRadiusTopRight = 10
    };

    public override void _Ready()
    {
        _panel.SetBorderWidthAll(1);
        Hero.HealthChanged += Refresh;
        Progress.Updated += QueueRedraw;
        if (Arena != null) Arena.BattleUpdated += QueueRedraw;
        _camera = Hero.GetNode<CameraController>("SpringArm3D");
        _camera.LockChanged += QueueRedraw;
        Resized += QueueRedraw;
    }

    private void Refresh(int value) => QueueRedraw();

    private void Line(Vector2 at, string text, int size, Color color)
        => DrawString(ThemeDB.FallbackFont, at, text, HorizontalAlignment.Left, -1, size, color);

    public override void _Draw()
    {
        float scale = Mathf.Min(1, Mathf.Min(Size.X/960f, Size.Y/540f));
        if (scale <= 0) return;
        DrawSetTransform(Vector2.Zero, 0, Vector2.One*scale);
        var screen = Size/scale;
        var hp = new Vector2(22,22);
        var floor = new Vector2(screen.X-344,22);
        var quest = new Vector2(22,screen.Y-100);
        var keys = screen-new Vector2(294,100);
        DrawStyleBox(_panel,new Rect2(hp,new Vector2(278,76)));
        Line(hp+new Vector2(18,30),"HP PEMAIN",18,Colors.White);
        Line(hp+new Vector2(168,30),$"{Hero.Health} / {Hero.MaxHealth}",16,_soft);
        var start = hp+new Vector2(23,52);
        DrawLine(start,start+Vector2.Right*232,new Color("344050"),14,true);
        float width = 232f*Hero.Health/Hero.MaxHealth;
        if (width>0) DrawLine(start,start+Vector2.Right*width,new Color("ec5055"),14,true);
        DrawStyleBox(_panel,new Rect2(floor,new Vector2(322,76)));
        Line(floor+new Vector2(18,30),$"LANTAI {Progress.Floor}    |    FRAGMEN {Progress.Fragments}/3",18,_gold);
        string goal = Objective;
        if (Arena != null && Progress.ClearedRooms >= Progress.RequiredRooms)
        {
            goal = !Arena.Defeated ? "Gerbang boss siap dibuka"
                : !Arena.HasExit ? "Boss dikalahkan"
                : Progress.HasShard ? $"Naik tangga ke lantai {Progress.Floor + 1}" : "Ambil fragmen di belakang arena";
            if (Arena.Open && !Arena.Defeated)
            {
                var boss = Arena.Boss;
                goal = $"Kalahkan {boss.DisplayName}";
                var center = new Vector2(screen.X/2, 52);
                var label = $"{boss.DisplayName}   {boss.Health}/{boss.MaxHealth}";
                DrawString(ThemeDB.FallbackFont,center-Vector2.Right*140,label,HorizontalAlignment.Center,280,18,_gold);
                var edge = center + new Vector2(-130, 18);
                DrawLine(edge,edge+Vector2.Right*260,new Color("251824"),10);
                DrawLine(edge,edge+Vector2.Right*(260f*boss.Health/boss.MaxHealth),new Color("d14636"),10);
            }
        }
        Line(floor+new Vector2(18,56),goal,14,_soft);
        DrawStyleBox(_panel,new Rect2(quest,new Vector2(278,78)));
        Line(quest+new Vector2(18,30),$"◆   RUANGAN   {Progress.ClearedRooms}/{Progress.RequiredRooms}",17,_gold);
        var room = Progress.Current;
        if (room != null)
        {
            var state = room.IsCleared ? "BERSIH" : $"{room.Defeated}/{room.Count}";
            Line(quest+new Vector2(18,56),$"{room.RoomName}   ·   {state}",16,Colors.White);
        }
        DrawStyleBox(_panel,new Rect2(keys,new Vector2(272,78)));
        Line(keys+new Vector2(18,30),"[ E ] Interaksi   ·   Klik kiri serang",14,Colors.White);
        Line(keys+new Vector2(18,56),_camera.Locked ? "Tahan Q: Lari   ·   Shift kiri: Terkunci" : "Tahan Q: Lari   ·   Shift kiri: Kunci",14,_gold);
        if (_camera.Locked)
        {
            DrawCircle(screen/2, 5, Colors.Black);
            DrawCircle(screen/2, 3, _gold);
        }
        if (Hero.Health > 0) return;
        DrawRect(new Rect2(Vector2.Zero,screen),new Color("060912ca"));
        Line(screen/2-new Vector2(110,0),"KAMU GUGUR",32,_gold);
        Line(screen/2+new Vector2(-106,40),"[ R ]   Ulangi dari awal",20,Colors.White);
    }
}
