using Godot;
using System;
using Game.Player;
using Game.Autoload;

namespace Game.Objects {
/// <summary>
/// NPC - 可以与玩家对话、被杀死或被说服
/// </summary>
public partial class NPC : CharacterBody2D
{
    public enum NpcState { Idle, Talking, Dead, Persuaded }

    [Export]
    public string NpcName { get; set; } = "NPC";

    [Export]
    public string[] DialogueLines { get; set; } = new[]
    {
        "你好，冒险者。",
        "这扇门需要钥匙才能打开...",
        "但如果你帮我一个忙，我可以帮你开门。"
    };

    [Export]
    public bool CanBeKilled { get; set; } = true;

    [Export]
    public bool CanBePersuaded { get; set; } = true;

    [Export]
    public float MoveSpeed { get; set; } = 50f;

    private NpcState _state = NpcState.Idle;
    private int _currentDialogueIndex = 0;
    
    private Sprite2D _sprite;
    private Label _nameLabel;
    private Label _dialogueLabel;
    private Area2D _interactionArea;

    public override void _Ready()
    {
        SetMeta("interactable", true);
        AddToGroup("npc");

        _sprite = GetNode<Sprite2D>("Sprite2D");
        _nameLabel = GetNode<Label>("NameLabel");
        _dialogueLabel = GetNode<Label>("DialogueLabel");
        _interactionArea = GetNode<Area2D>("InteractionArea");

        if (_nameLabel != null)
        {
            _nameLabel.Text = NpcName;
        }

        UpdateVisuals();

        GD.Print($"[NPC] {NpcName} 已初始化");
    }

    public override void _PhysicsProcess(double delta)
    {
        if (_state == NpcState.Dead)
        {
            return;
        }

        // 简单的AI移动
        if (_state == NpcState.Idle)
        {
            // 随机巡逻或待机动画
        }
    }

    private void UpdateVisuals()
    {
        if (_sprite == null) return;

        switch (_state)
        {
            case NpcState.Idle:
                _sprite.Modulate = Colors.White;
                if (_dialogueLabel != null) _dialogueLabel.Visible = false;
                break;
            case NpcState.Talking:
                _sprite.Modulate = new Color(0.8f, 1f, 0.8f);
                if (_dialogueLabel != null)
                {
                    _dialogueLabel.Visible = true;
                    _dialogueLabel.Text = DialogueLines[_currentDialogueIndex];
                }
                break;
            case NpcState.Dead:
                _sprite.Modulate = new Color(0.3f, 0.3f, 0.3f);
                _sprite.Rotation = Mathf.Pi / 2; // 倒下
                if (_dialogueLabel != null) _dialogueLabel.Visible = false;
                break;
            case NpcState.Persuaded:
                _sprite.Modulate = new Color(0.8f, 0.8f, 1f);
                if (_dialogueLabel != null)
                {
                    _dialogueLabel.Visible = true;
                    _dialogueLabel.Text = "我会帮你开门的！";
                }
                break;
        }
    }

    /// <summary>
    /// 交互回调 - 打开对话系统
    /// </summary>
    public void OnInteract(Node interactor)
    {
        if (_state == NpcState.Dead)
        {
            UI.DialogueSystem.Instance?.StartDialogue(this, NpcName, "(守卫已经死了，无法再交流)");
            return;
        }

        if (interactor is Player.Player player)
        {
            StartDialogue();
        }
    }

