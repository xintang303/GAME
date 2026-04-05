using Godot;
using System;
using System.Collections.Generic;
using Game.Autoload;

namespace Game.UI {
/// <summary>
/// 对话系统UI - 管理NPC对话的显示和交互
/// </summary>
public partial class DialogueSystem : Control
{
    public static DialogueSystem Instance { get; private set; }

    [Export]
    public float TextSpeed { get; set; } = 0.05f; // 文字显示速度（秒/字）

    // UI组件
    private Panel _dialoguePanel;
    private Label _speakerLabel;
    private Label _contentLabel;
    private VBoxContainer _optionsContainer;
    private AnimationPlayer _animationPlayer;
    private Timer _textTimer;

    // 对话状态
    private bool _isDialogueActive = false;
    private bool _isTextAnimating = false;
    private string _currentFullText = "";
    private int _currentTextIndex = 0;
    private List<DialogueOption> _currentOptions = new();

    // 当前对话的NPC
    private Node _currentNpc;

    // ==================== 信号 ====================
    [Signal]
    public delegate void DialogueStartedEventHandler(Node npc);

    [Signal]
    public delegate void DialogueEndedEventHandler(Node npc);

    [Signal]
    public delegate void OptionSelectedEventHandler(int optionIndex, string optionText);

    public override void _Ready()
    {
        Instance = this;

        // 获取UI组件
        _dialoguePanel = GetNode<Panel>("DialoguePanel");
        _speakerLabel = GetNode<Label>("DialoguePanel/SpeakerLabel");
        _contentLabel = GetNode<Label>("DialoguePanel/ContentLabel");
        _optionsContainer = GetNode<VBoxContainer>("DialoguePanel/OptionsContainer");
        _animationPlayer = GetNodeOrNull<AnimationPlayer>("AnimationPlayer");

        // 创建文字显示定时器
        _textTimer = new Timer();
        _textTimer.OneShot = false;
        _textTimer.Timeout += OnTextTimerTimeout;
        AddChild(_textTimer);

        // 初始隐藏
        HideDialogue();

        GD.Print("[DialogueSystem] 对话系统已初始化");
    }

    public override void _Input(InputEvent @event)
    {
        if (!_isDialogueActive) return;

        // 按空格或点击跳过文字动画
        if (@event is InputEventKey key && key.Pressed && key.Keycode == Key.Space)
        {
            if (_isTextAnimating)
            {
                SkipTextAnimation();
            }
        }
        else if (@event is InputEventMouseButton mouse && mouse.Pressed && mouse.ButtonIndex == MouseButton.Left)
        {
            if (_isTextAnimating)
            {
                SkipTextAnimation();
            }
        }
    }

    /// <summary>
    /// 开始对话
    /// </summary>
    public void StartDialogue(Node npc, string speakerName, string content, List<DialogueOption> options = null)
    {
        _currentNpc = npc;
        _currentOptions = options ?? new List<DialogueOption>();

        // 设置说话人
        _speakerLabel.Text = speakerName;

        // 开始文字动画
        StartTextAnimation(content);

        // 显示选项
        ShowOptions();

        // 显示对话框
        ShowDialogue();

        // 记录行为
        GameState.Instance.RecordBehavior("dialogue_start", $"与{speakerName}开始对话");

        EmitSignal(SignalName.DialogueStarted, npc);

        GD.Print($"[DialogueSystem] 开始对话: {speakerName}");
    }

    /// <summary>
    /// 结束对话
    /// </summary>
    public void EndDialogue()
    {
        HideDialogue();

        EmitSignal(SignalName.DialogueEnded, _currentNpc);

        _currentNpc = null;
        _currentOptions.Clear();

        GD.Print("[DialogueSystem] 对话结束");
    }

    /// <summary>
    /// 开始文字逐字显示动画
    /// </summary>
    private void StartTextAnimation(string text)
    {
        _currentFullText = text;
        _currentTextIndex = 0;
        _isTextAnimating = true;
        _contentLabel.Text = "";

        _textTimer.WaitTime = TextSpeed;
        _textTimer.Start();
    }

    /// <summary>
    /// 跳过文字动画，直接显示全部
    /// </summary>
    private void SkipTextAnimation()
    {
        _textTimer.Stop();
        _isTextAnimating = false;
        _contentLabel.Text = _currentFullText;
    }

    /// <summary>
    /// 定时器回调 - 逐字显示
    /// </summary>
    private void OnTextTimerTimeout()
    {
        if (_currentTextIndex < _currentFullText.Length)
        {
            _contentLabel.Text += _currentFullText[_currentTextIndex];
            _currentTextIndex++;
        }
        else
        {
            _textTimer.Stop();
            _isTextAnimating = false;
        }
    }

