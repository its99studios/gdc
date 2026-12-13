@tool
class_name GDCCompilationResult
extends RefCounted


var bytecode: PackedByteArray
var diagnostics: Array[GDCCompilationDiagnostic] = []


func _init(
	p_bytecode: PackedByteArray = PackedByteArray(),
	p_diagnostics: Array[GDCCompilationDiagnostic] = []
) -> void:
	bytecode = p_bytecode
	diagnostics = p_diagnostics


func is_valid() -> bool:
	return not bytecode.is_empty() and diagnostics.is_empty()
