using Godot;
using System;

namespace Game.Autoload {
/// <summary>
/// 全局倒计时系统 - 时间影响游戏结局
/// </summary>
public partial class GameClock : Node
{
    public static GameClock Instance { get; private set; }

    // 当前设置的最大时间
    public float MaxTime { get; private set; } = 60f;

    // 是否正在运行
    public bool IsRunning { get; private set; } = false;

    // 当前剩余时间
    public float TimeRemaining { get; private set; }
    
    // 时间状态
    public bool IsTimeUp => TimeRemaining <= 0;
    
    // 是否已经触发过超时
    public bool HasTriggeredTimeUp { get; private set; } = false;
    
    // 时间阈值（用于不同结局）
    public const float TIME_CRITICAL = 10f;  // 危急
    public const float TIME_LOW = 30f;       // 紧张
    public const float TIME_COMFORTABLE = 45f; // 充裕

    // ==================== 信号 ====================
    [Signal]
    public delegate void TimeUpdatedEventHandler(float timeRemaining);
    
    [Signal]
    public delegate void TimeLowEventHandler();
    
    [Signal]
    public delegate void TimeCriticalEventHandler();
    
    /// <summary>
    /// 时间到时触发 - 连接到结局系统
    /// </summary>
    [Signal]
    public delegate void TimeUpEventHandler();
    
    [Signal]
    public delegate void TimerStartedEventHandler();
    
    [Signal]
    public delegate void TimerPausedEventHandler();
    
    [Signal]
    public delegate void TimerResetEventHandler();

    private bool _lowWarningTriggered = false;
    private bool _criticalWarningTriggered = false;

    public override void _Ready()
    {
        Instance = this;
        
        // 根据当前难度初始化时间
        float time = GameState.Instance.CurrentDifficultyTime;
        MaxTime = time;
        TimeRemaining = time;
        
        GD.Print($"[GameClock] 倒计时系统已初始化，难度: {GameState.Instance.GetDifficultyName(GameState.Instance.CurrentDifficulty)}，总时间: {MaxTime}秒");
    }

    public override void _Process(double delta)
    {
        if (!IsRunning || IsTimeUp || HasTriggeredTimeUp) return;

        TimeRemaining -= (float)delta;
        
        if (TimeRemaining <= 0)
        {
            TimeRemaining = 0;
            IsRunning = false;
            HasTriggeredTimeUp = true;
            
            GD.Print("[GameClock] ⏰ 时间到！倒计时结束！");
            EmitSignal(SignalName.TimeUp);
        }
        else
        {
            // 检查时间阈值
            CheckTimeThresholds();
        }

        EmitSignal(SignalName.TimeUpdated, TimeRemaining);
    }

    private void CheckTimeThresholds()
    {
        if (!_criticalWarningTriggered && TimeRemaining <= TIME_CRITICAL)
        {
            _criticalWarningTriggered = true;
            EmitSignal(SignalName.TimeCritical);
            GD.Print("[GameClock] ⚠️ 时间危急！");
        }
        else if (!_lowWarningTriggered && TimeRemaining <= TIME_LOW)
        {
            _lowWarningTriggered = true;
            EmitSignal(SignalName.TimeLow);
            GD.Print("[GameClock] ⚠️ 时间紧张！");
        }
    }

    /// <summary>
    /// 开始倒计时 - 游戏开始时调用
    /// </summary>
    public void StartTimer()
    {
        if (HasTriggeredTimeUp) return;
        
        IsRunning = true;
        EmitSignal(SignalName.TimerStarted);
        GD.Print($"[GameClock] ▶️ 倒计时开始 - 剩余: {TimeRemaining:F1}秒");
    }

    /// <summary>
    /// 暂停倒计时
    /// </summary>
    public void PauseTimer()
    {
        IsRunning = false;
        EmitSignal(SignalName.TimerPaused);
        GD.Print($"[GameClock] ⏸️ 倒计时暂停 - 剩余: {TimeRemaining:F1}秒");
    }

    /// <summary>
    /// 停止倒计时
    /// </summary>
    public void StopTimer()
    {
        IsRunning = false;
        GD.Print("[GameClock] ⏹️ 倒计时停止");
    }

    /// <summary>
    /// 重置倒计时
    /// </summary>
    public void ResetTimer()
    {
        IsRunning = false;
        HasTriggeredTimeUp = false;
        
        // 根据当前难度重新设置时间
        MaxTime = GameState.Instance.CurrentDifficultyTime;
        TimeRemaining = MaxTime;
        
        _lowWarningTriggered = false;
        _criticalWarningTriggered = false;
        
        EmitSignal(SignalName.TimerReset);
        EmitSignal(SignalName.TimeUpdated, TimeRemaining);
        GD.Print($"[GameClock] 🔄 倒计时重置 - {MaxTime}秒");
    }

