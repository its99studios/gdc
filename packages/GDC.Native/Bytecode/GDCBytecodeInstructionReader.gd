@tool
class_name GDCBytecodeInstructionReader
extends RefCounted


func read(
	data: PackedByteArray,
	string_table: GDCBytecodeStringTable,
	declared_length: int = -1
) -> Dictionary:
	var end_offset := data.size() if declared_length < 0 else declared_length
	if end_offset < 0 or end_offset > data.size():
		return {"success": false, "error": "The instruction data is incomplete.", "instructions": []}

	var instructions: Array[GDCBytecodeInstruction] = []
	var offset := 0
	while offset < end_offset:
		var decoded := _read_instruction(data, offset, end_offset, string_table, false)
		if not decoded.success:
			return {"success": false, "error": decoded.error, "instructions": instructions}
		instructions.append(decoded.instruction)
		offset = decoded.offset

	if offset != end_offset:
		return {"success": false, "error": "An instruction extends beyond its dialogue's instruction data.", "instructions": instructions}

	return {"success": true, "instructions": instructions, "offset": offset}


func _read_instruction(
	data: PackedByteArray,
	start_offset: int,
	end_offset: int,
	string_table: GDCBytecodeStringTable,
	nested: bool
) -> Dictionary:
	if start_offset >= end_offset:
		return {"success": false, "error": "The instruction data is incomplete.", "offset": start_offset}

	var opcode: int = data[start_offset]
	var offset := start_offset + 1

	match opcode:
		GDCBytecodeOpcode.END:
			if nested:
				return {"success": false, "error": "End instructions are not allowed inside Choice options.", "offset": offset}
			return {"success": true, "instruction": GDCBytecodeEndInstruction.new(), "offset": offset}
		GDCBytecodeOpcode.SAY:
			return _read_say(data, offset, end_offset, string_table)
		GDCBytecodeOpcode.SET_SPEAKER:
			var speaker := _read_string(data, offset, end_offset, string_table, GDCBytecodeStringTable.CHARACTER_NAME)
			if not speaker.success:
				return speaker
			return {"success": true, "instruction": GDCBytecodeSetSpeakerInstruction.new(speaker.value), "offset": speaker.offset}
		GDCBytecodeOpcode.WAIT:
			return _read_wait(data, offset, end_offset)
		GDCBytecodeOpcode.CHOICE:
			return _read_choice(data, offset, end_offset, string_table)
		GDCBytecodeOpcode.EVENT:
			var event_name := _read_string(data, offset, end_offset, string_table, GDCBytecodeStringTable.EVENT_NAME)
			if not event_name.success:
				return event_name
			return {"success": true, "instruction": GDCBytecodeEventInstruction.new(event_name.value), "offset": event_name.offset}
		GDCBytecodeOpcode.SWITCH:
			var dialogue_name := _read_string(data, offset, end_offset, string_table, GDCBytecodeStringTable.DIALOGUE_IDENTIFIER)
			if not dialogue_name.success:
				return dialogue_name
			return {"success": true, "instruction": GDCBytecodeSwitchInstruction.new(dialogue_name.value), "offset": dialogue_name.offset}
		_:
			return {"success": false, "error": "Unknown instruction opcode: 0x%02X." % opcode, "offset": offset}


func _read_say(
	data: PackedByteArray,
	start_offset: int,
	end_offset: int,
	string_table: GDCBytecodeStringTable
) -> Dictionary:
	var text := _read_string(data, start_offset, end_offset, string_table, GDCBytecodeStringTable.DIALOGUE_TEXT)
	if not text.success:
		return text
	var offset: int = text.offset
	if offset >= end_offset:
		return {"success": false, "error": "The Say instruction is missing its flags byte.", "offset": offset}

	var flags: int = data[offset]
	offset += 1
	if (flags & 0xF0) != 0:
		return {"success": false, "error": "The Say instruction contains unknown flags.", "offset": offset}

	var speaker_override := ""
	if (flags & (1 << 1)) != 0:
		var speaker := _read_string(data, offset, end_offset, string_table, GDCBytecodeStringTable.CHARACTER_NAME)
		if not speaker.success:
			return speaker
		speaker_override = speaker.value
		offset = speaker.offset

	var has_auto_advance := (flags & 1) != 0
	var auto_advance_unit := (flags >> 2) & 0x03
	if not has_auto_advance and auto_advance_unit != GDCBytecodeWaitInstruction.Unit.SECONDS:
		return {"success": false, "error": "The Say instruction specifies an auto-advance unit without a duration.", "offset": offset}
	if auto_advance_unit > GDCBytecodeWaitInstruction.Unit.PHYSICS_FRAMES:
		return {"success": false, "error": "The Say instruction contains an unknown auto-advance time unit.", "offset": offset}

	var instruction := GDCBytecodeSayInstruction.new(text.value, speaker_override)
	instruction.has_auto_advance = has_auto_advance
	instruction.auto_advance_unit = auto_advance_unit

	if has_auto_advance:
		if auto_advance_unit == GDCBytecodeWaitInstruction.Unit.SECONDS:
			var seconds := _read_float32(data, offset, end_offset)
			if not seconds.success:
				return seconds
			if not is_finite(seconds.value) or seconds.value < 0.0:
				return {"success": false, "error": "The Say instruction contains an invalid auto-advance duration.", "offset": seconds.offset}
			instruction.auto_advance_seconds = seconds.value
			offset = seconds.offset
		else:
			var frames := _read_u32(data, offset, end_offset)
			if not frames.success:
				return frames
			instruction.auto_advance_frames = frames.value
			offset = frames.offset

	return {"success": true, "instruction": instruction, "offset": offset}


