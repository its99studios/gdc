@tool
class_name GDCBytecodeDialogueDirectoryEntry
extends RefCounted


var dialogue_id: int
var dialogue_identifier_string_index: int
var speaker_override_string_index_plus_one: int
var instruction_offset: int
var instruction_length: int


func _init(
	p_dialogue_id: int = 0,
	p_dialogue_identifier_string_index: int = 0,
	p_speaker_override_string_index_plus_one: int = 0,
	p_instruction_offset: int = 0,
	p_instruction_length: int = 0
) -> void:
	dialogue_id = p_dialogue_id
	dialogue_identifier_string_index = p_dialogue_identifier_string_index
	speaker_override_string_index_plus_one = p_speaker_override_string_index_plus_one
	instruction_offset = p_instruction_offset
	instruction_length = p_instruction_length


func serialize() -> PackedByteArray:
	var data := PackedByteArray()
	data.append_array(GDCLEB128.encode_unsigned(dialogue_id))
	data.append_array(GDCLEB128.encode_unsigned(dialogue_identifier_string_index))
	data.append_array(GDCLEB128.encode_unsigned(speaker_override_string_index_plus_one))
	data.append_array(GDCLEB128.encode_unsigned(instruction_offset))
	data.append_array(GDCLEB128.encode_unsigned(instruction_length))
	return data
