@tool
extends EditorPlugin


const COMPILE_MENU_ITEM := "Compile GDC Project"


var _filesystem: EditorFileSystem
var _is_compiling: bool = false


func _enter_tree() -> void:
	add_tool_menu_item(COMPILE_MENU_ITEM, _compile_project)
	_filesystem = EditorInterface.get_resource_filesystem()
	if _filesystem != null and not _filesystem.filesystem_changed.is_connected(_on_filesystem_changed):
		_filesystem.filesystem_changed.connect(_on_filesystem_changed)

	if _filesystem == null or not _filesystem.is_scanning():
		_compile_project()


func _exit_tree() -> void:
	if _filesystem != null and _filesystem.filesystem_changed.is_connected(_on_filesystem_changed):
		_filesystem.filesystem_changed.disconnect(_on_filesystem_changed)
	remove_tool_menu_item(COMPILE_MENU_ITEM)


func _on_filesystem_changed() -> void:
	_compile_project()


func _compile_project() -> void:
	if _is_compiling:
		return

	_is_compiling = true
	var project_root := ProjectSettings.globalize_path("res://")
	var result := GDCProjectCompiler.new().compile(project_root)
	_is_compiling = false

	for item in result.diagnostics:
		var diagnostic: GDCCompilationDiagnostic = item.diagnostic
		push_error(
			"[GDC] %s: %s (line %d, column %d)"
			% [
				item.source_path,
				diagnostic.message,
				diagnostic.location.line,
				diagnostic.location.column
			]
		)

	for diagnostic in result.validation_diagnostics:
		push_error("[GDC] %s" % diagnostic.message)

	if result.is_valid():
		print("[GDC] Compiled %d dialogue file(s)." % result.compiled_files.size())
