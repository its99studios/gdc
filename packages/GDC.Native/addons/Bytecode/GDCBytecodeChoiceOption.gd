@tool
class_name GDCBytecodeChoiceOption
extends RefCounted


var text: String
var instructions: Array[GDCBytecodeInstruction] = []


func _init(p_text: String = "", p_instructions: Array[GDCBytecodeInstruction] = []) -> void:
	text = p_text
	instructions = p_instructions