    /// <summary>
    /// 显示对话选项
    /// </summary>
    private void ShowOptions()
    {
        // 安全清除旧选项：先禁用交互并立即移除
        var children = _optionsContainer.GetChildren();
        for (int i = children.Count - 1; i >= 0; i--)
        {
            if (children[i] is Button oldButton)
            {
                oldButton.Disabled = true;
                oldButton.MouseFilter = MouseFilterEnum.Ignore;
            }
            _optionsContainer.RemoveChild(children[i]);
            children[i].Free();
        }

        // 创建新选项按钮
        for (int i = 0; i < _currentOptions.Count; i++)
        {
            var option = _currentOptions[i];
            var button = new Button();
            button.Text = $"{i + 1}. {option.Text}";
            button.AddThemeFontSizeOverride("font_size", 16);
            button.MouseFilter = MouseFilterEnum.Stop;
            
            // 使用局部变量捕获索引
            int index = i;
            button.Pressed += () => { if (_isDialogueActive) OnOptionSelected(index); };
            
            _optionsContainer.AddChild(button);
        }

        // 添加"结束对话"选项
        var endButton = new Button();
        endButton.Text = "结束对话";
        endButton.AddThemeFontSizeOverride("font_size", 16);
        endButton.MouseFilter = MouseFilterEnum.Stop;
        endButton.Pressed += () => { if (_isDialogueActive) EndDialogue(); };
        _optionsContainer.AddChild(endButton);
    }

    /// <summary>
    /// 选项被选中
    /// </summary>
    private void OnOptionSelected(int index)
    {
        if (!_isDialogueActive) return;
        if (index < 0 || index >= _currentOptions.Count) return;

        var option = _currentOptions[index];
        
        GD.Print($"[DialogueSystem] 选择选项: {option.Text}");
        
        EmitSignal(SignalName.OptionSelected, index, option.Text);

        // 先禁用所有按钮，防止重复点击导致崩溃
        foreach (var child in _optionsContainer.GetChildren())
        {
            if (child is Button btn)
            {
                btn.Disabled = true;
                btn.MouseFilter = MouseFilterEnum.Ignore;
            }
        }

        // 执行选项动作
        option.Action?.Invoke();

        // 如果选项有后续对话，继续显示
        if (!string.IsNullOrEmpty(option.NextDialogueContent))
        {
            StartTextAnimation(option.NextDialogueContent);
            // 更新选项
            if (option.NextOptions != null && option.NextOptions.Count > 0)
            {
                _currentOptions = option.NextOptions;
                ShowOptions();
            }
            else
            {
                // 有后续内容但没有后续选项，只保留结束对话按钮
                _currentOptions.Clear();
                ShowOptions();
            }
        }
        else if (option.EndAfterAction)
        {
            EndDialogue();
        }
        else
        {
            // 没有后续内容且不结束对话，重新启用按钮
            foreach (var child in _optionsContainer.GetChildren())
            {
                if (child is Button btn)
                {
                    btn.Disabled = false;
                    btn.MouseFilter = MouseFilterEnum.Stop;
                }
            }
        }
    }

    /// <summary>
    /// 显示对话框
    /// </summary>
    private void ShowDialogue()
    {
        _isDialogueActive = true;
        Visible = true;
        _dialoguePanel.Modulate = new Color(1, 1, 1, 1);

        // 播放进入动画
        if (_animationPlayer != null && _animationPlayer.HasAnimation("show"))
        {
            _animationPlayer.Play("show");
        }
        else
        {
            // 默认淡入
            var tween = CreateTween();
            tween.TweenProperty(_dialoguePanel, "modulate:a", 1f, 0.15f);
            tween.SetEase(Tween.EaseType.Out);
        }

        // 暂停游戏（可选）
        // GetTree().Paused = true;
    }

    /// <summary>
    /// 隐藏对话框
    /// </summary>
    private void HideDialogue()
    {
        _isDialogueActive = false;
        _textTimer.Stop();

        // 播放退出动画
        if (_animationPlayer != null && _animationPlayer.HasAnimation("hide"))
        {
            _animationPlayer.Play("hide");
        }
        else
        {
            // 默认淡出
            var tween = CreateTween();
            tween.TweenProperty(_dialoguePanel, "modulate:a", 0f, 0.1f);
            tween.SetEase(Tween.EaseType.In);
            tween.TweenCallback(Callable.From(() => {
                if (!_isDialogueActive)
                {
                    Visible = false;
                    _dialoguePanel.Modulate = new Color(1, 1, 1, 1);
                }
            }));
        }

        // 恢复游戏
        // GetTree().Paused = false;
    }

    /// <summary>
    /// 检查是否正在进行对话
    /// </summary>
    public bool IsDialogueActive() => _isDialogueActive;
}

/// <summary>
/// 对话选项数据结构
/// </summary>
public class DialogueOption
{
    public string Text { get; set; }
    public Action Action { get; set; }
    public string NextDialogueContent { get; set; }
    public List<DialogueOption> NextOptions { get; set; }
    public bool EndAfterAction { get; set; } = false;

    public DialogueOption(string text, Action action = null, bool endAfter = false)
    {
        Text = text;
        Action = action;
        EndAfterAction = endAfter;
    }
}

}