func _read_wait(data: PackedByteArray, start_offset: int, end_offset: int) -> Dictionary:
	if start_offset >= end_offset:
		return {"success": false, "error": "The Wait instruction is missing its time unit.", "offset": start_offset}

	var unit: int = data[start_offset]
	var offset := start_offset + 1
	match unit:
		GDCBytecodeWaitInstruction.Unit.SECONDS:
			var seconds := _read_float32(data, offset, end_offset)
			if not seconds.success:
				return seconds
			if not is_finite(seconds.value) or seconds.value < 0.0:
				return {"success": false, "error": "The Wait instruction contains an invalid duration.", "offset": seconds.offset}
			return {
				"success": true,
				"instruction": GDCBytecodeWaitInstruction.new(unit, seconds.value),
				"offset": seconds.offset
			}
		GDCBytecodeWaitInstruction.Unit.FRAMES, GDCBytecodeWaitInstruction.Unit.PHYSICS_FRAMES:
			var frames := _read_u32(data, offset, end_offset)
			if not frames.success:
				return frames
			return {
				"success": true,
				"instruction": GDCBytecodeWaitInstruction.new(unit, 0.0, frames.value),
				"offset": frames.offset
			}
		_:
			return {"success": false, "error": "Unknown Wait time unit: 0x%02X." % unit, "offset": offset}


func _read_choice(
	data: PackedByteArray,
	start_offset: int,
	end_offset: int,
	string_table: GDCBytecodeStringTable
) -> Dictionary:
	var count := GDCLEB128.decode_unsigned(data, start_offset)
	if not count.success:
		return count
	if count.value > 2147483647:
		return {"success": false, "error": "The Choice instruction contains too many options.", "offset": count.offset}

	var offset: int = count.offset
	var options: Array[GDCBytecodeChoiceOption] = []
	for _option_index in range(count.value):
		var option_text := _read_string(data, offset, end_offset, string_table, GDCBytecodeStringTable.DIALOGUE_TEXT)
		if not option_text.success:
			return option_text
		offset = option_text.offset

		var instruction_count := GDCLEB128.decode_unsigned(data, offset)
		if not instruction_count.success:
			return instruction_count
		if instruction_count.value > 2147483647:
			return {"success": false, "error": "A Choice option contains too many instructions.", "offset": instruction_count.offset}
		offset = instruction_count.offset

		var nested_instructions: Array[GDCBytecodeInstruction] = []
		for _instruction_index in range(instruction_count.value):
			var nested := _read_instruction(data, offset, end_offset, string_table, true)
			if not nested.success:
				return nested
			nested_instructions.append(nested.instruction)
			offset = nested.offset

		options.append(GDCBytecodeChoiceOption.new(option_text.value, nested_instructions))

	return {
		"success": true,
		"instruction": GDCBytecodeChoiceInstruction.new(options),
		"offset": offset
	}


func _read_string(
	data: PackedByteArray,
	start_offset: int,
	end_offset: int,
	string_table: GDCBytecodeStringTable,
	expected_type: int
) -> Dictionary:
	var decoded := GDCLEB128.decode_unsigned(data, start_offset)
	if not decoded.success:
		return decoded
	if decoded.offset > end_offset:
		return {"success": false, "error": "The string index exceeds the instruction boundary.", "offset": decoded.offset}
	if decoded.value >= string_table.count:
		return {"success": false, "error": "The instruction references an unknown string index.", "offset": decoded.offset}
	if string_table.get_string_type(decoded.value) != expected_type:
		return {"success": false, "error": "The instruction references a string with the wrong type.", "offset": decoded.offset}
	return {
		"success": true,
		"value": string_table.get_string(decoded.value),
		"offset": decoded.offset
	}


func _read_float32(data: PackedByteArray, offset: int, end_offset: int) -> Dictionary:
	if offset + 4 > end_offset:
		return {"success": false, "error": "The instruction contains an incomplete float32 value.", "offset": offset}
	return {"success": true, "value": data.decode_float(offset), "offset": offset + 4}


func _read_u32(data: PackedByteArray, offset: int, end_offset: int) -> Dictionary:
	if offset + 4 > end_offset:
		return {"success": false, "error": "The instruction contains an incomplete uint32 value.", "offset": offset}
	return {"success": true, "value": data.decode_u32(offset), "offset": offset + 4}
