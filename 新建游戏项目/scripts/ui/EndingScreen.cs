using Godot;
using System;
using Game.Autoload;

namespace Game.UI {
/// <summary>
/// 结局展示屏幕
/// </summary>
public partial class EndingScreen : Control
{
    private Label _titleLabel;
    private Label _ratingLabel;
    private Label _descriptionLabel;
    private Label _typeLabel;
    private VBoxContainer _statsContainer;
    private Button _restartButton;
    private Button _quitButton;
    private Panel _mainPanel;

    public override void _Ready()
    {
        _titleLabel = GetNode<Label>("MainPanel/TitleLabel");
        _ratingLabel = GetNode<Label>("MainPanel/RatingLabel");
        _descriptionLabel = GetNode<Label>("MainPanel/DescriptionLabel");
        _typeLabel = GetNodeOrNull<Label>("MainPanel/TypeLabel");
        _statsContainer = GetNode<VBoxContainer>("MainPanel/StatsContainer");
        _restartButton = GetNode<Button>("MainPanel/ButtonContainer/RestartButton");
        _quitButton = GetNode<Button>("MainPanel/ButtonContainer/QuitButton");
        _mainPanel = GetNode<Panel>("MainPanel");

        // 连接按钮
        _restartButton.Pressed += OnRestart;
        _quitButton.Pressed += OnQuit;

        // 连接结局信号
        EndingManager.Instance.EndingResolved += OnEndingResolved;
        
        // 初始隐藏
        Visible = false;
    }

    private void OnEndingResolved(int endingType, string title, string description)
    {
        var ending = (EndingManager.EndingType)endingType;
        var rating = EndingManager.Instance.GetEndingRating(ending);
        var color = EndingManager.Instance.GetEndingColor(ending);
        bool isBadEnding = EndingManager.Instance.IsBadEnding(ending);
        bool isTimeUp = GameState.Instance.IsTimeUpEnding;

        // 设置文本
        _titleLabel.Text = title;
        _ratingLabel.Text = $"评级: {rating}";
        _descriptionLabel.Text = description;
        
        // 如果是超时结局，显示特殊标记
        if (_typeLabel != null)
        {
            if (isTimeUp)
            {
                _typeLabel.Text = "⏰ 时间到结局";
                _typeLabel.AddThemeColorOverride("font_color", new Color(1, 0.4f, 0.4f));
            }
            else if (isBadEnding)
            {
                _typeLabel.Text = "💀 失败结局";
                _typeLabel.AddThemeColorOverride("font_color", new Color(0.8f, 0.3f, 0.3f));
            }
            else
            {
                _typeLabel.Text = "✨ 成功逃脱";
                _typeLabel.AddThemeColorOverride("font_color", new Color(0.3f, 0.8f, 0.3f));
            }
        }

        // 设置颜色
        _ratingLabel.AddThemeColorOverride("font_color", color);
        _titleLabel.AddThemeColorOverride("font_color", color);

        // 更新统计
        UpdateStats();

        // 显示结局屏幕
        ShowEnding();
    }

    private void UpdateStats()
    {
        // 清除旧统计
        foreach (var child in _statsContainer.GetChildren())
        {
            child.QueueFree();
        }

        var state = GameState.Instance;

        // 添加统计项
        AddStatItem("🎮 难度", $"{state.GetDifficultyName(state.CurrentDifficulty)} ({state.CurrentDifficultyTime:F0}秒)");
        AddStatItem("⏱️ 剩余时间", $"{state.TimeRemainingWhenCompleted:F1}秒");
        AddStatItem("🎯 完成方式", GetCompletionMethodText(state.MissionCompletion));
        AddStatItem("💀 杀死NPC", state.KilledNpc ? "是" : "否");
        AddStatItem("💬 对话", state.TalkedToNpc ? "是" : "否");
        AddStatItem("🗣️ 说服", state.PersuadedNpc ? "是" : "否");
        AddStatItem("🔑 获取钥匙", state.TookKey ? "是" : "否");
        AddStatItem("💣 获取炸药", state.TookExplosive ? "是" : "否");
        AddStatItem("🔍 探索区域", state.RoomsExplored.ToString());
        AddStatItem("💥 破坏设施", state.DestroyedFacility ? "是" : "否");
    }
    
    private string GetCompletionMethodText(GameState.CompletionMethod method)
    {
        return method switch
        {
            GameState.CompletionMethod.Key => "使用钥匙",
            GameState.CompletionMethod.Explosive => "使用炸药",
            GameState.CompletionMethod.Persuasion => "说服NPC",
            _ => "未完成"
        };
    }

    private void AddStatItem(string label, string value)
    {
        var hbox = new HBoxContainer();
        
        var labelNode = new Label();
        labelNode.Text = label + ": ";
        labelNode.AddThemeFontSizeOverride("font_size", 16);
        
        var valueNode = new Label();
        valueNode.Text = value;
        valueNode.AddThemeFontSizeOverride("font_size", 16);
        valueNode.AddThemeColorOverride("font_color", new Color(0.8f, 0.8f, 1));
        
        hbox.AddChild(labelNode);
        hbox.AddChild(valueNode);
        
        _statsContainer.AddChild(hbox);
    }

    private void ShowEnding()
    {
        Visible = true;
        
        // 动画效果
        _mainPanel.Scale = Vector2.Zero;
        _mainPanel.Modulate = new Color(1, 1, 1, 0);

        var tween = CreateTween();
        tween.SetEase(Tween.EaseType.Out);
        tween.SetTrans(Tween.TransitionType.Back);
        tween.TweenProperty(_mainPanel, "scale", Vector2.One, 0.5f);
        tween.Parallel().TweenProperty(_mainPanel, "modulate", new Color(1, 1, 1, 1), 0.3f);
        
        GD.Print("[EndingScreen] 🎬 结局画面已显示");
    }

    private void OnRestart()
    {
        GD.Print("[EndingScreen] 🔄 重新开始...");
        
        // 重置游戏状态
        GameState.Instance.ResetState();
        GameClock.Instance.ResetTimer();
        MissionManager.Instance.ResetMission();

        // 重新加载场景
        GetTree().ReloadCurrentScene();
    }

    private void OnQuit()
    {
        GD.Print("[EndingScreen] 👋 退出游戏");
        GetTree().Quit();
    }
}

}
