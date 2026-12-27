@tool
class_name GDCCompiler
extends RefCounted


func compile(source: String) -> GDCCompilationResult:
	var diagnostics: Array[GDCCompilationDiagnostic] = []
	var lexer := GDCLexer.new()
	var tokens := lexer.tokenize(source)
	var parse_result := GDCParser.new().parse(tokens, lexer.diagnostics)

	for diagnostic in parse_result.lexer_diagnostics:
		diagnostics.append(
			GDCCompilationDiagnostic.new(
				GDCCompilationStage.Stage.LEXING,
				diagnostic.code,
				diagnostic.message,
				GDCSourceLocation.new(diagnostic.line, diagnostic.column)
			)
		)

	for diagnostic in parse_result.parser_diagnostics:
		diagnostics.append(
			GDCCompilationDiagnostic.new(
				GDCCompilationStage.Stage.PARSING,
				diagnostic.code,
				diagnostic.message,
				GDCSourceLocation.new(diagnostic.line, diagnostic.column)
			)
		)

	if not parse_result.is_valid():
		return GDCCompilationResult.new(PackedByteArray(), diagnostics)

	var file: GDCFile = parse_result.file
	var semantic_result := GDCSemanticAnalyzer.new().analyze(file)
	for diagnostic in semantic_result.diagnostics:
		diagnostics.append(
			GDCCompilationDiagnostic.new(
				GDCCompilationStage.Stage.SEMANTIC_ANALYSIS,
				diagnostic.code,
				diagnostic.message,
				diagnostic.location
			)
		)

	if not semantic_result.is_valid():
		return GDCCompilationResult.new(PackedByteArray(), diagnostics)

	var lowering_result := GDCBytecodeLowerer.new().lower(file)
	for diagnostic in lowering_result.diagnostics:
		diagnostics.append(
			GDCCompilationDiagnostic.new(
				GDCCompilationStage.Stage.BYTECODE_LOWERING,
				diagnostic.code,
				diagnostic.message,
				diagnostic.location
			)
		)

	if not lowering_result.is_valid():
		return GDCCompilationResult.new(PackedByteArray(), diagnostics)

	var bytecode_file := GDCBytecodeFile.new(
		GDCBytecodeVersion.CURRENT,
		file.character,
		lowering_result.dialogues,
		file.parents
	)
	var write_result := GDCBytecodeWriter.new().write(bytecode_file)
	if not write_result.is_valid():
		diagnostics.append(
			GDCCompilationDiagnostic.new(
				GDCCompilationStage.Stage.BYTECODE_SERIALIZATION,
				"SER001",
				write_result.error,
				file.location
			)
		)
		return GDCCompilationResult.new(PackedByteArray(), diagnostics)

	return GDCCompilationResult.new(write_result.data, diagnostics)
