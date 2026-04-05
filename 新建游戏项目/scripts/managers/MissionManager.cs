using Godot;
using System;
using System.Collections.Generic;
using Game.Autoload;

namespace Game {
/// <summary>
/// 任务管理器 - 控制任务流程和目标
/// </summary>
public partial class MissionManager : Node
{
    public static MissionManager Instance { get; private set; }

    // 当前任务
    public string CurrentMission { get; private set; } = "escape";
    
    // 任务状态
    public enum MissionStatus { NotStarted, InProgress, Completed, Failed }
    public MissionStatus Status { get; private set; } = MissionStatus.NotStarted;

    // 任务目标
    public Dictionary<string, bool> Objectives { get; private set; } = new();
    
    // 完成方式
    public string CompletionMethod { get; private set; } = "";

    // ==================== 信号 ====================
    [Signal]
    public delegate void MissionStartedEventHandler(string missionId);

    [Signal]
    public delegate void MissionCompletedEventHandler(string missionId, string method);

    [Signal]
    public delegate void MissionFailedEventHandler(string missionId, string reason);

    [Signal]
    public delegate void ObjectiveUpdatedEventHandler(string objectiveId, bool completed);

    public override void _Ready()
    {
        Instance = this;
        GD.Print("[MissionManager] 任务管理器已初始化");
    }

    /// <summary>
    /// 开始任务
    /// </summary>
    public void StartMission(string missionId)
    {
        CurrentMission = missionId;
        Status = MissionStatus.InProgress;
        Objectives.Clear();
        CompletionMethod = "";

        // 初始化任务目标
        switch (missionId)
        {
            case "escape":
                Objectives.Add("find_item", false);
                Objectives.Add("escape", false);
                break;
        }

        // 启动倒计时
        GameClock.Instance.StartTimer();

        EmitSignal(SignalName.MissionStarted, missionId);
        GD.Print($"[MissionManager] 任务开始: {missionId}");
    }

    /// <summary>
    /// 更新任务目标
    /// </summary>
    public void UpdateObjective(string objectiveId, bool completed)
    {
        if (Objectives.ContainsKey(objectiveId))
        {
            Objectives[objectiveId] = completed;
            EmitSignal(SignalName.ObjectiveUpdated, objectiveId, completed);
            GD.Print($"[MissionManager] 目标更新: {objectiveId} = {completed}");
            
            CheckMissionCompletion();
        }
    }

    /// <summary>
    /// 目标完成回调
    /// </summary>
    public void OnObjectiveCompleted(string objectiveId, string method)
    {
        if (objectiveId == "escape")
        {
            CompleteMission(method);
        }
        else
        {
            UpdateObjective(objectiveId, true);
        }
    }

    /// <summary>
    /// 检查任务是否完成
    /// </summary>
    private void CheckMissionCompletion()
    {
        foreach (var objective in Objectives.Values)
        {
            if (!objective) return; // 还有目标未完成
        }

        // 所有目标完成
        CompleteMission("default");
    }

    /// <summary>
    /// 完成任务
    /// </summary>
    public void CompleteMission(string method)
    {
        if (Status == MissionStatus.Completed) return;

        Status = MissionStatus.Completed;
        CompletionMethod = method;
        
        // 暂停倒计时并记录剩余时间
        GameClock.Instance.PauseTimer();
        GameState.Instance.TimeRemainingWhenCompleted = GameClock.Instance.TimeRemaining;

        EmitSignal(SignalName.MissionCompleted, CurrentMission, method);
        GD.Print($"[MissionManager] 任务完成: {CurrentMission}, 方式: {method}");

        // 触发结局
        EndingManager.Instance.ResolveEnding();
    }

    /// <summary>
    /// 任务失败
    /// </summary>
    public void FailMission(string reason)
    {
        if (Status == MissionStatus.Completed || Status == MissionStatus.Failed) return;

        Status = MissionStatus.Failed;
        
        GameClock.Instance.PauseTimer();

        EmitSignal(SignalName.MissionFailed, CurrentMission, reason);
        GD.Print($"[MissionManager] 任务失败: {CurrentMission}, 原因: {reason}");

        // 触发失败结局
        EndingManager.Instance.ResolveEnding();
    }

    /// <summary>
    /// 获取任务进度
    /// </summary>
    public float GetProgress()
    {
        if (Objectives.Count == 0) return 0f;
        
        int completed = 0;
        foreach (var obj in Objectives.Values)
        {
            if (obj) completed++;
        }
        return (float)completed / Objectives.Count;
    }

    /// <summary>
    /// 重置任务
    /// </summary>
    public void ResetMission()
    {
        Status = MissionStatus.NotStarted;
        Objectives.Clear();
        CompletionMethod = "";
        GD.Print("[MissionManager] 任务已重置");
    }

    public override void _Process(double delta)
    {
        // 检查时间是否用完
        if (Status == MissionStatus.InProgress && GameClock.Instance.IsTimeUp)
        {
            FailMission("timeout");
        }
    }
}

}
