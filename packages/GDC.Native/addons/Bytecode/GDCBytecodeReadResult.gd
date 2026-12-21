@tool
class_name GDCBytecodeReadResult
extends RefCounted


var file: GDCBytecodeFile
var error: String


func _init(p_file: GDCBytecodeFile = null, p_error: String = "") -> void:
	file = p_file
	error = p_error


func is_valid() -> bool:
	return file != null and error.is_empty()
