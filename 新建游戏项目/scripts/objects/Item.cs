using Godot;
using System;

namespace Game.Objects {
/// <summary>
/// 可拾取物品 - 钥匙或炸药
/// </summary>
public partial class Item : StaticBody2D
{
    public enum ItemType { Key, Explosive }

    [Export]
    public ItemType Type { get; set; } = ItemType.Key;

    [Export]
    public string ItemName { get; set; } = "物品";

    [Export]
    public string Description { get; set; } = "一个物品";

    private Sprite2D _sprite;
    private Label _label;
    private Area2D _pickupArea;
    private bool _pickedUp = false;

    public override void _Ready()
    {
        // 标记为可交互
        SetMeta("interactable", true);

        _sprite = GetNode<Sprite2D>("Sprite2D");
        _label = GetNode<Label>("Label");
        _pickupArea = GetNode<Area2D>("PickupArea");

        // 设置显示
        UpdateVisuals();

        GD.Print($"[Item] {ItemName} 已初始化");
    }

    private void UpdateVisuals()
    {
        // 设置颜色来区分物品类型
        if (_sprite != null)
        {
            _sprite.Modulate = Type switch
            {
                ItemType.Key => new Color(1, 0.8f, 0),      // 金色 - 钥匙
                ItemType.Explosive => new Color(1, 0, 0),   // 红色 - 炸药
                _ => Colors.White
            };
        }

        // 设置标签
        if (_label != null)
        {
            _label.Text = Type switch
            {
                ItemType.Key => "🔑",
                ItemType.Explosive => "💣",
                _ => "?"
            };
        }
    }

    /// <summary>
    /// 交互回调 - 被玩家调用
    /// </summary>
    public void OnInteract(Node interactor)
    {
        if (_pickedUp) return;
        _pickedUp = true;

        if (interactor is Game.Player.Player player)
        {
            string itemId = Type == ItemType.Key ? "key" : "explosive";
            player.PickupItem(itemId);
            
            // 播放拾取效果，效果结束后销毁
            PlayPickupEffect();
        }
    }

    private void PlayPickupEffect()
    {
        // 创建简单的拾取特效，完成后销毁节点
        var tween = CreateTween();
        tween.SetParallel(true);
        
        if (_sprite != null)
        {
            tween.TweenProperty(_sprite, "scale", Vector2.One * 1.5f, 0.1f);
            tween.TweenProperty(_sprite, "modulate:a", 0f, 0.2f);
        }
        
        tween.Finished += QueueFree;
    }
}

}
