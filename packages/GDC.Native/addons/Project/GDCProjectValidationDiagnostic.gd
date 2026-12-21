@tool
class_name GDCProjectValidationDiagnostic
extends RefCounted


var code: String
var message: String
var character_name: String
var dialogue_identifier: String


func _init(
	p_code: String,
	p_message: String,
	p_character_name: String,
	p_dialogue_identifier: String = ""
) -> void:
	code = p_code
	message = p_message
	character_name = p_character_name
	dialogue_identifier = p_dialogue_identifier
