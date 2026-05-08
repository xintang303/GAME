extends TileMapLayer

const GRASS = preload("uid://c6kd2n8pxnaqp")
const OFFSET = 10

func _ready() -> void:
	enabled = false
	
	var cellArray = get_used_cells()
	for cellCoordinate in cellArray:
		var newGrass = GRASS.instantiate()
		newGrass.global_position = global_position + cellCoordinate * 32.0 + Vector2(16,16)
		get_parent().add_child.call_deferred(newGrass)

		var randomOffset = Vector2(randf_range(-OFFSET,OFFSET), randf_range(-OFFSET, OFFSET))
		newGrass.global_position += randomOffset

		newGrass.get_node("Sprite2D").flip_h = randi_range(0,1)
		(newGrass.get_node("Sprite2D_Back") as Sprite2D).flip_h = randi_range(0,1)

# Called every frame. 'delta' is the elapsed time since the previous frame.
# func _process(delta: float) -> void:
# 	pass
