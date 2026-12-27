@tool
class_name GDCResolvedDialogue
extends RefCounted


var requested_character_name: String
var source_character_name: String
var speaker_name: String
var dialogue: GDCBytecodeDialogue


func _init(
	p_requested_character_name: String,
	p_source_character_name: String,
	p_speaker_name: String,
	p_dialogue: GDCBytecodeDialogue
) -> void:
	requested_character_name = p_requested_character_name
	source_character_name = p_source_character_name
	speaker_name = p_speaker_name
	dialogue = p_dialogue
