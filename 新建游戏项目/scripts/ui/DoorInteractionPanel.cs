using Godot;
using System;
using Game.Autoload;

namespace Game.UI {
/// <summary>
/// 门交互面板 - 靠近门时显示开启方式选择
/// </summary>
public partial class DoorInteractionPanel : Control
{
    public static DoorInteractionPanel Instance { get; private set; }

    // UI组件
    private Panel _panel;
    private VBoxContainer _optionsContainer;
    private Label _titleLabel;
    private Label _statusLabel;

    // 当前交互的门
    private Objects.Door _currentDoor;
    private Game.Player.Player _player;

    // 状态
    private bool _isVisible = false;

    public override void _Ready()
    {
        Instance = this;

        _panel = GetNode<Panel>("Panel");
        _optionsContainer = GetNode<VBoxContainer>("Panel/OptionsContainer");
        _titleLabel = GetNode<Label>("Panel/TitleLabel");
        _statusLabel = GetNode<Label>("Panel/StatusLabel");

        // 初始隐藏
        HidePanel();

        GD.Print("[DoorInteractionPanel] 门交互面板已初始化");
    }

    public override void _Process(double delta)
    {
        // 检查玩家是否还在门附近
        if (_isVisible && _currentDoor != null && _player != null)
        {
            float distance = _player.GlobalPosition.DistanceTo(_currentDoor.GlobalPosition);
            if (distance > 100f)
            {
                HidePanel();
            }
        }
    }

    /// <summary>
    /// 显示门交互面板
    /// </summary>
    public void ShowForDoor(Objects.Door door, Game.Player.Player player)
    {
        _currentDoor = door;
        _player = player;

        // 更新标题
        _titleLabel.Text = GetDoorStatusText(door.State);

        // 创建选项
        CreateOptions(door, player);

        // 显示面板
        ShowPanel();

        GD.Print("[DoorInteractionPanel] 显示门交互面板");
    }

    /// <summary>
    /// 隐藏面板
    /// </summary>
    public void HidePanel()
    {
        _isVisible = false;
        Visible = false;
        _panel.Visible = false;
        _currentDoor = null;
        _player = null;
    }

    /// <summary>
    /// 获取门状态文本
    /// </summary>
    private string GetDoorStatusText(Objects.Door.DoorState state)
    {
        return state switch
        {
            Objects.Door.DoorState.Locked => "🔒 门锁着",
            Objects.Door.DoorState.Unlocked => "🔓 门已解锁",
            Objects.Door.DoorState.Open => "↔️ 门已打开",
            Objects.Door.DoorState.Destroyed => "💥 门已毁坏",
            _ => "门"
        };
    }

    /// <summary>
    /// 创建交互选项
    /// </summary>
    private void CreateOptions(Objects.Door door, Game.Player.Player player)
    {
        // 清除旧选项
        foreach (var child in _optionsContainer.GetChildren())
        {
            child.QueueFree();
        }

        // 根据门状态显示不同选项
        switch (door.State)
        {
            case Objects.Door.DoorState.Locked:
                AddOption("🔑 使用钥匙", () => TryOpenWithKey(door, player), player.HasKey);
                AddOption("💣 使用炸药", () => TryOpenWithExplosive(door, player), player.HasExplosive);
                AddOption("🗣️ 说服开门", () => TryPersuade(door), CanPersuade());
                AddOption("🔍 检查", () => InspectDoor(door), true);
                break;

            case Objects.Door.DoorState.Unlocked:
                AddOption("👋 推开门", () => OpenDoor(door), true);
                break;

            case Objects.Door.DoorState.Open:
                AddOption("✓ 通过", () => PassThrough(door), true);
                _statusLabel.Text = "门已经打开，可以通过";
                _statusLabel.Visible = true;
                break;

            case Objects.Door.DoorState.Destroyed:
                _statusLabel.Text = "门已被炸毁，可以通过";
                _statusLabel.Visible = true;
                break;
        }

        // 添加关闭按钮
        AddCloseButton();
    }

    /// <summary>
    /// 添加选项按钮
    /// </summary>
    private void AddOption(string text, Action action, bool enabled)
    {
        var button = new Button();
        button.Text = text;
        button.Disabled = !enabled;
        button.AddThemeFontSizeOverride("font_size", 18);

        if (!enabled)
        {
            button.Modulate = new Color(0.5f, 0.5f, 0.5f);
        }

        button.Pressed += () =>
        {
            action?.Invoke();
            // 不自动关闭，让用户看到结果
        };

        _optionsContainer.AddChild(button);
    }

    /// <summary>
    /// 添加关闭按钮
    /// </summary>
    private void AddCloseButton()
    {
        var spacer = new Control();
        spacer.CustomMinimumSize = new Vector2(0, 10);
        _optionsContainer.AddChild(spacer);

        var closeButton = new Button();
        closeButton.Text = "关闭";
        closeButton.AddThemeFontSizeOverride("font_size", 16);
        closeButton.Pressed += HidePanel;
        _optionsContainer.AddChild(closeButton);
    }

