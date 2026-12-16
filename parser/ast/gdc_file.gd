@tool
class_name GDCFile
extends RefCounted


var character: String
var dialogues: Array[GDCDialogue] = []
var parents: Array[String] = []


func _init(
	p_character: String = "",
	p_dialogues: Array[GDCDialogue] = [],
	p_parents: Array[String] = []
) -> void:
	character = p_character
	dialogues = p_dialogues
	parents = p_parents
