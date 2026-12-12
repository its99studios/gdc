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

	public GDCProjectCompilationResult Compile(string projectPath)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(projectPath);

		string projectRoot = Path.GetFullPath(projectPath);
		if (!Directory.Exists(projectRoot))
			throw new DirectoryNotFoundException($"Godot project directory does not exist: {projectRoot}");

		string outputRoot = Path.Combine(projectRoot, ".godot", "gdc");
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

			Directory.CreateDirectory(Path.GetDirectoryName(outputPath)!);
			File.WriteAllBytes(outputPath, result.bytecode);
			compiledFiles.Add(outputPath);
		}

		return new GDCProjectCompilationResult(compiledFiles, diagnostics);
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
}