    /// <summary>
    /// 尝试使用钥匙
    /// </summary>
    private void TryOpenWithKey(Objects.Door door, Game.Player.Player player)
    {
        if (door.OpenWithKey(player))
        {
            _statusLabel.Text = "✓ 钥匙打开了门！";
            _statusLabel.AddThemeColorOverride("font_color", new Color(0.3f, 1f, 0.3f));
            _titleLabel.Text = GetDoorStatusText(door.State);
            
            // 刷新选项
            CreateOptions(door, player);
        }
        else
        {
            _statusLabel.Text = "✗ 你没有钥匙";
            _statusLabel.AddThemeColorOverride("font_color", new Color(1f, 0.3f, 0.3f));
        }
        _statusLabel.Visible = true;
    }

    /// <summary>
    /// 尝试使用炸药
    /// </summary>
    private void TryOpenWithExplosive(Objects.Door door, Game.Player.Player player)
    {
        if (door.OpenWithExplosive(player))
        {
            _statusLabel.Text = "💥 炸药炸开了门！";
            _statusLabel.AddThemeColorOverride("font_color", new Color(1f, 0.5f, 0.2f));
            _titleLabel.Text = GetDoorStatusText(door.State);
            
            // 屏幕震动效果
            ScreenShake();
            
            // 刷新选项
            CreateOptions(door, player);
        }
        else
        {
            _statusLabel.Text = "✗ 你没有炸药";
            _statusLabel.AddThemeColorOverride("font_color", new Color(1f, 0.3f, 0.3f));
        }
        _statusLabel.Visible = true;
    }

    /// <summary>
    /// 尝试说服
    /// </summary>
    private void TryPersuade(Objects.Door door)
    {
        if (door.OpenWithPersuasion())
        {
            _statusLabel.Text = "🗣️ NPC帮你打开了门！";
            _statusLabel.AddThemeColorOverride("font_color", new Color(0.3f, 0.8f, 1f));
            _titleLabel.Text = GetDoorStatusText(door.State);
            
            // 刷新选项
            CreateOptions(door, _player);
        }
        else
        {
            _statusLabel.Text = "✗ 需要先和NPC对话并说服他";
            _statusLabel.AddThemeColorOverride("font_color", new Color(1f, 0.3f, 0.3f));
        }
        _statusLabel.Visible = true;
    }

    /// <summary>
    /// 检查门
    /// </summary>
    private void InspectDoor(Objects.Door door)
    {
        string description = door.State switch
        {
            Objects.Door.DoorState.Locked => "一扇坚固的门，需要钥匙才能打开。看起来也能用炸药炸开...",
            Objects.Door.DoorState.Unlocked => "门没锁，可以直接推开。",
            Objects.Door.DoorState.Open => "门已经打开了。",
            Objects.Door.DoorState.Destroyed => "门被炸毁了，碎片散落一地。",
            _ => "一扇门。"
        };

        _statusLabel.Text = $"🔍 {description}";
        _statusLabel.AddThemeColorOverride("font_color", Colors.White);
        _statusLabel.Visible = true;
    }

    /// <summary>
    /// 推开门
    /// </summary>
    private void OpenDoor(Objects.Door door)
    {
        door.State = Objects.Door.DoorState.Open;
        door.Call("UpdateVisuals");
        
        _statusLabel.Text = "✓ 你推开了门";
        _statusLabel.AddThemeColorOverride("font_color", new Color(0.3f, 1f, 0.3f));
        _titleLabel.Text = GetDoorStatusText(door.State);
        
        CreateOptions(door, _player);
    }

    /// <summary>
    /// 通过门（触发结局）
    /// </summary>
    private void PassThrough(Objects.Door door)
    {
        _statusLabel.Text = "正在逃离...";
        
        // 使用门记录的打开方式来触发结局，避免覆盖为错误的 key
        string method = string.IsNullOrEmpty(door.LastOpenMethod) ? "key" : door.LastOpenMethod;
        MissionManager.Instance?.OnObjectiveCompleted("escape", method);
        
        HidePanel();
    }

    /// <summary>
    /// 检查是否可以说服
    /// </summary>
    private bool CanPersuade()
    {
        return GameState.Instance.TalkedToNpc && !GameState.Instance.KilledNpc;
    }

    /// <summary>
    /// 屏幕震动效果
    /// </summary>
    private void ScreenShake()
    {
        var tween = CreateTween();
        tween.SetLoops(10);
        tween.TweenProperty(GetTree().CurrentScene, "position:x", 5, 0.05f);
        tween.TweenProperty(GetTree().CurrentScene, "position:x", -5, 0.05f);
        tween.Chain().TweenProperty(GetTree().CurrentScene, "position:x", 0, 0.1f);
    }

    private void ShowPanel()
    {
        _isVisible = true;
        Visible = true;
        _panel.Visible = true;
        _statusLabel.Visible = false;

        // 淡入动画
        _panel.Modulate = new Color(1, 1, 1, 1);
    }
}

}
