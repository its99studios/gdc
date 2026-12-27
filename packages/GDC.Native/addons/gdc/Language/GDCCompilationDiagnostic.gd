@tool
class_name GDCCompilationDiagnostic
extends RefCounted


var stage: GDCCompilationStage.Stage
var code: String
var message: String
var location: GDCSourceLocation


func _init(
	p_stage: GDCCompilationStage.Stage,
	p_code: String,
	p_message: String,
	p_location: GDCSourceLocation
) -> void:
	stage = p_stage
	code = p_code
	message = p_message
	location = p_location
