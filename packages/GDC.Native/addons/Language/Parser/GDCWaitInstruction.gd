@tool
class_name GDCWaitInstruction
extends GDCInstruction
enum Unit { SECONDS, FRAMES, PHYSICS_FRAMES }
var duration: float
var unit: Unit = Unit.SECONDS
func _init(p_duration: float = 0.0, p_unit: Unit = Unit.SECONDS) -> void:
	duration = p_duration
	unit = p_unit
