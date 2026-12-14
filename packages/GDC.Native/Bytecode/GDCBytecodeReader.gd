@tool
class_name GDCBytecodeReader
extends RefCounted


func read(data: PackedByteArray) -> GDCBytecodeReadResult:
	var header_result := GDCBytecodeHeader.deserialize(data)
	if not header_result.success:
		return GDCBytecodeReadResult.new(null, header_result.error)

	var header: GDCBytecodeHeader = header_result.header
	if not GDCBytecodeCompatibility.is_supported(header.bytecode_version):
		return GDCBytecodeReadResult.new(null, "The bytecode version is not supported.")
	if header.payload_length > 2147483647:
		return GDCBytecodeReadResult.new(null, "The bytecode payload exceeds the supported size.")

	var payload_start: int = header_result.offset
	var payload_end := payload_start + header.payload_length
	if payload_end > data.size():
		return GDCBytecodeReadResult.new(null, "The bytecode payload is incomplete.")
	if payload_end < data.size():
		return GDCBytecodeReadResult.new(null, "The bytecode file contains data after its declared payload.")

	var payload := data.slice(payload_start, payload_end)
	var metadata_result := GDCBytecodeMetadata.deserialize(payload)
	if not metadata_result.success:
		return GDCBytecodeReadResult.new(null, metadata_result.error)
	var metadata: GDCBytecodeMetadata = metadata_result.metadata

	if metadata.dialogue_count > 2147483647:
		return GDCBytecodeReadResult.new(null, "The dialogue count exceeds the supported directory size.")

	var directory_result := GDCBytecodeDialogueDirectory.deserialize(
		payload,
		metadata.dialogue_count,
		metadata_result.offset
	)
	if not directory_result.success:
		return GDCBytecodeReadResult.new(null, directory_result.error)
	var directory: GDCBytecodeDialogueDirectory = directory_result.directory

	var string_table_result := GDCBytecodeStringTable.deserialize(payload, directory_result.offset)
	if not string_table_result.success:
		return GDCBytecodeReadResult.new(null, string_table_result.error)
	var string_table: GDCBytecodeStringTable = string_table_result.string_table

	if metadata.character_name_string_index >= string_table.count:
		return GDCBytecodeReadResult.new(null, "The character name string index is outside the string table.")
	if string_table.get_string_type(metadata.character_name_string_index) != GDCBytecodeStringTable.CHARACTER_NAME:
		return GDCBytecodeReadResult.new(null, "The character name string index does not reference a character name.")

	var character_name := string_table.get_string(metadata.character_name_string_index)
	if character_name.strip_edges().is_empty():
		return GDCBytecodeReadResult.new(null, "The character name cannot be empty.")

	var parents: Array[String] = []
	var unique_parents: Dictionary = {}
	for parent_index in metadata.parent_character_string_indices:
		if parent_index >= string_table.count or string_table.get_string_type(parent_index) != GDCBytecodeStringTable.CHARACTER_NAME:
			return GDCBytecodeReadResult.new(null, "A parent character index does not reference a character name.")
		var parent_name := string_table.get_string(parent_index)
		if parent_name.strip_edges().is_empty() or unique_parents.has(parent_name):
			return GDCBytecodeReadResult.new(null, "Parent character names must be non-empty and unique.")
		unique_parents[parent_name] = true
		parents.append(parent_name)

	if metadata.instruction_data_length > 2147483647:
		return GDCBytecodeReadResult.new(null, "The instruction data exceeds the supported size.")

	var instruction_data_offset: int = string_table_result.offset
	var instruction_data_end := instruction_data_offset + metadata.instruction_data_length
	if instruction_data_end > payload.size():
		return GDCBytecodeReadResult.new(null, "The instruction data is incomplete.")
	if instruction_data_end < payload.size():
		return GDCBytecodeReadResult.new(null, "The bytecode payload contains unexpected trailing data.")

	var instruction_data := payload.slice(instruction_data_offset, instruction_data_end)
	var dialogues: Array[GDCBytecodeDialogue] = []
	var expected_offset := 0
	var instruction_reader := GDCBytecodeInstructionReader.new()

	for entry in directory.entries:
		if entry.dialogue_identifier_string_index >= string_table.count:
			return GDCBytecodeReadResult.new(null, "A dialogue identifier string index is outside the string table.")
		if string_table.get_string_type(entry.dialogue_identifier_string_index) != GDCBytecodeStringTable.DIALOGUE_IDENTIFIER:
			return GDCBytecodeReadResult.new(null, "A dialogue identifier index does not reference a dialogue identifier.")

		var identifier := string_table.get_string(entry.dialogue_identifier_string_index)
		if identifier.strip_edges().is_empty():
			return GDCBytecodeReadResult.new(null, "Dialogue identifiers cannot be empty.")

		var speaker_override := ""
		if entry.speaker_override_string_index_plus_one > 0:
			var speaker_index := entry.speaker_override_string_index_plus_one - 1
			if speaker_index >= string_table.count or string_table.get_string_type(speaker_index) != GDCBytecodeStringTable.GENERAL_STRING:
				return GDCBytecodeReadResult.new(null, "A dialogue speaker override index does not reference a general string.")
			speaker_override = string_table.get_string(speaker_index)
			if speaker_override.strip_edges().is_empty():
				return GDCBytecodeReadResult.new(null, "Dialogue speaker overrides cannot be empty.")

		if entry.instruction_offset != expected_offset:
			return GDCBytecodeReadResult.new(null, "Dialogue instruction ranges must be contiguous and in declaration order.")
		var end_offset := entry.instruction_offset + entry.instruction_length
		if end_offset < entry.instruction_offset or end_offset > metadata.instruction_data_length:
			return GDCBytecodeReadResult.new(null, "A dialogue instruction range extends beyond the instruction data.")

		var dialogue_data := instruction_data.slice(entry.instruction_offset, end_offset)
		var instruction_result := instruction_reader.read(
			dialogue_data,
			string_table,
			entry.instruction_length
		)
		if not instruction_result.success:
			return GDCBytecodeReadResult.new(null, instruction_result.error)

		var instructions: Array[GDCBytecodeInstruction] = instruction_result.instructions
		if instructions.is_empty() or not instructions.back() is GDCBytecodeEndInstruction:
			return GDCBytecodeReadResult.new(null, "Every dialogue must end with an End instruction.")
		for index in range(instructions.size() - 1):
			if instructions[index] is GDCBytecodeEndInstruction:
				return GDCBytecodeReadResult.new(null, "An End instruction cannot appear before the end of a dialogue.")

		dialogues.append(GDCBytecodeDialogue.new(instructions, identifier, speaker_override))
		expected_offset = end_offset

	if expected_offset != metadata.instruction_data_length:
		return GDCBytecodeReadResult.new(null, "The dialogue directory does not cover the complete instruction data section.")

	return GDCBytecodeReadResult.new(
		GDCBytecodeFile.new(header.bytecode_version, character_name, dialogues, parents)
	)