    /// <summary>
    /// 开始对话
    /// </summary>
    private void StartDialogue()
    {
        // 根据NPC状态选择不同的对话内容
        string content;
        var options = new System.Collections.Generic.List<UI.DialogueOption>();

        switch (_state)
        {
            case NpcState.Idle:
                content = "站住！你不能通过这扇门。除非...你有钥匙，或者有其他办法说服我。";
                options.Add(new UI.DialogueOption("我是来检查的，让我过去。", () => Talk(), endAfter: true));
                options.Add(new UI.DialogueOption("你看起来很累，需要帮忙吗？", () => Talk(), endAfter: true));
                if (CanBeKilled)
                {
                    options.Add(new UI.DialogueOption("[攻击] (趁其不备)", () => Kill(), endAfter: true));
                }
                break;

            case NpcState.Talking:
                content = "我已经说过了，没有钥匙就别想过去。不过...如果你答应我一件事，也许我可以帮你。";
                options.Add(new UI.DialogueOption("什么事？", () => Talk()));
                if (CanBePersuaded)
                {
                    options.Add(new UI.DialogueOption("[说服] 我保证不会伤害任何人，只是借过一下。", OnPersuadeAttempt));
                }
                if (CanBeKilled)
                {
                    options.Add(new UI.DialogueOption("[攻击] (看来只能用武力了)", () => Kill(), endAfter: true));
                }
                break;

            case NpcState.Persuaded:
                content = "快走吧，趁其他人还没发现。门已经为你打开了。";
                options.Add(new UI.DialogueOption("谢谢你！", endAfter: true));
                break;

            default:
                content = "...";
                options.Add(new UI.DialogueOption("离开", endAfter: true));
                break;
        }

        // 开始对话
        UI.DialogueSystem.Instance?.StartDialogue(this, NpcName, content, options);

        // 记录对话行为
        if (_state == NpcState.Idle)
        {
            _state = NpcState.Talking;
            GameState.Instance.TalkedToNpc = true;
            GameState.Instance.RecordBehavior("talk", $"与{NpcName}对话");
            UpdateVisuals();
        }
    }

    /// <summary>
    /// 对话
    /// </summary>
    public void Talk()
    {
        if (_state == NpcState.Dead) return;

        _state = NpcState.Talking;
        _currentDialogueIndex = (_currentDialogueIndex + 1) % DialogueLines.Length;
        
        GameState.Instance.TalkedToNpc = true;
        GameState.Instance.RecordBehavior("talk", $"与{NpcName}对话");
        
        UpdateVisuals();
        ShowMessage(DialogueLines[_currentDialogueIndex]);
    }

    /// <summary>
    /// 杀死NPC
    /// </summary>
    public void Kill()
    {
        if (!CanBeKilled || _state == NpcState.Dead) return;

        _state = NpcState.Dead;
        
        GameState.Instance.KilledNpc = true;
        GameState.Instance.RecordNpcInteraction(true, GameState.Instance.TalkedToNpc, false);
        
        UpdateVisuals();
        ShowMessage($"你杀死了 {NpcName}");
        
        GD.Print($"[NPC] {NpcName} 被杀死");
    }

    /// <summary>
    /// 说服NPC
    /// </summary>
    public bool Persuade()
    {
        if (!CanBePersuaded || _state == NpcState.Dead) return false;
        if (_state == NpcState.Persuaded) return true;

        _state = NpcState.Persuaded;
        
        GameState.Instance.PersuadedNpc = true;
        GameState.Instance.RecordPersuasionSuccess();
        
        UpdateVisuals();
        ShowMessage($"你说服了 {NpcName} 帮你开门！");
        
        GD.Print($"[NPC] {NpcName} 被说服");
        return true;
    }

    private void OnPersuadeAttempt()
    {
        if (Persuade())
        {
            UI.DialogueSystem.Instance?.StartDialogue(this, NpcName,
                "好吧...我相信你。我会帮你打开门的。快去快回！",
                new System.Collections.Generic.List<UI.DialogueOption>
                {
                    new UI.DialogueOption("谢谢！", null, true)
                });
        }
        else
        {
            UI.DialogueSystem.Instance?.StartDialogue(this, NpcName,
                "抱歉，我不能相信你。",
                new System.Collections.Generic.List<UI.DialogueOption>
                {
                    new UI.DialogueOption("...", null, true)
                });
        }
    }

    // 交互输入已统一由 Player 处理，NPC 只负责 OnInteract -> StartDialogue

    private void ShowMessage(string text)
    {
        // 简单的消息显示
        if (_dialogueLabel != null)
        {
            _dialogueLabel.Text = text;
            _dialogueLabel.Visible = true;
            
            // 3秒后隐藏
            var timer = new Timer();
            timer.WaitTime = 3f;
            timer.OneShot = true;
            timer.Timeout += () =>
            {
                if (_state != NpcState.Talking && _state != NpcState.Persuaded)
                {
                    _dialogueLabel.Visible = false;
                }
                timer.QueueFree();
            };
            AddChild(timer);
            timer.Start();
        }
    }

    public NpcState GetState() => _state;
}

}
