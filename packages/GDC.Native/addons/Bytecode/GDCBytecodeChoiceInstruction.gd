@tool
class_name GDCBytecodeChoiceInstruction
extends GDCBytecodeInstruction


var options: Array[GDCBytecodeChoiceOption] = []


func _init(p_options: Array[GDCBytecodeChoiceOption] = []) -> void:
	options = p_options