    /// <summary>
    /// 根据难度初始化时间
    /// </summary>
    public void InitializeForDifficulty(GameState.DifficultyLevel difficulty)
    {
        float time = GameState.Instance.GetTimeByDifficulty(difficulty);
        MaxTime = time;
        TimeRemaining = time;
        HasTriggeredTimeUp = false;
        _lowWarningTriggered = false;
        _criticalWarningTriggered = false;
        
        EmitSignal(SignalName.TimeUpdated, TimeRemaining);
        GD.Print($"[GameClock] 📊 难度设置为 {GameState.Instance.GetDifficultyName(difficulty)}: {time}秒");
    }

    /// <summary>
    /// 设置自定义时间
    /// </summary>
    public void SetCustomTime(float seconds)
    {
        MaxTime = seconds;
        TimeRemaining = seconds;
        HasTriggeredTimeUp = false;
        _lowWarningTriggered = false;
        _criticalWarningTriggered = false;
        EmitSignal(SignalName.TimeUpdated, TimeRemaining);
        GD.Print($"[GameClock] ⏱️ 自定义时间: {seconds}秒");
    }

    /// <summary>
    /// 增加时间
    /// </summary>
    public void AddTime(float seconds)
    {
        if (HasTriggeredTimeUp) return;
        
        TimeRemaining += seconds;
        if (TimeRemaining > MaxTime) TimeRemaining = MaxTime;
        
        // 重置警告标志（如果回到安全时间）
        if (TimeRemaining > TIME_LOW) _lowWarningTriggered = false;
        if (TimeRemaining > TIME_CRITICAL) _criticalWarningTriggered = false;
        
        EmitSignal(SignalName.TimeUpdated, TimeRemaining);
        GD.Print($"[GameClock] ➕ 增加 {seconds}秒，剩余: {TimeRemaining:F1}秒");
    }

    /// <summary>
    /// 减少时间
    /// </summary>
    public void SubtractTime(float seconds)
    {
        if (HasTriggeredTimeUp) return;
        
        TimeRemaining -= seconds;
        if (TimeRemaining < 0) TimeRemaining = 0;
        EmitSignal(SignalName.TimeUpdated, TimeRemaining);
        GD.Print($"[GameClock] ➖ 减少 {seconds}秒，剩余: {TimeRemaining:F1}秒");
    }

    /// <summary>
    /// 获取时间状态的描述
    /// </summary>
    public string GetTimeStatus()
    {
        if (IsTimeUp) return "时间到";
        if (TimeRemaining <= TIME_CRITICAL) return "危急";
        if (TimeRemaining <= TIME_LOW) return "紧张";
        if (TimeRemaining <= TIME_COMFORTABLE) return "一般";
        return "充裕";
    }

    /// <summary>
    /// 获取格式化的剩余时间字符串 (MM:SS)
    /// </summary>
    public string GetFormattedTime()
    {
        int minutes = Mathf.FloorToInt(TimeRemaining / 60);
        int seconds = Mathf.FloorToInt(TimeRemaining % 60);
        return $"{minutes:D2}:{seconds:D2}";
    }

    /// <summary>
    /// 获取详细格式化的剩余时间字符串 (MM:SS.mm)
    /// </summary>
    public string GetDetailedTime()
    {
        int minutes = Mathf.FloorToInt(TimeRemaining / 60);
        int seconds = Mathf.FloorToInt(TimeRemaining % 60);
        int millis = Mathf.FloorToInt((TimeRemaining % 1) * 100);
        return $"{minutes:D2}:{seconds:D2}.{millis:D2}";
    }

    /// <summary>
    /// 获取时间评级（用于结局计算）
    /// </summary>
    public TimeRating GetTimeRating()
    {
        if (IsTimeUp) return TimeRating.Timeout;
        if (TimeRemaining <= TIME_CRITICAL) return TimeRating.Critical;
        if (TimeRemaining <= TIME_LOW) return TimeRating.Low;
        if (TimeRemaining <= TIME_COMFORTABLE) return TimeRating.Moderate;
        return TimeRating.High;
    }

    /// <summary>
    /// 获取进度百分比 (0-1)
    /// </summary>
    public float GetProgress()
    {
        if (MaxTime <= 0) return 0;
        return TimeRemaining / MaxTime;
    }

    public enum TimeRating
    {
        Timeout,    // 超时
        Critical,   // 危急 (<10s)
        Low,        // 紧张 (<30s)
        Moderate,   // 一般 (<45s)
        High        // 充裕 (>45s)
    }
}

}
