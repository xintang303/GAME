using Godot;
using System;
using System.Collections.Generic;

namespace Game.Autoload {
/// <summary>
/// 游戏世界状态管理器 - 记录玩家所有行为，影响最终结局
/// </summary>
public partial class GameState : Node
{
    public static GameState Instance { get; private set; }

    // ==================== 难度设置 ====================
    public enum DifficultyLevel { Easy, Normal, Hard }
    
    /// <summary>
    /// 当前难度
    /// </summary>
    public DifficultyLevel CurrentDifficulty { get; private set; } = DifficultyLevel.Normal;
    
    /// <summary>
    /// 根据难度获取初始时间（秒）
    /// </summary>
    public float GetTimeByDifficulty(DifficultyLevel difficulty)
    {
        return difficulty switch
        {
            DifficultyLevel.Easy => 120f,   // 简单：2分钟
            DifficultyLevel.Normal => 60f,  // 普通：1分钟
            DifficultyLevel.Hard => 30f,    // 困难：30秒
            _ => 60f
        };
    }
    
    /// <summary>
    /// 获取当前难度的初始时间
    /// </summary>
    public float CurrentDifficultyTime => GetTimeByDifficulty(CurrentDifficulty);
    
    /// <summary>
    /// 获取难度名称
    /// </summary>
    public string GetDifficultyName(DifficultyLevel difficulty)
    {
        return difficulty switch
        {
            DifficultyLevel.Easy => "简单",
            DifficultyLevel.Normal => "普通",
            DifficultyLevel.Hard => "困难",
            _ => "未知"
        };
    }

    // ==================== 行为记录 ====================
    
    // NPC 相关行为
    public bool KilledNpc { get; set; } = false;
    public bool TalkedToNpc { get; set; } = false;
    public bool PersuadedNpc { get; set; } = false;
    
    // 物品相关行为
    public bool TookKey { get; set; } = false;
    public bool TookExplosive { get; set; } = false;
    public bool UsedKey { get; set; } = false;
    public bool UsedExplosive { get; set; } = false;
    
    // 任务完成方式
    public enum CompletionMethod { None, Key, Explosive, Persuasion }
    public CompletionMethod MissionCompletion { get; set; } = CompletionMethod.None;
    
    // 其他行为记录
    public int RoomsExplored { get; set; } = 0;
    public bool DestroyedFacility { get; set; } = false;
    public List<string> InteractedObjects { get; set; } = new();
    
    // 时间记录
    public float TimeRemainingWhenCompleted { get; set; } = 0f;
    
    // 游戏状态
    public bool IsGameStarted { get; private set; } = false;
    public bool IsGameEnded { get; private set; } = false;
    public bool IsTimeUpEnding { get; private set; } = false;

    // ==================== 信号 ====================
    [Signal]
    public delegate void BehaviorRecordedEventHandler(string behaviorType, string detail);
    
    [Signal]
    public delegate void StateChangedEventHandler();
    
    [Signal]
    public delegate void DifficultyChangedEventHandler(DifficultyLevel newDifficulty);
    
    [Signal]
    public delegate void GameStartedEventHandler();
    
    [Signal]
    public delegate void GameEndedEventHandler(bool isTimeUp);

    public override void _Ready()
    {
        Instance = this;
        GD.Print($"[GameState] 世界状态系统已初始化，当前难度: {GetDifficultyName(CurrentDifficulty)}");
    }

    /// <summary>
    /// 设置游戏难度
    /// </summary>
    public void SetDifficulty(DifficultyLevel difficulty)
    {
        CurrentDifficulty = difficulty;
        EmitSignal(SignalName.DifficultyChanged, (int)difficulty);
        GD.Print($"[GameState] 难度设置为: {GetDifficultyName(difficulty)} ({GetTimeByDifficulty(difficulty)}秒)");
    }

    /// <summary>
    /// 开始游戏
    /// </summary>
    public void StartGame()
    {
        IsGameStarted = true;
        IsGameEnded = false;
        IsTimeUpEnding = false;
        EmitSignal(SignalName.GameStarted);
        GD.Print("[GameState] 游戏开始！");
    }

