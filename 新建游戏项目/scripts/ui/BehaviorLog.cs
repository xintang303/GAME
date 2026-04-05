using Godot;
using System;
using Game.Autoload;

namespace Game.UI {
/// <summary>
/// 行为记录日志UI
/// </summary>
public partial class BehaviorLog : Control
{
    private VBoxContainer _logContainer;
    private ScrollContainer _scrollContainer;
    private Label _titleLabel;

    [Export]
    public int MaxLogEntries { get; set; } = 20;

    private int _logCount = 0;

    public override void _Ready()
    {
        _logContainer = GetNode<VBoxContainer>("ScrollContainer/LogContainer");
        _scrollContainer = GetNode<ScrollContainer>("ScrollContainer");
        _titleLabel = GetNode<Label>("TitleLabel");

        // 连接信号
        GameState.Instance.BehaviorRecorded += OnBehaviorRecorded;

        // 添加初始日志
        AddLogEntry("游戏开始", "记录你的行为...");
    }

    private void OnBehaviorRecorded(string behaviorType, string detail)
    {
        AddLogEntry(GetBehaviorIcon(behaviorType), detail);
    }

    private void AddLogEntry(string icon, string text)
    {
        if (_logContainer == null) return;

        var entry = new Label();
        entry.Text = $"[{icon}] {text}";
        entry.AddThemeFontSizeOverride("font_size", 14);
        
        // 设置颜色根据行为类型
        entry.AddThemeColorOverride("font_color", GetBehaviorColor(icon));
        
        _logContainer.AddChild(entry);
        _logCount++;

        // 限制日志数量
        while (_logContainer.GetChildCount() > MaxLogEntries)
        {
            _logContainer.GetChild(0).QueueFree();
        }

        // 自动滚动到底部
        CallDeferred(nameof(ScrollToBottom));
    }

    private void ScrollToBottom()
    {
        if (_scrollContainer != null)
        {
            _scrollContainer.ScrollVertical = (int)_scrollContainer.GetVScrollBar().MaxValue;
        }
    }

    private string GetBehaviorIcon(string behaviorType)
    {
        return behaviorType.ToLower() switch
        {
            "kill" => "⚔️",
            "talk" => "💬",
            "persuade" => "🗣️",
            "take_item" => "📦",
            "use_item" => "🔧",
            "explore" => "🔍",
            "destroy" => "💥",
            "system" => "⚙️",
            _ => "📝"
        };
    }

    private Color GetBehaviorColor(string icon)
    {
        return icon switch
        {
            "⚔️" or "💥" => new Color(1, 0.4f, 0.4f),      // 红色 - 暴力
            "💬" or "🗣️" => new Color(0.4f, 0.8f, 1),       // 蓝色 - 对话
            "📦" or "🔧" => new Color(1, 0.8f, 0.4f),       // 橙色 - 物品
            "🔍" => new Color(0.4f, 1, 0.4f),               // 绿色 - 探索
            "⚙️" => new Color(0.7f, 0.7f, 0.7f),            // 灰色 - 系统
            _ => Colors.White
        };
    }

    /// <summary>
    /// 清除日志
    /// </summary>
    public void ClearLog()
    {
        if (_logContainer == null) return;
        
        foreach (var child in _logContainer.GetChildren())
        {
            child.QueueFree();
        }
        _logCount = 0;
    }
}

}
