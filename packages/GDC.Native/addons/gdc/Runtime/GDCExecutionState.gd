@tool
class_name GDCExecutionState
extends RefCounted


var current_dialogue: GDCBytecodeDialogue
var current_speaker: String = ""
var execution_stack: Array[GDCExecutionFrame] = []
var available_choices: Array[GDCBytecodeChoiceOption] = []
var status: GDCExecutionStatus.Status = GDCExecutionStatus.Status.STOPPED


var is_finished: bool:
	get:
		return execution_stack.is_empty()


func push_frame(frame: GDCExecutionFrame) -> void:
	execution_stack.append(frame)


func pop_frame() -> GDCExecutionFrame:
	if execution_stack.is_empty():
		return null
	return execution_stack.pop_back()


func get_current_frame() -> GDCExecutionFrame:
	if execution_stack.is_empty():
		return null
	return execution_stack.back()
