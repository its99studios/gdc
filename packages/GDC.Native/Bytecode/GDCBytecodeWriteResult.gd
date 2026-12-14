@tool
class_name GDCBytecodeWriteResult
extends RefCounted


var data: PackedByteArray
var error: String


func _init(p_data: PackedByteArray = PackedByteArray(), p_error: String = "") -> void:
	data = p_data
	error = p_error


func is_valid() -> bool:
	return error.is_empty()
