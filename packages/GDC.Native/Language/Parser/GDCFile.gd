@tool
class_name GDCFile
extends RefCounted
var character: String
var parents: Array[String] = []
var dialogues: Array[GDCDialogue] = []
func _init(p_character: String = "", p_dialogues: Array[GDCDialogue] = [], p_parents: Array[String] = []) -> void:
	character = p_character
	dialogues = p_dialogues
	parents = p_parents
