using Godot;
using System;

namespace Game.UI {
/// <summary>
/// 背包物品显示UI
/// </summary>
public partial class InventoryDisplay : Control
{
    private Label _keyLabel;
    private Label _explosiveLabel;
    private Panel _keyPanel;
    private Panel _explosivePanel;

    private Game.Player.Player _player;

    public override void _Ready()
    {
        _keyLabel = GetNode<Label>("KeyPanel/KeyLabel");
        _explosiveLabel = GetNode<Label>("ExplosivePanel/ExplosiveLabel");
        _keyPanel = GetNode<Panel>("KeyPanel");
        _explosivePanel = GetNode<Panel>("ExplosivePanel");

        // 设置面板可接收鼠标输入
        if (_keyPanel != null)
        {
            _keyPanel.MouseFilter = MouseFilterEnum.Stop;
            _keyPanel.GuiInput += OnKeyPanelInput;
        }
        if (_explosivePanel != null)
        {
            _explosivePanel.MouseFilter = MouseFilterEnum.Stop;
            _explosivePanel.GuiInput += OnExplosivePanelInput;
        }

        // 查找玩家
        _player = GetTree().GetFirstNodeInGroup("player") as Game.Player.Player;
        if (_player != null)
        {
            _player.ItemPickedUp += OnItemPickedUp;
        }

        UpdateDisplay();
    }

    public override void _Input(InputEvent @event)
    {
        // 对话中不处理快捷栏输入
        if (DialogueSystem.Instance != null && DialogueSystem.Instance.IsDialogueActive())
        {
            return;
        }

        if (@event is InputEventKey key && key.Pressed)
        {
            switch (key.Keycode)
            {
                case Key.Key1:
                    _player?.TryUseKeyOnNearestDoor();
                    break;
                case Key.Key2:
                    _player?.TryUseExplosiveOnNearestDoor();
                    break;
            }
        }
    }

    private void OnKeyPanelInput(InputEvent @event)
    {
        if (@event is InputEventMouseButton mouse && mouse.Pressed && mouse.ButtonIndex == MouseButton.Left)
        {
            _player?.TryUseKeyOnNearestDoor();
        }
    }

    private void OnExplosivePanelInput(InputEvent @event)
    {
        if (@event is InputEventMouseButton mouse && mouse.Pressed && mouse.ButtonIndex == MouseButton.Left)
        {
            _player?.TryUseExplosiveOnNearestDoor();
        }
    }

    private void OnItemPickedUp(string itemName)
    {
        UpdateDisplay();
        
        // 拾取动画
        if (itemName == "key" && _keyPanel != null)
        {
            PlayPickupAnimation(_keyPanel);
        }
        else if (itemName == "explosive" && _explosivePanel != null)
        {
            PlayPickupAnimation(_explosivePanel);
        }
    }

    private void PlayPickupAnimation(Control panel)
    {
        var tween = CreateTween();
        tween.SetParallel(true);
        tween.TweenProperty(panel, "scale", new Vector2(1.2f, 1.2f), 0.1f);
        tween.TweenProperty(panel, "modulate", new Color(1, 1, 1, 1), 0.1f);
        tween.Chain().TweenProperty(panel, "scale", Vector2.One, 0.2f);
    }

    private void UpdateDisplay()
    {
        if (_player == null) return;

        if (_keyLabel != null)
        {
            _keyLabel.Text = _player.HasKey ? "🔑 钥匙" : "🔑 ???";
            _keyLabel.Modulate = _player.HasKey ? new Color(1, 0.8f, 0) : new Color(0.5f, 0.5f, 0.5f);
        }

        if (_explosiveLabel != null)
        {
            _explosiveLabel.Text = _player.HasExplosive ? "💣 炸药" : "💣 ???";
            _explosiveLabel.Modulate = _player.HasExplosive ? new Color(1, 0.3f, 0.3f) : new Color(0.5f, 0.5f, 0.5f);
        }

        if (_keyPanel != null)
        {
            _keyPanel.Modulate = _player.HasKey ? new Color(1, 1, 1, 1) : new Color(1, 1, 1, 0.3f);
        }

        if (_explosivePanel != null)
        {
            _explosivePanel.Modulate = _player.HasExplosive ? new Color(1, 1, 1, 1) : new Color(1, 1, 1, 0.3f);
        }
    }

    public override void _Process(double delta)
    {
        // 持续更新（防止状态不同步）
        UpdateDisplay();
    }
}

}
