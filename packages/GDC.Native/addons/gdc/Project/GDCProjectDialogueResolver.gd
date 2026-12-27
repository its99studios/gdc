@tool
class_name GDCProjectDialogueResolver
extends RefCounted


var _characters: Dictionary = {}


func _init(files: Array[GDCBytecodeFile] = []) -> void:
	for file in files:
		if file != null and not _characters.has(file.character_name):
			_characters[file.character_name] = file


func resolve(character_name: String, dialogue_identifier: String) -> GDCResolvedDialogue:
	if character_name.strip_edges().is_empty() or dialogue_identifier.strip_edges().is_empty():
		return null
	if not _characters.has(character_name):
		return null

	var visited: Dictionary = {}
	return _resolve_from(
		character_name,
		character_name,
		dialogue_identifier,
		visited
	)


func _resolve_from(
	requested_character_name: String,
	current_character_name: String,
	dialogue_identifier: String,
	visited: Dictionary
) -> GDCResolvedDialogue:
	if visited.has(current_character_name) or not _characters.has(current_character_name):
		return null
	visited[current_character_name] = true

	var file: GDCBytecodeFile = _characters[current_character_name]
	for dialogue in file.dialogues:
		if dialogue.identifier == dialogue_identifier:
			var speaker := dialogue.speaker_override
			if speaker.strip_edges().is_empty():
				speaker = requested_character_name
			return GDCResolvedDialogue.new(
				requested_character_name,
				current_character_name,
				speaker,
				dialogue
			)

	for parent_name in file.parents:
		var inherited := _resolve_from(
			requested_character_name,
			parent_name,
			dialogue_identifier,
			visited
		)
		if inherited != null:
			return inherited

	return null
