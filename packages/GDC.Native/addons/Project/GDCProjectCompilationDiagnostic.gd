@tool
class_name GDCProjectCompilationDiagnostic
extends RefCounted


var source_path: String
var diagnostic: GDCCompilationDiagnostic


func _init(p_source_path: String, p_diagnostic: GDCCompilationDiagnostic) -> void:
	source_path = p_source_path
	diagnostic = p_diagnostic
