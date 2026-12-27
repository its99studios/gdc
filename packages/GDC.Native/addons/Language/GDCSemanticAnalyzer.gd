@tool
class_name GDCSemanticAnalyzer
extends RefCounted


var diagnostics: Array[GDCSemanticDiagnostic] = []
var _dialogues: Dictionary = {}


func analyze(file: GDCFile) -> GDCSemanticResult:
	diagnostics.clear()
	_dialogues.clear()

	for dialogue in file.dialogues:
		if _dialogues.has(dialogue.identifier):
			_report(
				"SEM001",
				"Dialogue '%s' is declared more than once." % dialogue.identifier,
				dialogue.location
			)
		else:
			_dialogues[dialogue.identifier] = true

	var parent_names: Dictionary = {}
	for parent in file.parents:
		if parent_names.has(parent):
			_report(
				"SEM002",
				"Character '%s' extends '%s' more than once." % [file.character, parent],
				file.location
			)
		else:
			parent_names[parent] = true

		if parent == file.character:
			_report(
				"SEM003",
				"Character '%s' cannot extend itself." % file.character,
				file.location
			)

	return GDCSemanticResult.new(diagnostics)


func _report(code: String, message: String, location: GDCSourceLocation) -> void:
	diagnostics.append(GDCSemanticDiagnostic.new(code, message, location))
