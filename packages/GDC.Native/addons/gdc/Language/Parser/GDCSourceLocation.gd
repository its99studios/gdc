@tool
class_name GDCSourceLocation
extends RefCounted


var line: int
var column: int


func _init(p_line: int = 1, p_column: int = 1) -> void:
	line = maxi(1, p_line)
	column = maxi(1, p_column)
