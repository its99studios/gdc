@tool
class_name GDCBytecodeHeader
extends RefCounted


const MAGIC_SIGNATURE: String = "GDCB"
const SIZE: int = 16


var bytecode_version: int
var payload_length: int


func _init(p_bytecode_version: int = 0, p_payload_length: int = 0) -> void:
	bytecode_version = p_bytecode_version
	payload_length = p_payload_length


func serialize() -> PackedByteArray:
	if bytecode_version < 0 or payload_length < 0:
		return PackedByteArray()

	var data := MAGIC_SIGNATURE.to_ascii_buffer()
	data.resize(SIZE)
	data.encode_u32(4, bytecode_version)
	data.encode_u64(8, payload_length)
	return data


static func deserialize(data: PackedByteArray, start_offset: int = 0) -> Dictionary:
	if start_offset < 0 or start_offset + SIZE > data.size():
		return {"success": false, "error": "The GDC bytecode header is incomplete."}

	var signature := data.slice(start_offset, start_offset + 4).get_string_from_ascii()
	if signature != MAGIC_SIGNATURE:
		return {"success": false, "error": "Invalid GDC bytecode signature."}

	var version := data.decode_u32(start_offset + 4)
	var payload_length := data.decode_u64(start_offset + 8)
	if payload_length < 0:
		return {"success": false, "error": "The GDC bytecode payload length cannot be negative."}

	return {
		"success": true,
		"header": GDCBytecodeHeader.new(version, payload_length),
		"offset": start_offset + SIZE
	}
