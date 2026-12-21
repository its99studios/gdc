@tool
class_name GDCBytecodeCompatibility
extends RefCounted


static func is_supported(bytecode_version: int) -> bool:
	return bytecode_version == GDCBytecodeVersion.CURRENT


static func validate(bytecode_version: int) -> bool:
	return is_supported(bytecode_version)
