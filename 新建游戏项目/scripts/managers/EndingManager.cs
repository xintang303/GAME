using Godot;
using System;
using Game.Autoload;

namespace Game {
/// <summary>
/// 结局管理器 - 根据玩家行为和时间计算结局
/// </summary>
public partial class EndingManager : Node
{
    public static EndingManager Instance { get; private set; }

    // 结局类型
    public enum EndingType
    {
        // 成功结局
        PerfectEscape,      // 完美逃脱 - 说服NPC，时间充裕
        StealthEscape,      // 潜行逃脱 - 使用钥匙，未杀人，时间充裕
        HeroEscape,         // 英雄逃脱 - 救人一起逃
        NormalEscape,       // 普通逃脱
        RushEscape,         // 匆忙逃脱 - 时间紧迫
        BarelyEscape,       // 勉强逃脱 - 时间临界
        
        // 特殊成功结局
        PacifistEnding,     // 和平主义者 - 未伤害任何人
        LoneWolfEnding,     // 独狼 - 独自逃脱，无视NPC
        
        // 失败结局
        Trapped,            // 被困 - 超时未完成
        Killed,             // 死亡
        ViolentDemise,      // 暴力致死 - 过度使用炸药
        
        // 混合结局
        ViolentEscape,      // 暴力逃脱 - 杀人但成功逃出
        SacrificeEscape,    // 牺牲逃脱 - NPC死亡但自己逃出
        ExplosionEscape,    // 爆炸逃脱 - 使用炸药逃出
    }

    public EndingType CurrentEnding { get; private set; } = EndingType.Trapped;
    
    /// <summary>
    /// 是否是因为时间到而触发结局
    /// </summary>
    public bool IsTimeUpEnding { get; private set; } = false;

    // ==================== 信号 ====================
    [Signal]
    public delegate void EndingResolvedEventHandler(int endingType, string endingTitle, string endingDescription);
    
    [Signal]
    public delegate void EndingStartedEventHandler();

    public override void _Ready()
    {
        Instance = this;
        
        // 连接倒计时结束信号
        GameClock.Instance.TimeUp += OnTimeUp;
        
        GD.Print("[EndingManager] 结局管理器已初始化");
    }
    
    /// <summary>
    /// 倒计时结束处理 - 强制进入结局
    /// </summary>
    private void OnTimeUp()
    {
        GD.Print("[EndingManager] ⏰ 收到时间到信号，强制触发结局");
        
        // 标记为时间到结局
        IsTimeUpEnding = true;
        GameState.Instance.EndGame(true);
        
        // 计算超时结局
        ResolveEnding(true);
    }

    /// <summary>
    /// 计算并触发结局
    /// </summary>
    /// <param name="forceTimeUp">是否强制按超时处理</param>
    public void ResolveEnding(bool forceTimeUp = false)
    {
        // 如果已经触发过结局，不再重复
        if (GameState.Instance.IsGameEnded && !forceTimeUp) return;
        
        var state = GameState.Instance;
        var timeRating = GameClock.Instance.GetTimeRating();
        var method = state.MissionCompletion;
        
        // 如果是强制超时或实际超时
        bool isTimeUp = forceTimeUp || GameClock.Instance.IsTimeUp;

        GD.Print("=================================");
        GD.Print("[EndingManager] 📊 开始计算结局...");
        GD.Print($"- 是否超时: {isTimeUp}");
        GD.Print($"- 完成方式: {method}");
        GD.Print($"- 杀死NPC: {state.KilledNpc}");
        GD.Print($"- 说服NPC: {state.PersuadedNpc}");
        GD.Print($"- 时间评级: {timeRating}");
        GD.Print($"- 破坏设施: {state.DestroyedFacility}");
        GD.Print("=================================");

        CurrentEnding = CalculateEnding(state, timeRating, method, isTimeUp);

        var (title, description) = GetEndingText(CurrentEnding);
        
        // 标记游戏结束
        if (!state.IsGameEnded)
        {
            state.EndGame(isTimeUp);
        }
        
        EmitSignal(SignalName.EndingStarted);
        EmitSignal(SignalName.EndingResolved, (int)CurrentEnding, title, description);
        
        GD.Print($"[EndingManager] 🎬 结局已确定: [{GetEndingRating(CurrentEnding)}] {title}");
    }

