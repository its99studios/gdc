@tool
class_name GDCBytecodeLoweringResult
extends RefCounted


var dialogues: Array[GDCBytecodeDialogue] = []
var diagnostics: Array[GDCBytecodeLoweringDiagnostic] = []


func _init(
	p_dialogues: Array[GDCBytecodeDialogue] = [],
	p_diagnostics: Array[GDCBytecodeLoweringDiagnostic] = []
) -> void:
	dialogues = p_dialogues
	diagnostics = p_diagnostics


func is_valid() -> bool:
	return diagnostics.is_empty()
