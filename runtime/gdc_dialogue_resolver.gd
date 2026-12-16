@tool
class_name GDCDialogueResolver
extends RefCounted


var root_character: String = ""
var _root_dialogues: Array[GDCCompiledDialogue] = []
var _root_parents: Array[String] = []
var _character_files: Dictionary = {}


func _init(
	root_file: Variant,
	character_files: Array[GDCDialogueFile] = []
) -> void:
	if root_file is GDCCompiledFile or root_file is GDCDialogueFile:
		root_character = root_file.character
		_root_dialogues = root_file.dialogues
		_root_parents = root_file.parents

	for file in character_files:
		if file == null or file.character.is_empty():
			continue

		if file.character == root_character:
			continue

		if not _character_files.has(file.character):
			_character_files[file.character] = file


func resolve(dialogue_identifier: String) -> GDCCompiledDialogue:
	if root_character.is_empty() or dialogue_identifier.strip_edges().is_empty():
		return null

	return _resolve_from(
		root_character,
		dialogue_identifier,
		{}
	)


func _resolve_from(
	character: String,
	dialogue_identifier: String,
	visited: Dictionary
) -> GDCCompiledDialogue:
	if visited.has(character):
		return null

	visited[character] = true

	var dialogues: Array[GDCCompiledDialogue] = []
	var parents: Array[String] = []

	if character == root_character:
		dialogues = _root_dialogues
		parents = _root_parents
	elif _character_files.has(character):
		var file: GDCDialogueFile = _character_files[character]
		dialogues = file.dialogues
		parents = file.parents
	else:
		return null

	for dialogue in dialogues:
		if dialogue.identifier == dialogue_identifier:
			return dialogue

	for parent in parents:
		var inherited := _resolve_from(
			parent,
			dialogue_identifier,
			visited
		)
		if inherited != null:
			return inherited

	return null
