@tool
class_name GDCDialogue
extends RefCounted
var identifier: String
var instructions: Array[GDCInstruction] = []
var speaker_override: String = ""
func _init(p_identifier: String = "", p_instructions: Array[GDCInstruction] = [], p_speaker_override: String = "") -> void:
	identifier = p_identifier
	instructions = p_instructions
	speaker_override = p_speaker_override
