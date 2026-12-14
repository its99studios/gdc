@tool
class_name GDCLEB128
extends RefCounted


static func encode_unsigned(value: int) -> PackedByteArray:
	var bytes := PackedByteArray()
	if value < 0:
		return bytes

	while value >= 0x80:
		bytes.append((value & 0x7F) | 0x80)
		value >>= 7

	bytes.append(value & 0x7F)
	return bytes


static func decode_unsigned(data: PackedByteArray, start_offset: int = 0) -> Dictionary:
	var value: int = 0
	var offset := start_offset

	for index in range(9):
		if offset >= data.size():
			return {
				"success": false,
				"error": "The LEB128 value is incomplete.",
				"offset": offset
			}

		var current_byte: int = data[offset]
		offset += 1
		var payload := current_byte & 0x7F
		value |= payload << (index * 7)

		if (current_byte & 0x80) == 0:
			if index > 0 and payload == 0:
				return {
					"success": false,
					"error": "The LEB128 value uses a non-canonical encoding.",
					"offset": offset
				}
			return {
				"success": true,
				"value": value,
				"offset": offset
			}

	return {
		"success": false,
		"error": "The LEB128 value exceeds the supported signed 64-bit range.",
		"offset": offset
	}
