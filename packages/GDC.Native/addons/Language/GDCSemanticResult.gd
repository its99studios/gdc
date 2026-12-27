@tool
class_name GDCSemanticResult
extends RefCounted


var diagnostics: Array[GDCSemanticDiagnostic] = []


func _init(p_diagnostics: Array[GDCSemanticDiagnostic] = []) -> void:
	diagnostics = p_diagnostics


func is_valid() -> bool:
	return diagnostics.is_empty()
