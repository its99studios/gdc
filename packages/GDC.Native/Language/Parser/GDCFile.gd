@tool
class_name GDCFile
extends RefCounted


var character: String
var parents: Array[String] = []
var dialogues: Array[GDCDialogue] = []
var location: GDCSourceLocation


func _init(
	p_character: String = "",
	p_dialogues: Array[GDCDialogue] = [],
	p_parents: Array[String] = [],
	p_location: GDCSourceLocation = null
) -> void:
	character = p_character
	dialogues = p_dialogues
	parents = p_parents
	location = p_location if p_location != null else GDCSourceLocation.new()
