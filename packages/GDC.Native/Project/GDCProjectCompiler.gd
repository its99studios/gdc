@tool
class_name GDCProjectCompiler
extends RefCounted


const EXCLUDED_DIRECTORIES: Array[String] = [".godot", ".git"]


func compile(project_path: String) -> GDCProjectCompilationResult:
	var project_root := project_path
	if project_root.begins_with("res://"):
		project_root = ProjectSettings.globalize_path(project_root)
	project_root = project_root.simplify_path()

	if not DirAccess.dir_exists_absolute(project_root):
		var invalid_diagnostic := GDCCompilationDiagnostic.new(
			GDCCompilationStage.Stage.BYTECODE_SERIALIZATION,
			"PRJ000",
			"Godot project directory does not exist: %s" % project_root,
			GDCSourceLocation.new()
		)
		return GDCProjectCompilationResult.new(
			[],
			[GDCProjectCompilationDiagnostic.new(project_root, invalid_diagnostic)]
		)

	var output_root := project_root.path_join(".godot").path_join("gdc")
	var compiler := GDCCompiler.new()
	var reader := GDCBytecodeReader.new()
	var compiled_sources: Array[Dictionary] = []
	var compiled_files: Array[String] = []
	var diagnostics: Array[GDCProjectCompilationDiagnostic] = []

	for source_path in _enumerate_source_files(project_root):
		var relative_path := source_path.substr(project_root.length()).trim_prefix("/")
		var relative_directory := relative_path.get_base_dir()
		var output_name := relative_path.get_file().get_basename() + ".gdcb"
		var output_path := output_root.path_join(relative_directory).path_join(output_name)

		var source := FileAccess.get_file_as_string(source_path)
		var compilation := compiler.compile(source)
		if not compilation.is_valid():
			for diagnostic in compilation.diagnostics:
				diagnostics.append(
					GDCProjectCompilationDiagnostic.new(source_path, diagnostic)
				)
			_remove_file_if_exists(output_path)
			continue

		var bytecode_result := reader.read(compilation.bytecode)
		if not bytecode_result.is_valid():
			var diagnostic := GDCCompilationDiagnostic.new(
				GDCCompilationStage.Stage.BYTECODE_SERIALIZATION,
				"PRJ007",
				"Compiled bytecode could not be read: %s" % bytecode_result.error,
				GDCSourceLocation.new()
			)
			diagnostics.append(GDCProjectCompilationDiagnostic.new(source_path, diagnostic))
			_remove_file_if_exists(output_path)
			continue

		compiled_sources.append({
			"source_path": source_path,
			"output_path": output_path,
			"bytecode": compilation.bytecode,
			"bytecode_file": bytecode_result.file
		})

	var validation_diagnostics: Array[GDCProjectValidationDiagnostic] = []
	if diagnostics.is_empty():
		var bytecode_files: Array[GDCBytecodeFile] = []
		for source in compiled_sources:
			bytecode_files.append(source.bytecode_file)
		var validation := GDCProjectValidator.new().validate(bytecode_files)
		validation_diagnostics = validation.diagnostics

		if not validation.is_valid():
			for source in compiled_sources:
				_remove_file_if_exists(source.output_path)

	if not diagnostics.is_empty() or validation_diagnostics.is_empty():
		for source in compiled_sources:
			var output_directory: String = str(source.output_path).get_base_dir()
			var make_directory_error := DirAccess.make_dir_recursive_absolute(output_directory)
			if make_directory_error != OK:
				var directory_diagnostic := GDCCompilationDiagnostic.new(
					GDCCompilationStage.Stage.BYTECODE_SERIALIZATION,
					"PRJ008",
					"Could not create bytecode output directory: %s" % output_directory,
					GDCSourceLocation.new()
				)
				diagnostics.append(
					GDCProjectCompilationDiagnostic.new(source.source_path, directory_diagnostic)
				)
				continue

			var output := FileAccess.open(source.output_path, FileAccess.WRITE)
			if output == null:
				var write_diagnostic := GDCCompilationDiagnostic.new(
					GDCCompilationStage.Stage.BYTECODE_SERIALIZATION,
					"PRJ009",
					"Could not write compiled bytecode: %s" % source.output_path,
					GDCSourceLocation.new()
				)
				diagnostics.append(
					GDCProjectCompilationDiagnostic.new(source.source_path, write_diagnostic)
				)
				continue

			output.store_buffer(source.bytecode)
			output.close()
			compiled_files.append(source.output_path)

	return GDCProjectCompilationResult.new(
		compiled_files,
		diagnostics,
		validation_diagnostics
	)


func _enumerate_source_files(project_root: String) -> Array[String]:
	var source_files: Array[String] = []
	var directories: Array[String] = [project_root]

	while not directories.is_empty():
		var current_directory: String = directories.pop_back()
		var directory_access := DirAccess.open(current_directory)
		if directory_access == null:
			continue

		for file_name in directory_access.get_files():
			if file_name.get_extension().to_lower() == "gdc2":
				source_files.append(current_directory.path_join(file_name))

		for directory_name in directory_access.get_directories():
			if directory_name in EXCLUDED_DIRECTORIES:
				continue
			if current_directory == project_root and directory_name == "addons":
				continue
			if directory_access.is_link(directory_name):
				continue

			directories.append(current_directory.path_join(directory_name))

	return source_files


func _remove_file_if_exists(path: String) -> void:
	if FileAccess.file_exists(path):
		DirAccess.remove_absolute(path)
