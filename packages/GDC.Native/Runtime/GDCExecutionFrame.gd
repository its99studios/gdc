@tool
class_name GDCExecutionFrame
extends RefCounted


var instructions: Array[GDCBytecodeInstruction] = []
var instruction_index: int = 0


var is_finished: bool:
	get:
		return instruction_index >= instructions.size()


func _init(p_instructions: Array[GDCBytecodeInstruction] = []) -> void:
	instructions = p_instructions.duplicate()


func get_next_instruction() -> GDCBytecodeInstruction:
	if is_finished:
		return null
	var instruction := instructions[instruction_index]
	instruction_index += 1
	return instruction
