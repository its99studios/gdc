@tool
class_name GDCDialogueLoader
extends RefCounted


var _project_root: String
var _cache: Dictionary = {}


func _init(project_root: String) -> void:
	_project_root = project_root.simplify_path()


func load(path_or_uid: String) -> GDCLoadResult:
	if path_or_uid.strip_edges().is_empty():
		return _failure("LOAD000", "A dialogue source path or UID is required.", path_or_uid)

	var source_path := path_or_uid
	if path_or_uid.begins_with("uid://"):
		source_path = ResourceUID.ensure_path(path_or_uid)
		if source_path.is_empty():
			return _failure("LOAD002", "The resource UID could not be resolved.", path_or_uid)
	elif not path_or_uid.begins_with("res://"):
		return _failure("LOAD000", "The path must begin with 'res://' or 'uid://'.", path_or_uid)

	if not source_path.begins_with("res://"):
		return _failure("LOAD002", "The resource UID did not resolve to a project resource path.", path_or_uid)
	if source_path.get_extension().to_lower() != "gdc2":
		return _failure("LOAD005", "The resolved resource must be a .gdc2 dialogue source file.", source_path)

	var relative_path := source_path.substr("res://".length()).simplify_path()
	if (
		relative_path.is_empty()
		or relative_path == ".."
		or relative_path.begins_with("../")
		or relative_path.is_absolute_path()
	):
		return _failure("LOAD005", "The resource path must remain inside the project directory.", source_path)

	var source_file_path := _project_root.path_join(relative_path)
	if _cache.has(source_file_path):
		return GDCLoadResult.new(_cache[source_file_path])

	if not FileAccess.file_exists(source_file_path):
		return _failure("LOAD001", "The dialogue source file does not exist.", source_path)

	var output_relative_path := relative_path.get_base_dir().path_join(
		relative_path.get_file().get_basename() + ".gdcb"
	)
	var bytecode_path := _project_root.path_join(".godot/gdc").path_join(output_relative_path)
	if not FileAccess.file_exists(bytecode_path):
		return _failure(
			"LOAD003",
			"Compiled dialogue bytecode was not found. Compile the project before loading this dialogue.",
			source_path
		)

	var bytecode := FileAccess.get_file_as_bytes(bytecode_path)
	var read_result := GDCBytecodeReader.new().read(bytecode)
	if not read_result.is_valid():
		return _failure(
			"LOAD004",
			"The compiled dialogue bytecode could not be loaded: %s" % read_result.error,
			source_path
		)

	_cache[source_file_path] = read_result.file
	return GDCLoadResult.new(read_result.file)


func clear_cache() -> void:
	_cache.clear()


func _failure(code: String, message: String, source_path: String) -> GDCLoadResult:
	return GDCLoadResult.new(
		null,
		GDCLoadDiagnostic.new(code, message, source_path)
	)
