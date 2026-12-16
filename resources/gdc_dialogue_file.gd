@tool
class_name GDCDialogueFile
extends Resource


@export_multiline var source_code: String = ""
@export var character: String = ""
@export var dialogues: Array[GDCCompiledDialogue] = []
@export var parents: Array[String] = []


func load_dialogue(identifier: String) -> GDCCompiledDialogue:
	for dialogue in dialogues:
		if dialogue.identifier == identifier:
			return dialogue

	return null
