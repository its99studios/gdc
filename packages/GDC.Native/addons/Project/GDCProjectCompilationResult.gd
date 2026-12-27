@tool
class_name GDCProjectCompilationResult
extends RefCounted


var compiled_files: Array[String] = []
var diagnostics: Array[GDCProjectCompilationDiagnostic] = []
var validation_diagnostics: Array[GDCProjectValidationDiagnostic] = []


func _init(
	p_compiled_files: Array[String] = [],
	p_diagnostics: Array[GDCProjectCompilationDiagnostic] = [],
	p_validation_diagnostics: Array[GDCProjectValidationDiagnostic] = []
) -> void:
	compiled_files = p_compiled_files
	diagnostics = p_diagnostics
	validation_diagnostics = p_validation_diagnostics


func is_valid() -> bool:
	return diagnostics.is_empty() and validation_diagnostics.is_empty()
