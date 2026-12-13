@tool
class_name GDCBytecodeWriter
extends RefCounted


func write(file: GDCBytecodeFile) -> GDCBytecodeWriteResult:
	if file == null:
		return GDCBytecodeWriteResult.new(PackedByteArray(), "A bytecode file is required.")
	if not GDCBytecodeCompatibility.is_supported(file.bytecode_version):
		return GDCBytecodeWriteResult.new(PackedByteArray(), "The bytecode version is not supported.")
	if file.character_name.strip_edges().is_empty():
		return GDCBytecodeWriteResult.new(PackedByteArray(), "The character name cannot be empty.")

	var unique_parents: Dictionary = {}
	for parent in file.parents:
		if parent.strip_edges().is_empty():
			return GDCBytecodeWriteResult.new(PackedByteArray(), "Parent character names cannot be empty.")
		if unique_parents.has(parent):
			return GDCBytecodeWriteResult.new(PackedByteArray(), "Parent character names cannot contain duplicates.")
		unique_parents[parent] = true

	for dialogue in file.dialogues:
		var validation_error := _validate_dialogue(dialogue)
		if not validation_error.is_empty():
			return GDCBytecodeWriteResult.new(PackedByteArray(), validation_error)

	var string_table := GDCBytecodeStringTable.new()
	var character_name_index := string_table.add(
		GDCBytecodeStringTable.CHARACTER_NAME,
		file.character_name
	)
	var parent_indices: Array[int] = []
	for parent in file.parents:
		parent_indices.append(string_table.add(GDCBytecodeStringTable.CHARACTER_NAME, parent))

	var dialogue_identifier_indices: Array[int] = []
	var speaker_override_indices_plus_one: Array[int] = []
	for index in range(file.dialogues.size()):
		var dialogue := file.dialogues[index]
		var identifier := dialogue.identifier
		if identifier.strip_edges().is_empty():
			identifier = "dialogue_%d" % index
		dialogue_identifier_indices.append(
			string_table.add(GDCBytecodeStringTable.DIALOGUE_IDENTIFIER, identifier)
		)

		if dialogue.speaker_override.strip_edges().is_empty():
			speaker_override_indices_plus_one.append(0)
		else:
			speaker_override_indices_plus_one.append(
				string_table.add(
					GDCBytecodeStringTable.GENERAL_STRING,
					dialogue.speaker_override
				) + 1
			)

	var instruction_writer := GDCBytecodeInstructionWriter.new()
	var instruction_data: Array[PackedByteArray] = []
	var total_instruction_data_length := 0

	for dialogue in file.dialogues:
		var dialogue_data := PackedByteArray()
		for instruction in dialogue.instructions:
			var encoded := instruction_writer.write(instruction, string_table)
			if encoded.is_empty():
				return GDCBytecodeWriteResult.new(PackedByteArray(), "The dialogue contains an unsupported instruction.")
			dialogue_data.append_array(encoded)
		instruction_data.append(dialogue_data)
		total_instruction_data_length += dialogue_data.size()

	var directory := GDCBytecodeDialogueDirectory.new()
	var instruction_offset := 0
	for index in range(instruction_data.size()):
		var dialogue_data := instruction_data[index]
		directory.add(
			dialogue_identifier_indices[index],
			instruction_offset,
			dialogue_data.size(),
			speaker_override_indices_plus_one[index]
		)
		instruction_offset += dialogue_data.size()

	var metadata := GDCBytecodeMetadata.new(
		file.dialogues.size(),
		total_instruction_data_length,
		character_name_index,
		parent_indices
	)
	var payload := PackedByteArray()
	payload.append_array(metadata.serialize())
	payload.append_array(directory.serialize())
	payload.append_array(string_table.serialize())
	for dialogue_data in instruction_data:
		payload.append_array(dialogue_data)

	var header := GDCBytecodeHeader.new(file.bytecode_version, payload.size()).serialize()
	if header.is_empty():
		return GDCBytecodeWriteResult.new(PackedByteArray(), "The bytecode header could not be serialized.")

	header.append_array(payload)
	return GDCBytecodeWriteResult.new(header)


func _validate_dialogue(dialogue: GDCBytecodeDialogue) -> String:
	if dialogue.instructions.is_empty() or not dialogue.instructions.back() is GDCBytecodeEndInstruction:
		return "Every dialogue must end with exactly one End instruction."

	for index in range(dialogue.instructions.size() - 1):
		if dialogue.instructions[index] is GDCBytecodeEndInstruction:
			return "An End instruction cannot appear before the end of a dialogue."

	for instruction in dialogue.instructions:
		var nested_error := _validate_nested_instruction(instruction)
		if not nested_error.is_empty():
			return nested_error

	return ""


func _validate_nested_instruction(instruction: GDCBytecodeInstruction) -> String:
	if not instruction is GDCBytecodeChoiceInstruction:
		return ""

	for option in instruction.options:
		for nested_instruction in option.instructions:
			if nested_instruction is GDCBytecodeEndInstruction:
				return "End instructions are not allowed inside Choice options."
			var nested_error := _validate_nested_instruction(nested_instruction)
			if not nested_error.is_empty():
				return nested_error

	return ""
