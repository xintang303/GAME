using Godot;
using System;
using Game.Autoload;

namespace Game.Player {
/// <summary>
/// 玩家控制器 - 2D top-down 移动和交互
/// </summary>
public partial class Player : CharacterBody2D
{
    [Export]
    public float Speed { get; set; } = 200f;

    [Export]
    public float InteractionRadius { get; set; } = 50f;

    // 拥有的物品
    public bool HasKey { get; private set; } = false;
    public bool HasExplosive { get; private set; } = false;

    // 组件引用
    private Area2D _interactionArea;
    private Label _nameLabel;

    // 信号
    [Signal]
    public delegate void ItemPickedUpEventHandler(string itemName);

    [Signal]
    public delegate void InteractedEventHandler(Node target);

    public override void _Ready()
    {
        _interactionArea = GetNode<Area2D>("InteractionArea");
        _nameLabel = GetNode<Label>("NameLabel");
        
        // 设置交互区域
        if (_interactionArea != null)
        {
            var circle = new CircleShape2D();
            circle.Radius = InteractionRadius;
            var collision = _interactionArea.GetNode<CollisionShape2D>("CollisionShape2D");
            if (collision != null)
            {
                collision.Shape = circle;
            }
        }

        GD.Print("[Player] 玩家已初始化");
    }

    public override void _Input(InputEvent @event)
    {
        // 鼠标左键点击交互
        if (@event is InputEventMouseButton mouse && mouse.Pressed && mouse.ButtonIndex == MouseButton.Left)
        {
            if (UI.DialogueSystem.Instance != null && UI.DialogueSystem.Instance.IsDialogueActive())
            {
                return; // 对话中不处理场景点击
            }
            TryMouseInteract();
        }
    }

    public override void _PhysicsProcess(double delta)
    {
        HandleMovement();
        HandleInteraction();
    }

    private Vector2 _inputDirection = Vector2.Zero;
    [Export]
    public float Accelerate { get; set; } = 15.0f;

    private void HandleMovement()
    {
        _inputDirection = Input.GetVector("move_left", "move_right", "move_up", "move_down");
        
        Velocity = Velocity.Lerp(_inputDirection * Speed, Accelerate * (float)GetPhysicsProcessDeltaTime());
        MoveAndSlide();
    }

    private Node2D _currentInteractable;

    private void HandleInteraction()
    {
        // 显示可交互对象提示
        if (_interactionArea != null)
        {
            var overlapping = _interactionArea.GetOverlappingBodies();
            Node2D nearestInteractable = null;
            float nearestDistance = float.MaxValue;

            foreach (var body in overlapping)
            {
                if (body.HasMeta("interactable"))
                {
                    float dist = GlobalPosition.DistanceTo(body.GlobalPosition);
                    if (dist < nearestDistance)
                    {
                        nearestDistance = dist;
                        nearestInteractable = body;
                    }
                }
            }

            // 清理已失效的引用
            if (_currentInteractable != null && !GodotObject.IsInstanceValid(_currentInteractable))
            {
                _currentInteractable = null;
            }

            // 更新高亮状态
            if (nearestInteractable != _currentInteractable)
            {
                if (_currentInteractable != null && GodotObject.IsInstanceValid(_currentInteractable))
                {
                    SetInteractableHighlight(_currentInteractable, false);
                }
                _currentInteractable = nearestInteractable;
                if (_currentInteractable != null)
                {
                    SetInteractableHighlight(_currentInteractable, true);
                }
            }

            if (nearestInteractable != null)
            {
                _nameLabel.Text = $"[E] {nearestInteractable.Name}";
                _nameLabel.Visible = true;

                if (Input.IsActionJustPressed("interact"))
                {
                    InteractWith(nearestInteractable);
                }
            }
            else
            {
                _nameLabel.Visible = false;
            }
        }
    }

    /// <summary>
    /// 尝试通过鼠标点击与场景中的对象交互
    /// </summary>
    private void TryMouseInteract()
    {
        var mousePos = GetGlobalMousePosition();
        var spaceState = GetWorld2D().DirectSpaceState;
        var query = new PhysicsPointQueryParameters2D
        {
            Position = mousePos,
            CollideWithBodies = true,
            CollideWithAreas = true
        };

        var results = spaceState.IntersectPoint(query);
        foreach (var result in results)
        {
            if (result.ContainsKey("collider") && result["collider"].As<Node>() is Node2D collider)
            {
                if (collider.HasMeta("interactable"))
                {
                    float distance = GlobalPosition.DistanceTo(collider.GlobalPosition);
                    if (distance <= InteractionRadius + 20f)
                    {
                        InteractWith(collider);
                        return;
                    }
                    else
                    {
                        GD.Print("[Player] 目标太远，无法交互");
                    }
                }
            }
        }
    }

