extends Area2D

var skewTween: Tween
var skewTweenBack: Tween

var scaleTween: Tween

var startScale = Vector2(1.0, 1.0)
var endScale = Vector2(1.0, 0.5)

@onready var sprite_2d: Sprite2D = $Sprite2D
@onready var sprite_2d_back: Sprite2D = $Sprite2D_Back


func _ready() -> void:
	var startSkew = deg_to_rad(randf_range(-10, 10))
	var endSkew = -startSkew

	skewTween = create_tween().set_loops()
	skewTween.set_trans(Tween.TRANS_SINE)
	skewTween.set_ease(Tween.EASE_IN_OUT)
	skewTween.set_speed_scale(randf_range(0.5,1.5))

	skewTween.tween_property(sprite_2d, "skew", endSkew, 1.5).from(startSkew)
	skewTween.tween_property(sprite_2d, "skew", startSkew, 1.5).from(endSkew)

	var startSkewBack = endSkew * 0.5
	var endSkewBack = -startSkewBack

	skewTweenBack = create_tween().set_loops()
	skewTweenBack.set_trans(Tween.TRANS_SINE)
	skewTweenBack.set_ease(Tween.EASE_IN_OUT)

	skewTweenBack.tween_property(sprite_2d_back, "skew", endSkewBack, 1.8).from(startSkewBack)
	skewTweenBack.tween_property(sprite_2d_back, "skew", startSkewBack, 1.8).from(endSkewBack)


func _on_body_entered(_body: Node2D) -> void:
	create_new_scale_tween(endScale, 0.1)


func _on_body_exited(_body: Node2D) -> void:
	create_new_scale_tween(startScale, 0.5)


func create_new_scale_tween(targetValue: Vector2, duration: float) -> void:
	if scaleTween:
		scaleTween.kill()
	
	scaleTween = create_tween()
	scaleTween.set_ease(Tween.EASE_OUT)
	scaleTween.set_trans(Tween.TRANS_SINE)
	scaleTween.tween_property(sprite_2d, "scale", targetValue, duration)
