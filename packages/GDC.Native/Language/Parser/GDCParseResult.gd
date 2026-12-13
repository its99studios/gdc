@tool
class_name GDCParseResult
extends RefCounted


var file: GDCFile
var errors: Array[String] = []
var lexer_diagnostics: Array[GDCLexerDiagnostic] = []
var parser_diagnostics: Array[GDCParserDiagnostic] = []


func _init(
	p_file: GDCFile = null,
	p_errors: Array[String] = [],
	p_lexer_diagnostics: Array[GDCLexerDiagnostic] = [],
	p_parser_diagnostics: Array[GDCParserDiagnostic] = []
) -> void:
	file = p_file
	errors = p_errors
	lexer_diagnostics = p_lexer_diagnostics
	parser_diagnostics = p_parser_diagnostics


func is_valid() -> bool:
	return errors.is_empty() and lexer_diagnostics.is_empty() and parser_diagnostics.is_empty() and file != null
