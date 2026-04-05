using Godot;
using System;
using Game.Autoload;

namespace Game.UI {
/// <summary>
/// 倒计时显示UI
/// </summary>
public partial class TimerDisplay : Control
{
    private Label _timeLabel;
    private Label _statusLabel;
    private Label _difficultyLabel;
    private Panel _backgroundPanel;
    private ProgressBar _progressBar;
    
    private Color _normalColor = new Color(1, 1, 1);
    private Color _lowColor = new Color(1, 0.9f, 0.2f);
    private Color _criticalColor = new Color(1, 0.2f, 0.2f);

    public override void _Ready()
    {
        _timeLabel = GetNode<Label>("TimeLabel");
        _statusLabel = GetNode<Label>("StatusLabel");
        _difficultyLabel = GetNodeOrNull<Label>("DifficultyLabel");
        _backgroundPanel = GetNode<Panel>("BackgroundPanel");
        _progressBar = GetNodeOrNull<ProgressBar>("ProgressBar");

        // 连接信号
        GameClock.Instance.TimeUpdated += OnTimeUpdated;
        GameClock.Instance.TimeLow += OnTimeLow;
        GameClock.Instance.TimeCritical += OnTimeCritical;
        GameClock.Instance.TimeUp += OnTimeUp;
        GameClock.Instance.TimerStarted += OnTimerStarted;
        
        // 监听难度变化
        GameState.Instance.DifficultyChanged += OnDifficultyChanged;

        // 初始更新
        UpdateDifficultyDisplay();
        OnTimeUpdated(GameClock.Instance.TimeRemaining);
    }
    
    private void OnDifficultyChanged(GameState.DifficultyLevel difficulty)
    {
        UpdateDifficultyDisplay();
    }
    
    private void UpdateDifficultyDisplay()
    {
        if (_difficultyLabel != null)
        {
            var diff = GameState.Instance.CurrentDifficulty;
            var name = GameState.Instance.GetDifficultyName(diff);
            var time = GameState.Instance.GetTimeByDifficulty(diff);
            _difficultyLabel.Text = $"难度: {name} ({time:F0}秒)";
        }
    }

    private void OnTimeUpdated(float timeRemaining)
    {
        if (_timeLabel != null)
        {
            _timeLabel.Text = GameClock.Instance.GetFormattedTime();
        }

        if (_statusLabel != null)
        {
            _statusLabel.Text = GameClock.Instance.GetTimeStatus();
        }
        
        if (_progressBar != null)
        {
            _progressBar.Value = GameClock.Instance.GetProgress() * 100;
        }

        // 根据时间更新颜色
        UpdateColor(timeRemaining);
    }

    private void UpdateColor(float timeRemaining)
    {
        if (_timeLabel == null) return;

        if (timeRemaining <= GameClock.TIME_CRITICAL)
        {
            _timeLabel.AddThemeColorOverride("font_color", _criticalColor);
            _backgroundPanel.Modulate = new Color(1, 0.3f, 0.3f, 0.4f);
        }
        else if (timeRemaining <= GameClock.TIME_LOW)
        {
            _timeLabel.AddThemeColorOverride("font_color", _lowColor);
            _backgroundPanel.Modulate = new Color(1, 1, 0.3f, 0.3f);
        }
        else
        {
            _timeLabel.AddThemeColorOverride("font_color", _normalColor);
            _backgroundPanel.Modulate = new Color(0.2f, 0.2f, 0.3f, 0.5f);
        }
    }

    private void OnTimeLow()
    {
        // 时间紧张的视觉效果
        var tween = CreateTween();
        tween.SetLoops(3);
        tween.TweenProperty(this, "scale", new Vector2(1.05f, 1.05f), 0.2f);
        tween.TweenProperty(this, "scale", Vector2.One, 0.2f);
        
        if (_statusLabel != null)
        {
            _statusLabel.Text = "⚠️ 时间紧张！";
        }
    }

    private void OnTimeCritical()
    {
        // 危急的视觉效果
        var tween = CreateTween();
        tween.SetLoops(-1);
        tween.TweenProperty(_backgroundPanel, "modulate:a", 0.7f, 0.3f);
        tween.TweenProperty(_backgroundPanel, "modulate:a", 0.4f, 0.3f);
        
        if (_statusLabel != null)
        {
            _statusLabel.Text = "🔴 危急！";
        }
    }

    private void OnTimeUp()
    {
        if (_timeLabel != null)
        {
            _timeLabel.Text = "00:00";
            _timeLabel.AddThemeColorOverride("font_color", new Color(0.5f, 0.5f, 0.5f));
        }
        
        if (_statusLabel != null)
        {
            _statusLabel.Text = "⏹️ 时间到";
        }
        
        if (_progressBar != null)
        {
            _progressBar.Value = 0;
        }
        
        GD.Print("[TimerDisplay] ⏰ 倒计时结束显示更新");
    }
    
    private void OnTimerStarted()
    {
        GD.Print("[TimerDisplay] ▶️ 计时器开始显示");
        if (_statusLabel != null)
        {
            _statusLabel.Text = "进行中";
        }
    }
}

}
