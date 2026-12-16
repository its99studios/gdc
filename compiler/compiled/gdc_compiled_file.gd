@tool
class_name GDCCompiledFile
extends RefCounted


var character: String
var dialogues: Array[GDCCompiledDialogue] = []
var parents: Array[String] = []


func _init(
	p_character: String = "",
	p_dialogues: Array[GDCCompiledDialogue] = [],
	p_parents: Array[String] = []
) -> void:
	character = p_character
	dialogues = p_dialogues
	parents = p_parents
