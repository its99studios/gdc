@tool
class_name GDCBytecodeWaitInstruction
extends GDCBytecodeInstruction


enum Unit { SECONDS, FRAMES, PHYSICS_FRAMES }


var unit: Unit = Unit.SECONDS
var seconds: float = 0.0
var frames: int = 0


func _init(p_unit: Unit = Unit.SECONDS, p_seconds: float = 0.0, p_frames: int = 0) -> void:
	unit = p_unit
	seconds = p_seconds
	frames = p_frames
