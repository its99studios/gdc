@tool
class_name GDCCompilationStage
extends RefCounted


enum Stage {
	LEXING,
	PARSING,
	SEMANTIC_ANALYSIS,
	BYTECODE_LOWERING,
	BYTECODE_SERIALIZATION
}
