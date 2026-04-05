using Godot;
using System;
using Game.Autoload;

namespace Game.UI {
/// <summary>
/// 游戏主HUD控制器
/// </summary>
public partial class GameHUD : Control
{
    private TimerDisplay _timerDisplay;
    private BehaviorLog _behaviorLog;
    private InventoryDisplay _inventoryDisplay;
    private Label _controlsLabel;
    private Label _missionLabel;

    public override void _Ready()
    {
        AddToGroup("hud");

        _timerDisplay = GetNode<TimerDisplay>("TimerDisplay");
        _behaviorLog = GetNode<BehaviorLog>("BehaviorLog");
        _inventoryDisplay = GetNode<InventoryDisplay>("InventoryDisplay");
        _controlsLabel = GetNode<Label>("ControlsLabel");
        _missionLabel = GetNode<Label>("MissionLabel");

        // 连接任务信号
        MissionManager.Instance.MissionStarted += OnMissionStarted;
        MissionManager.Instance.ObjectiveUpdated += OnObjectiveUpdated;

        // 显示控制说明
        ShowControls();
    }

    private void OnMissionStarted(string missionId)
    {
        if (_missionLabel != null)
        {
            _missionLabel.Text = $"任务: {GetMissionName(missionId)}";
        }
    }

    private void OnObjectiveUpdated(string objectiveId, bool completed)
    {
        // 可以在这里更新目标显示
    }

    private string GetMissionName(string missionId)
    {
        return missionId switch
        {
            "escape" => "逃离设施",
            _ => missionId
        };
    }

    private void ShowControls()
    {
        if (_controlsLabel != null)
        {
            _controlsLabel.Text = """
            控制说明:
            WASD / 方向键 - 移动
            E / 鼠标左键 - 与对象交互
            1 - 快捷使用钥匙
            2 - 快捷使用炸药
            
            难度切换:
            F4 - 循环切换难度
            F5 - 重新开始
            """;
        }
    }

    /// <summary>
    /// 隐藏控制说明
    /// </summary>
    public void HideControls()
    {
        if (_controlsLabel != null)
        {
            _controlsLabel.Visible = false;
        }
    }

    /// <summary>
    /// 显示临时消息
    /// </summary>
    public void ShowMessage(string message, float duration = 3f)
    {
        var label = new Label();
        label.Text = message;
        label.AddThemeFontSizeOverride("font_size", 20);
        label.AddThemeColorOverride("font_color", Colors.Yellow);
        label.HorizontalAlignment = HorizontalAlignment.Center;
        
        AddChild(label);
        label.Position = new Vector2(Size.X / 2 - 100, Size.Y / 2);

        // 淡出动画
        var tween = CreateTween();
        tween.TweenProperty(label, "modulate:a", 0, duration);
        tween.TweenCallback(Callable.From(() => label.QueueFree()));
    }
}

}
