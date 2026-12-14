@tool
class_name GDCParserDiagnostic
extends RefCounted


var code: String
var message: String
var line: int
var column: int


func _init(p_code: String, p_message: String, p_line: int, p_column: int) -> void:
	code = p_code
	message = p_message
	line = p_line
	column = p_column
