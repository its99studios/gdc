@tool
class_name GDCDialogueResolver
extends RefCounted


var _root_file: GDCCompiledFile
var _character_files: Dictionary = {}


func _init(
	root_file: GDCCompiledFile,
	character_files: Array[GDCDialogueFile] = []
) -> void:
	_root_file = root_file

	for file in character_files:
		if file == null or file.character.is_empty():
			continue

		if file.character == _root_file.character:
			continue

		if not _character_files.has(file.character):
			_character_files[file.character] = file


func resolve(dialogue_identifier: String) -> GDCCompiledDialogue:
	if _root_file == null or dialogue_identifier.strip_edges().is_empty():
		return null

	return _resolve_from(
		_root_file.character,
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

	if character == _root_file.character:
		dialogues = _root_file.dialogues
		parents = _root_file.parents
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
