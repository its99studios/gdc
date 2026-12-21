@tool
class_name GDCBytecodeMetadata
extends RefCounted


var dialogue_count: int
var instruction_data_length: int
var character_name_string_index: int
var parent_character_string_indices: Array[int] = []


func _init(
	p_dialogue_count: int = 0,
	p_instruction_data_length: int = 0,
	p_character_name_string_index: int = 0,
	p_parent_character_string_indices: Array[int] = []
) -> void:
	dialogue_count = p_dialogue_count
	instruction_data_length = p_instruction_data_length
	character_name_string_index = p_character_name_string_index
	parent_character_string_indices = p_parent_character_string_indices


func serialize() -> PackedByteArray:
	var data := PackedByteArray()
	data.append_array(GDCLEB128.encode_unsigned(dialogue_count))
	data.append_array(GDCLEB128.encode_unsigned(instruction_data_length))
	data.append_array(GDCLEB128.encode_unsigned(character_name_string_index))
	data.append_array(GDCLEB128.encode_unsigned(parent_character_string_indices.size()))
	for parent_index in parent_character_string_indices:
		data.append_array(GDCLEB128.encode_unsigned(parent_index))
	return data


static func deserialize(data: PackedByteArray, start_offset: int = 0) -> Dictionary:
	var values: Array[int] = []
	var offset := start_offset
	for _index in range(4):
		var decoded := GDCLEB128.decode_unsigned(data, offset)
		if not decoded.success:
			return {"success": false, "error": decoded.error, "offset": decoded.offset}
		values.append(decoded.value)
		offset = decoded.offset

	if values[3] > 2147483647:
		return {"success": false, "error": "The parent character count exceeds the supported limit.", "offset": offset}

	var parents: Array[int] = []
	for _index in range(values[3]):
		var decoded := GDCLEB128.decode_unsigned(data, offset)
		if not decoded.success:
			return {"success": false, "error": decoded.error, "offset": decoded.offset}
		parents.append(decoded.value)
		offset = decoded.offset

	return {
		"success": true,
		"metadata": GDCBytecodeMetadata.new(values[0], values[1], values[2], parents),
		"offset": offset
	}
