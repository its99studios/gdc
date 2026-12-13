@tool
class_name GDCBytecodeStringTable
extends RefCounted


const DIALOGUE_TEXT: int = 0x00
const CHARACTER_NAME: int = 0x01
const EVENT_NAME: int = 0x02
const DIALOGUE_IDENTIFIER: int = 0x03
const GENERAL_STRING: int = 0x04


var _values: Array[String] = []
var _types: Array[int] = []
var _indices: Dictionary = {}


var count: int:
	get:
		return _values.size()


func add(string_type: int, value: String) -> int:
	if string_type < DIALOGUE_TEXT or string_type > GENERAL_STRING:
		return -1

	var key := "%d:%s" % [string_type, value]
	if _indices.has(key):
		return _indices[key]

	var index := _values.size()
	_types.append(string_type)
	_values.append(value)
	_indices[key] = index
	return index


func get_string(index: int) -> String:
	if index < 0 or index >= _values.size():
		return ""
	return _values[index]


func get_string_type(index: int) -> int:
	if index < 0 or index >= _types.size():
		return -1
	return _types[index]


func serialize() -> PackedByteArray:
	var data := GDCLEB128.encode_unsigned(_values.size())
	for index in range(_values.size()):
		var string_bytes := _values[index].to_utf8_buffer()
		data.append(_types[index])
		data.append_array(GDCLEB128.encode_unsigned(string_bytes.size()))
		data.append_array(string_bytes)
	return data


static func deserialize(data: PackedByteArray, start_offset: int = 0) -> Dictionary:
	var count_result := GDCLEB128.decode_unsigned(data, start_offset)
	if not count_result.success:
		return {"success": false, "error": count_result.error, "offset": count_result.offset}
	if count_result.value > 2147483647:
		return {"success": false, "error": "The string count exceeds the supported table size.", "offset": count_result.offset}

	var table := GDCBytecodeStringTable.new()
	var offset: int = count_result.offset

	for index in range(count_result.value):
		if offset >= data.size():
			return {"success": false, "error": "The string table contains an incomplete entry.", "offset": offset}

		var string_type: int = data[offset]
		offset += 1
		if string_type > GENERAL_STRING:
			return {"success": false, "error": "The string table contains an unknown string type.", "offset": offset}

		var length_result := GDCLEB128.decode_unsigned(data, offset)
		if not length_result.success:
			return {"success": false, "error": length_result.error, "offset": length_result.offset}
		if length_result.value > 2147483647:
			return {"success": false, "error": "A string exceeds the supported byte length.", "offset": length_result.offset}

		offset = length_result.offset
		var byte_length: int = length_result.value
		if offset + byte_length > data.size():
			return {"success": false, "error": "The string table contains an incomplete string.", "offset": offset}

		var string_bytes := data.slice(offset, offset + byte_length)
		var value := string_bytes.get_string_from_utf8()
		if value.to_utf8_buffer() != string_bytes:
			return {"success": false, "error": "The string table contains invalid UTF-8 data.", "offset": offset}
		offset += byte_length

		var added_index := table.add(string_type, value)
		if added_index != index:
			return {"success": false, "error": "The string table contains duplicate entries.", "offset": offset}

	return {"success": true, "string_table": table, "offset": offset}