    /// <summary>
    /// 计算结局
    /// </summary>
    private EndingType CalculateEnding(GameState state, GameClock.TimeRating timeRating, GameState.CompletionMethod method, bool isTimeUp)
    {
        // ========== 超时结局（最优先）==========
        if (isTimeUp || timeRating == GameClock.TimeRating.Timeout)
        {
            // 检查是否已经完成逃脱（在最后一刻）
            if (method != GameState.CompletionMethod.None)
            {
                // 最后一刻逃脱 - 勉强逃脱
                return EndingType.BarelyEscape;
            }
            
            // 真正的超时失败
            return EndingType.Trapped;
        }

        // ========== 成功逃脱结局 ==========
        
        // 和平主义者结局（未伤害任何人 + 说服成功）
        if (!state.KilledNpc && state.PersuadedNpc && method == GameState.CompletionMethod.Persuasion)
        {
            if (timeRating >= GameClock.TimeRating.Moderate)
                return EndingType.PacifistEnding;
        }

        // 完美逃脱（说服 + 时间充裕）
        if (state.PersuadedNpc && method == GameState.CompletionMethod.Persuasion && timeRating >= GameClock.TimeRating.High)
        {
            return EndingType.PerfectEscape;
        }

        // 潜行结局（钥匙 + 未杀人 + 时间充裕）
        if (method == GameState.CompletionMethod.Key && !state.KilledNpc && timeRating >= GameClock.TimeRating.Moderate)
        {
            return EndingType.StealthEscape;
        }

        // 爆炸结局（使用炸药逃脱）
        if (method == GameState.CompletionMethod.Explosive)
        {
            if (state.DestroyedFacility)
                return EndingType.ExplosionEscape;
        }

        // 独狼结局（未与NPC互动）
        if (!state.TalkedToNpc && method != GameState.CompletionMethod.None)
        {
            return EndingType.LoneWolfEnding;
        }

        // 暴力结局（杀人 + 成功逃脱）
        if (state.KilledNpc && method != GameState.CompletionMethod.None)
        {
            return EndingType.ViolentEscape;
        }

        // 牺牲结局（NPC死亡但未使用暴力手段逃脱）
        if (state.KilledNpc && !state.UsedExplosive && method != GameState.CompletionMethod.None)
        {
            return EndingType.SacrificeEscape;
        }

        // 时间相关结局
        if (timeRating == GameClock.TimeRating.Critical)
        {
            return EndingType.BarelyEscape;
        }
        if (timeRating == GameClock.TimeRating.Low)
        {
            return EndingType.RushEscape;
        }

        // 默认结局
        return EndingType.NormalEscape;
    }

