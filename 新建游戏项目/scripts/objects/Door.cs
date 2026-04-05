using Godot;
using System;
using Game.Autoload;

namespace Game.Objects {
/// <summary>
/// 门 - 可以有多种方式打开
/// </summary>
public partial class Door : StaticBody2D
{
    public enum DoorState { Locked, Unlocked, Open, Destroyed }

    [Export]
    public DoorState State { get; set; } = DoorState.Locked;

    /// <summary>
    /// 记录门的打开方式，用于结局判定
    /// </summary>
    public string LastOpenMethod { get; private set; } = "";

    [Export]
    public bool RequireKey { get; set; } = true;

    [Export]
    public bool CanUseExplosive { get; set; } = true;

    [Export]
    public bool CanBePersuaded { get; set; } = false; // 如果是智能门或需要NPC帮忙

    private Sprite2D _sprite;
    private CollisionShape2D _collision;
    private Label _label;

    public override void _Ready()
    {
        SetMeta("interactable", true);
        AddToGroup("door");

        _sprite = GetNode<Sprite2D>("Sprite2D");
        _collision = GetNode<CollisionShape2D>("CollisionShape2D");
        _label = GetNode<Label>("Label");

        UpdateVisuals();

        GD.Print("[Door] 门已初始化，状态: " + State);
    }

    private void UpdateVisuals()
    {
        if (_sprite == null) return;

        // 根据状态设置颜色和外观
        switch (State)
        {
            case DoorState.Locked:
                _sprite.Modulate = new Color(0.5f, 0.3f, 0.1f); // 棕色 - 锁着
                if (_label != null) _label.Text = "🔒";
                if (_collision != null) _collision.Disabled = false;
                break;
            case DoorState.Unlocked:
                _sprite.Modulate = new Color(0.3f, 0.5f, 0.3f); // 绿色 - 解锁但未开
                if (_label != null) _label.Text = "🔓";
                if (_collision != null) _collision.Disabled = false;
                break;
            case DoorState.Open:
                _sprite.Modulate = new Color(0.3f, 0.8f, 0.3f); // 亮绿色 - 开启
                _sprite.Modulate = new Color(_sprite.Modulate.R, _sprite.Modulate.G, _sprite.Modulate.B, 0.3f); // 半透明
                if (_label != null) _label.Text = "↔️";
                if (_collision != null) _collision.Disabled = true;
                break;
            case DoorState.Destroyed:
                _sprite.Modulate = new Color(0.3f, 0.3f, 0.3f); // 灰色 - 毁坏
                _sprite.Modulate = new Color(_sprite.Modulate.R, _sprite.Modulate.G, _sprite.Modulate.B, 0.5f);
                if (_label != null) _label.Text = "💥";
                if (_collision != null) _collision.Disabled = true;
                break;
        }
    }

    /// <summary>
    /// 交互回调 - 打开交互面板
    /// </summary>
    public void OnInteract(Node interactor)
    {
        if (interactor is Game.Player.Player player)
        {
            // 显示门交互面板
            UI.DoorInteractionPanel.Instance?.ShowForDoor(this, player);
        }
    }

    /// <summary>
    /// 使用钥匙开门
    /// </summary>
    public bool OpenWithKey(Game.Player.Player player)
    {
        if (State != DoorState.Locked && State != DoorState.Unlocked) return false;
        if (!RequireKey) return false;
        if (!player.UseKey()) return false;

        State = DoorState.Open;
        LastOpenMethod = "key";
        UpdateVisuals();
        
        // 通知任务管理器
        MissionManager.Instance?.OnObjectiveCompleted("escape", "key");
        
        GD.Print("[Door] 用钥匙打开了门");
        return true;
    }

    /// <summary>
    /// 使用炸药炸门
    /// </summary>
    public bool OpenWithExplosive(Game.Player.Player player)
    {
        if (State != DoorState.Locked && State != DoorState.Unlocked) return false;
        if (!CanUseExplosive) return false;
        if (!player.UseExplosive()) return false;

        State = DoorState.Destroyed;
        LastOpenMethod = "explosive";
        UpdateVisuals();
        
        // 记录破坏行为
        GameState.Instance.DestroyedFacility = true;
        GameState.Instance.RecordBehavior("destroy", "炸毁了大门");
        
        // 通知任务管理器
        MissionManager.Instance?.OnObjectiveCompleted("escape", "explosive");
        
        GD.Print("[Door] 用炸药炸毁了门");
        return true;
    }

    /// <summary>
    /// 通过说服开门
    /// </summary>
    public bool OpenWithPersuasion()
    {
        if (State != DoorState.Locked && State != DoorState.Unlocked) return false;
        if (!CanBePersuaded) return false;

        State = DoorState.Open;
        LastOpenMethod = "persuasion";
        UpdateVisuals();
        
        // 记录说服
        GameState.Instance.RecordPersuasionSuccess();
        
        // 通知任务管理器
        MissionManager.Instance?.OnObjectiveCompleted("escape", "persuasion");
        
        GD.Print("[Door] 通过说服打开了门");
        return true;
    }

    // 交互输入已统一由 Player 处理， Door 只负责响应交互面板调用
}

}
