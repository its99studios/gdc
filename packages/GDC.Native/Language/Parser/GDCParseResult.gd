@tool
class_name GDCParseResult
extends RefCounted


var file: GDCFile
var errors: Array[String] = []
var lexer_diagnostics: Array[GDCLexerDiagnostic] = []


func _init(
	p_file: GDCFile = null,
	p_errors: Array[String] = [],
	p_lexer_diagnostics: Array[GDCLexerDiagnostic] = []
) -> void:
	file = p_file
	errors = p_errors
	lexer_diagnostics = p_lexer_diagnostics


func is_valid() -> bool:
	return errors.is_empty() and lexer_diagnostics.is_empty() and file != null
