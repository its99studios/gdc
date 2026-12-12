using GDC.Mono.Bytecode;
using GDC.Mono.Language;

namespace GDC.Mono.Project;

public sealed class GDCProjectCompiler
{
	private static readonly HashSet<string> excludedDirectories = new(StringComparer.Ordinal)
	{
		".godot",
		".git"
	};

	private readonly GDCCompiler _compiler = new();
	private readonly GDCBytecodeReader _bytecodeReader = new();
	private readonly GDCProjectValidator _validator = new();

	public GDCProjectCompilationResult Compile(string projectPath)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(projectPath);

		string projectRoot = Path.GetFullPath(projectPath);
		if (!Directory.Exists(projectRoot))
			throw new DirectoryNotFoundException($"Godot project directory does not exist: {projectRoot}");

		string outputRoot = Path.Combine(projectRoot, ".godot", "gdc");
		List<CompiledSource> compiledSources = [];
		List<string> compiledFiles = [];
		List<GDCProjectCompilationDiagnostic> diagnostics = [];

		foreach (string sourcePath in EnumerateSourceFiles(projectRoot))
		{
			string relativePath = Path.GetRelativePath(projectRoot, sourcePath);
			string outputPath = Path.Combine(outputRoot, Path.ChangeExtension(relativePath, ".gdcb"));

			string source = File.ReadAllText(sourcePath);
			GDCCompilationResult result = _compiler.Compile(source);

			if (!result.is_valid || result.bytecode is null)
			{
				foreach (GDCCompilationDiagnostic diagnostic in result.diagnostics)
					diagnostics.Add(new GDCProjectCompilationDiagnostic(sourcePath, diagnostic));

				if (File.Exists(outputPath))
					File.Delete(outputPath);

				continue;
			}

			using MemoryStream stream = new(result.bytecode, writable: false);
			GDCBytecodeFile bytecodeFile = _bytecodeReader.Read(stream);
			compiledSources.Add(new CompiledSource(sourcePath, outputPath, result.bytecode, bytecodeFile));
		}

		List<GDCProjectValidationDiagnostic> validationDiagnostics = [];

		if (diagnostics.Count == 0)
		{
			GDCProjectValidationResult validationResult = _validator.Validate(
				compiledSources.Select(source => source.bytecodeFile));

			validationDiagnostics.AddRange(validationResult.diagnostics);

			if (!validationResult.is_valid)
			{
				foreach (CompiledSource source in compiledSources)
				{
					if (File.Exists(source.outputPath))
						File.Delete(source.outputPath);
				}
			}
		}

		if (diagnostics.Count > 0 || validationDiagnostics.Count == 0)
		{
			foreach (CompiledSource source in compiledSources)
			{
				Directory.CreateDirectory(Path.GetDirectoryName(source.outputPath)!);
				File.WriteAllBytes(source.outputPath, source.bytecode);
				compiledFiles.Add(source.outputPath);
			}
		}

		return new GDCProjectCompilationResult(compiledFiles, diagnostics, validationDiagnostics);
	}

	private static IEnumerable<string> EnumerateSourceFiles(string projectRoot)
	{
		Stack<string> directories = new();
		directories.Push(projectRoot);

		while (directories.Count > 0)
		{
			string currentDirectory = directories.Pop();

			foreach (string filePath in Directory.EnumerateFiles(currentDirectory))
			{
				if (string.Equals(Path.GetExtension(filePath), ".gdc2", StringComparison.OrdinalIgnoreCase))
					yield return filePath;
			}

			foreach (string directoryPath in Directory.EnumerateDirectories(currentDirectory))
			{
				string directoryName = Path.GetFileName(directoryPath);
				bool isProjectAddonsDirectory =
					string.Equals(currentDirectory, projectRoot, StringComparison.Ordinal) &&
					string.Equals(directoryName, "addons", StringComparison.Ordinal);

				if (excludedDirectories.Contains(directoryName) || isProjectAddonsDirectory)
					continue;

				if ((File.GetAttributes(directoryPath) & FileAttributes.ReparsePoint) != 0)
					continue;

				directories.Push(directoryPath);
			}
		}
	}

	private sealed record CompiledSource(
		string sourcePath,
		string outputPath,
		byte[] bytecode,
		GDCBytecodeFile bytecodeFile);
}