    /// <summary>
    /// 设置可交互对象的高亮效果
    /// </summary>
    private void SetInteractableHighlight(Node2D target, bool highlighted)
    {
        if (target == null) return;

        if (target.GetNodeOrNull<Sprite2D>("Sprite2D") is Sprite2D sprite)
        {
            if (highlighted)
            {
                var tween = CreateTween();
                tween.TweenProperty(sprite, "scale", Vector2.One * 1.15f, 0.15f);
            }
            else
            {
                var tween = CreateTween();
                tween.TweenProperty(sprite, "scale", Vector2.One, 0.15f);
            }
        }
    }

    private void InteractWith(Node2D target)
    {
        GD.Print($"[Player] 与 {target.Name} 交互");
        
        // 调用目标对象的交互方法
        if (target.HasMethod("OnInteract"))
        {
            target.Call("OnInteract", this);
        }

        EmitSignal(SignalName.Interacted, target);
    }

    /// <summary>
    /// 拾取物品
    /// </summary>
    public void PickupItem(string itemName)
    {
        switch (itemName.ToLower())
        {
            case "key":
                HasKey = true;
                GameState.Instance.RecordItemTaken("key");
                EmitSignal(SignalName.ItemPickedUp, "key");
                GD.Print("[Player] 拾取了钥匙");
                break;
            case "explosive":
                HasExplosive = true;
                GameState.Instance.RecordItemTaken("explosive");
                EmitSignal(SignalName.ItemPickedUp, "explosive");
                GD.Print("[Player] 拾取了炸药");
                break;
        }
    }

    /// <summary>
    /// 使用钥匙
    /// </summary>
    public bool UseKey()
    {
        if (HasKey)
        {
            HasKey = false;
            GameState.Instance.RecordItemUsed("key");
            GD.Print("[Player] 使用了钥匙");
            return true;
        }
        return false;
    }

    /// <summary>
    /// 使用炸药
    /// </summary>
    public bool UseExplosive()
    {
        if (HasExplosive)
        {
            HasExplosive = false;
            GameState.Instance.RecordItemUsed("explosive");
            GD.Print("[Player] 使用了炸药");
            return true;
        }
        return false;
    }

    /// <summary>
    /// 获取当前物品状态
    /// </summary>
    public string GetInventoryStatus()
    {
        return $"背包: 钥匙{(HasKey ? "✓" : "✗")} 炸药{(HasExplosive ? "✓" : "✗")}";
    }

    /// <summary>
    /// 尝试对最近的门使用钥匙
    /// </summary>
    public void TryUseKeyOnNearestDoor()
    {
        if (!HasKey)
        {
            ShowQuickMessage("你没有钥匙");
            return;
        }

        var nearestDoor = FindNearestDoor();
        if (nearestDoor == null)
        {
            ShowQuickMessage("附近没有可以使用钥匙的门");
            return;
        }

        if (nearestDoor.State == Objects.Door.DoorState.Locked || nearestDoor.State == Objects.Door.DoorState.Unlocked)
        {
            nearestDoor.OpenWithKey(this);
            ShowQuickMessage("使用了钥匙");
        }
        else
        {
            ShowQuickMessage("这扇门不需要钥匙");
        }
    }

    /// <summary>
    /// 尝试对最近的门使用炸药
    /// </summary>
    public void TryUseExplosiveOnNearestDoor()
    {
        if (!HasExplosive)
        {
            ShowQuickMessage("你没有炸药");
            return;
        }

        var nearestDoor = FindNearestDoor();
        if (nearestDoor == null)
        {
            ShowQuickMessage("附近没有可以使用炸药的门");
            return;
        }

        if (nearestDoor.State == Objects.Door.DoorState.Locked || nearestDoor.State == Objects.Door.DoorState.Unlocked)
        {
            nearestDoor.OpenWithExplosive(this);
            ShowQuickMessage("使用了炸药");
        }
        else
        {
            ShowQuickMessage("这扇门不需要炸药");
        }
    }

    private Objects.Door FindNearestDoor()
    {
        Objects.Door nearest = null;
        float nearestDist = float.MaxValue;

        foreach (var door in GetTree().GetNodesInGroup("door"))
        {
            if (door is Objects.Door d)
            {
                float dist = GlobalPosition.DistanceTo(d.GlobalPosition);
                if (dist < InteractionRadius + 30f && dist < nearestDist)
                {
                    nearestDist = dist;
                    nearest = d;
                }
            }
        }

        return nearest;
    }

    private void ShowQuickMessage(string message)
    {
        var hud = GetTree().GetFirstNodeInGroup("hud") as UI.GameHUD;
        hud?.ShowMessage(message, 1.5f);
    }
}

}
