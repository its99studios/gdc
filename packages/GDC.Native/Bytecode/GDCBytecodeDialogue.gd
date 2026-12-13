@tool
class_name GDCBytecodeDialogue
extends RefCounted


var identifier: String
var speaker_override: String
var instructions: Array[GDCBytecodeInstruction] = []


func _init(
	p_instructions: Array[GDCBytecodeInstruction] = [],
	p_identifier: String = "",
	p_speaker_override: String = ""
) -> void:
	identifier = p_identifier
	speaker_override = p_speaker_override
	instructions = p_instructions
