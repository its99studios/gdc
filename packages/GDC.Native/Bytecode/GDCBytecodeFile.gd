@tool
class_name GDCBytecodeFile
extends RefCounted


var bytecode_version: int
var character_name: String
var parents: Array[String] = []
var dialogues: Array[GDCBytecodeDialogue] = []


func _init(
	p_bytecode_version: int = GDCBytecodeVersion.CURRENT,
	p_character_name: String = "",
	p_dialogues: Array[GDCBytecodeDialogue] = [],
	p_parents: Array[String] = []
) -> void:
	bytecode_version = p_bytecode_version
	character_name = p_character_name
	dialogues = p_dialogues
	parents = p_parents
