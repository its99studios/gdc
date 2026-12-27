@tool
class_name GDCDialogue
extends RefCounted


var identifier: String
var instructions: Array[GDCInstruction] = []
var speaker_override: String = ""
var location: GDCSourceLocation


func _init(
	p_identifier: String = "",
	p_instructions: Array[GDCInstruction] = [],
	p_speaker_override: String = "",
	p_location: GDCSourceLocation = null
) -> void:
	identifier = p_identifier
	instructions = p_instructions
	speaker_override = p_speaker_override
	location = p_location if p_location != null else GDCSourceLocation.new()
