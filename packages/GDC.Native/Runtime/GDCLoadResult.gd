@tool
class_name GDCLoadResult
extends RefCounted


var bytecode_file: GDCBytecodeFile
var diagnostic: GDCLoadDiagnostic


func _init(
	p_bytecode_file: GDCBytecodeFile = null,
	p_diagnostic: GDCLoadDiagnostic = null
) -> void:
	bytecode_file = p_bytecode_file
	diagnostic = p_diagnostic


func is_valid() -> bool:
	return bytecode_file != null and diagnostic == null