    /// <summary>
    /// 获取结局文本
    /// </summary>
    private (string title, string description) GetEndingText(EndingType ending)
    {
        return ending switch
        {
            // 成功结局
            EndingType.PerfectEscape => (
                "完美逃脱", 
                "你说服了守卫帮你开门，并在时间充裕的情况下优雅地离开了。你的智慧和口才挽救了所有人的生命。"
            ),
            EndingType.StealthEscape => (
                "潜行大师", 
                "你像幽灵一样潜入，找到了钥匙，在未惊动任何人的情况下悄然离开。专业。"
            ),
            EndingType.HeroEscape => (
                "英雄逃生", 
                "你不仅成功逃脱，还帮助了其他人一起离开。真正的英雄从不抛弃同伴。"
            ),
            EndingType.NormalEscape => (
                "普通逃脱", 
                "你成功离开了这个地方。虽然过程不算完美，但活下来了就是胜利。"
            ),
            EndingType.RushEscape => (
                "生死时速", 
                "在时间即将耗尽的最后一刻，你成功逃脱。肾上腺素飙升的感觉让你难以忘怀。"
            ),
            EndingType.BarelyEscape => (
                "千钧一发", 
                "就差那么一点点...但你还是做到了。命运眷顾了你这一次。"
            ),
            
            // 特殊结局
            EndingType.PacifistEnding => (
                "和平主义者", 
                "你没有伤害任何人，用智慧和善良解决了所有问题。这是最艰难的路线，也是最值得骄傲的。"
            ),
            EndingType.LoneWolfEnding => (
                "独狼", 
                "你独自完成了一切。不需要帮助，不需要同情。但孤独也是代价。"
            ),
            
            // 失败结局
            EndingType.Trapped => (
                "永恒囚徒", 
                "时间耗尽，大门永远关闭。你成为了这座设施的一部分...永远。"
            ),
            EndingType.Killed => (
                "死亡", 
                "你的旅程在这里结束。也许是时候重新开始了..."
            ),
            EndingType.ViolentDemise => (
                "玩火自焚", 
                "你对暴力的依赖最终反噬了自己。有时候，力量不是答案。"
            ),
            
            // 混合结局
            EndingType.ViolentEscape => (
                "血腥之路", 
                "你选择了最直接的解决方式。虽然成功逃脱，但你手上沾染了鲜血。"
            ),
            EndingType.SacrificeEscape => (
                "沉重代价", 
                "你的逃脱建立在别人的牺牲之上。这个代价，你能承受多久？"
            ),
            EndingType.ExplosionEscape => (
                "爆炸艺术", 
                "你用炸药开路的风格太过激进。虽然门开了，但你差点把自己也炸飞。"
            ),
            
            _ => ("未知结局", "游戏结束。")
        };
    }

    /// <summary>
    /// 获取结局评级
    /// </summary>
    public string GetEndingRating(EndingType ending)
    {
        return ending switch
        {
            EndingType.PerfectEscape or EndingType.PacifistEnding => "S",
            EndingType.StealthEscape or EndingType.HeroEscape => "A",
            EndingType.NormalEscape => "B",
            EndingType.RushEscape or EndingType.LoneWolfEnding => "C",
            EndingType.BarelyEscape => "D",
            EndingType.ExplosionEscape => "D+",
            EndingType.ViolentEscape or EndingType.SacrificeEscape => "E",
            EndingType.Trapped or EndingType.Killed or EndingType.ViolentDemise => "F",
            _ => "?"
        };
    }

    /// <summary>
    /// 获取结局颜色
    /// </summary>
    public Color GetEndingColor(EndingType ending)
    {
        return ending switch
        {
            EndingType.PerfectEscape or EndingType.PacifistEnding => new Color(1, 0.84f, 0), // 金色
            EndingType.StealthEscape or EndingType.HeroEscape => new Color(0.5f, 0.8f, 1),   // 蓝色
            EndingType.NormalEscape => new Color(0.5f, 1, 0.5f),                             // 绿色
            EndingType.RushEscape or EndingType.LoneWolfEnding => new Color(1, 1, 0.5f),     // 黄色
            EndingType.BarelyEscape => new Color(1, 0.6f, 0),                                // 橙色
            EndingType.ExplosionEscape => new Color(1, 0.5f, 0.2f),                          // 深橙
            EndingType.ViolentEscape or EndingType.SacrificeEscape => new Color(1, 0.4f, 0), // 红色
            _ => new Color(0.5f, 0.5f, 0.5f)                                                  // 灰色
        };
    }
    
    /// <summary>
    /// 检查是否是失败结局
    /// </summary>
    public bool IsBadEnding(EndingType ending)
    {
        return ending switch
        {
            EndingType.Trapped or EndingType.Killed or EndingType.ViolentDemise => true,
            _ => false
        };
    }
}

}
