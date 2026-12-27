@tool
class_name GDCLoadDiagnostic
extends RefCounted


var code: String
var message: String
var source_path: String


func _init(p_code: String, p_message: String, p_source_path: String) -> void:
	code = p_code
	message = p_message
	source_path = p_source_path
