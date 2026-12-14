@tool
class_name GDCProjectValidationResult
extends RefCounted


var diagnostics: Array[GDCProjectValidationDiagnostic] = []


func _init(p_diagnostics: Array[GDCProjectValidationDiagnostic] = []) -> void:
	diagnostics = p_diagnostics


func is_valid() -> bool:
	return diagnostics.is_empty()
