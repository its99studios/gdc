@tool
class_name GDCBytecodeLoweringDiagnostic
extends RefCounted


var code: String
var message: String
var location: GDCSourceLocation


func _init(p_code: String, p_message: String, p_location: GDCSourceLocation) -> void:
	code = p_code
	message = p_message
	location = p_location