    /// <summary>
    /// 结束游戏
    /// </summary>
    public void EndGame(bool isTimeUp = false)
    {
        IsGameEnded = true;
        IsTimeUpEnding = isTimeUp;
        EmitSignal(SignalName.GameEnded, isTimeUp);
        GD.Print($"[GameState] 游戏结束！{(isTimeUp ? "(时间到)" : "")}");
    }

    /// <summary>
    /// 记录一个行为
    /// </summary>
    public void RecordBehavior(string behaviorType, string detail = "")
    {
        EmitSignal(SignalName.BehaviorRecorded, behaviorType, detail);
        EmitSignal(SignalName.StateChanged);
        GD.Print($"[GameState] 记录行为: {behaviorType} - {detail}");
    }

    /// <summary>
    /// 记录NPC互动
    /// </summary>
    public void RecordNpcInteraction(bool killed, bool talked, bool persuaded)
    {
        KilledNpc = killed;
        TalkedToNpc = talked;
        PersuadedNpc = persuaded;
        
        if (killed) RecordBehavior("kill", "杀死了NPC");
        if (talked) RecordBehavior("talk", "与NPC对话");
        if (persuaded) RecordBehavior("persuade", "说服了NPC");
    }

    /// <summary>
    /// 记录物品获取
    /// </summary>
    public void RecordItemTaken(string itemName)
    {
        switch (itemName.ToLower())
        {
            case "key":
                TookKey = true;
                RecordBehavior("take_item", "获取了钥匙");
                break;
            case "explosive":
                TookExplosive = true;
                RecordBehavior("take_item", "获取了炸药");
                break;
        }
    }

    /// <summary>
    /// 记录物品使用
    /// </summary>
    public void RecordItemUsed(string itemName)
    {
        switch (itemName.ToLower())
        {
            case "key":
                UsedKey = true;
                MissionCompletion = CompletionMethod.Key;
                RecordBehavior("use_item", "使用钥匙开门");
                break;
            case "explosive":
                UsedExplosive = true;
                MissionCompletion = CompletionMethod.Explosive;
                RecordBehavior("use_item", "使用炸药炸门");
                break;
        }
    }

    /// <summary>
    /// 记录说服成功
    /// </summary>
    public void RecordPersuasionSuccess()
    {
        PersuadedNpc = true;
        MissionCompletion = CompletionMethod.Persuasion;
        RecordBehavior("persuade", "说服NPC开门");
    }

    /// <summary>
    /// 记录探索
    /// </summary>
    public void RecordExploration(string roomName)
    {
        if (!InteractedObjects.Contains(roomName))
        {
            InteractedObjects.Add(roomName);
            RoomsExplored++;
            RecordBehavior("explore", $"探索了: {roomName}");
        }
    }

    /// <summary>
    /// 获取当前世界状态摘要
    /// </summary>
    public string GetStateSummary()
    {
        return $"""
        === 世界状态 ===
        难度: {GetDifficultyName(CurrentDifficulty)} ({CurrentDifficultyTime}秒)
        游戏状态: {(IsGameStarted ? (IsGameEnded ? "已结束" : "进行中") : "未开始")}
        NPC状态: {(KilledNpc ? "已死亡" : PersuadedNpc ? "被说服" : TalkedToNpc ? "已对话" : "未接触")}
        物品: 钥匙{(TookKey ? "✓" : "✗")} 炸药{(TookExplosive ? "✓" : "✗")}
        完成方式: {MissionCompletion}
        探索区域: {RoomsExplored}
        剩余时间: {TimeRemainingWhenCompleted:F1}秒
        """;
    }

    /// <summary>
    /// 重置所有状态（新游戏）
    /// </summary>
    public void ResetState()
    {
        KilledNpc = false;
        TalkedToNpc = false;
        PersuadedNpc = false;
        TookKey = false;
        TookExplosive = false;
        UsedKey = false;
        UsedExplosive = false;
        MissionCompletion = CompletionMethod.None;
        RoomsExplored = 0;
        DestroyedFacility = false;
        InteractedObjects.Clear();
        TimeRemainingWhenCompleted = 0f;
        IsGameStarted = false;
        IsGameEnded = false;
        IsTimeUpEnding = false;
        
        RecordBehavior("system", "游戏状态已重置");
    }
}

}
