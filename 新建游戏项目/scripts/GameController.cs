using Godot;
using System;
using Game.Autoload;

namespace Game {
/// <summary>
/// 游戏主控制器 - 负责游戏初始化和流程控制
/// </summary>
public partial class GameController : Node2D
{
    [Export]
    public float MissionTime { get; set; } = 60f;

    public override void _Ready()
    {
        GD.Print("=================================");
        GD.Print("   🎮 玩法验证Demo - 2D逃脱游戏");
        GD.Print("=================================");
        GD.Print("");
        GD.Print("核心玩法:");
        GD.Print("1. ⏱️ 倒计时系统 - 难度决定时间");
        GD.Print("2. 📝 行为记录系统 - 记录所有行为");
        GD.Print("3. 🚪 多种完成方式 - 钥匙/炸药/说服");
        GD.Print("4. 🎬 多结局系统 - 根据行为生成结局");
        GD.Print("");
        GD.Print("难度设置:");
        GD.Print("- 简单: 120秒");
        GD.Print("- 普通: 60秒");
        GD.Print("- 困难: 30秒");
        GD.Print("=================================");

        // 初始化游戏
        InitializeGame();
    }

    private void InitializeGame()
    {
        // 重置所有状态
        GameState.Instance.ResetState();
        GameClock.Instance.ResetTimer();
        
        // 标记游戏开始
        GameState.Instance.StartGame();
        
        // 🔔 关键：开始倒计时！
        GameClock.Instance.StartTimer();
        
        GD.Print("[GameController] ✅ 游戏初始化完成，倒计时已开始！");
        GD.Print($"[GameController] ⏱️ 当前难度: {GameState.Instance.GetDifficultyName(GameState.Instance.CurrentDifficulty)}");
        GD.Print($"[GameController] ⏱️ 剩余时间: {GameClock.Instance.TimeRemaining:F0}秒");
    }

    public override void _Input(InputEvent @event)
    {
        // 调试快捷键
        if (@event is InputEventKey key && key.Pressed)
        {
            switch (key.Keycode)
            {
                case Key.F1:
                    // 显示当前状态
                    GD.Print(GameState.Instance.GetStateSummary());
                    break;
                    
                case Key.F2:
                    // 增加时间（调试用）
                    GameClock.Instance.AddTime(10f);
                    GD.Print("[Debug] ➕ 增加10秒");
                    break;
                    
                case Key.F3:
                    // 减少时间（调试用）
                    GameClock.Instance.SubtractTime(10f);
                    GD.Print("[Debug] ➖ 减少10秒");
                    break;
                    
                case Key.F4:
                    // 切换难度
                    ToggleDifficulty();
                    break;
                    
                case Key.F5:
                    // 重新开始
                    RestartGame();
                    break;
            }
        }
    }
    
    /// <summary>
    /// 切换难度
    /// </summary>
    private void ToggleDifficulty()
    {
        var current = GameState.Instance.CurrentDifficulty;
        var next = current switch
        {
            GameState.DifficultyLevel.Easy => GameState.DifficultyLevel.Normal,
            GameState.DifficultyLevel.Normal => GameState.DifficultyLevel.Hard,
            GameState.DifficultyLevel.Hard => GameState.DifficultyLevel.Easy,
            _ => GameState.DifficultyLevel.Normal
        };
        
        SetDifficultyAndRestart(next);
    }
    
    /// <summary>
    /// 设置难度并重新开始
    /// </summary>
    private void SetDifficultyAndRestart(GameState.DifficultyLevel difficulty)
    {
        GameState.Instance.SetDifficulty(difficulty);
        RestartGame();
    }

    /// <summary>
    /// 重新开始游戏
    /// </summary>
    private void RestartGame()
    {
        GD.Print("[GameController] 🔄 重新开始游戏...");
        
        // 重置所有系统
        GameState.Instance.ResetState();
        GameClock.Instance.ResetTimer();
        MissionManager.Instance.ResetMission();
        
        // 重新加载场景
        GetTree().ReloadCurrentScene();
    }
    
    public override void _Process(double delta)
    {
        // 可以在这里添加游戏流程监控
        // 例如：检查玩家是否卡死等
    }
}

}
