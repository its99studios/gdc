@tool
class_name GDCBytecodeDialogueDirectory
extends RefCounted


var entries: Array[GDCBytecodeDialogueDirectoryEntry] = []


func add(
	dialogue_identifier_string_index: int,
	instruction_offset: int,
	instruction_length: int,
	speaker_override_string_index_plus_one: int = 0
) -> GDCBytecodeDialogueDirectoryEntry:
	var entry := GDCBytecodeDialogueDirectoryEntry.new(
		entries.size(),
		dialogue_identifier_string_index,
		speaker_override_string_index_plus_one,
		instruction_offset,
		instruction_length
	)
	entries.append(entry)
	return entry


func serialize() -> PackedByteArray:
	var data := PackedByteArray()
	for entry in entries:
		data.append_array(entry.serialize())
	return data


static func deserialize(
	data: PackedByteArray,
	dialogue_count: int,
	start_offset: int = 0
) -> Dictionary:
	if dialogue_count < 0:
		return {"success": false, "error": "The dialogue count cannot be negative.", "offset": start_offset}

	var directory := GDCBytecodeDialogueDirectory.new()
	var offset := start_offset

	for expected_id in range(dialogue_count):
		var values: Array[int] = []
		for _field in range(5):
			var decoded := GDCLEB128.decode_unsigned(data, offset)
			if not decoded.success:
				return {"success": false, "error": decoded.error, "offset": decoded.offset}
			values.append(decoded.value)
			offset = decoded.offset

		if values[0] != expected_id:
			return {"success": false, "error": "Dialogue directory IDs must be sequential and in declaration order.", "offset": offset}

		directory.add(values[1], values[3], values[4], values[2])

	return {"success": true, "directory": directory, "offset": offset}
