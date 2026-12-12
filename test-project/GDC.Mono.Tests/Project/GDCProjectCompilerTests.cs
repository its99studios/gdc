using GDC.Mono.Bytecode;
using GDC.Mono.Project;
using Xunit;

namespace GDC.Mono.Tests.Project;

public sealed class GDCProjectCompilerTests
{
	[Fact]
	public void Compile_FindsSourcesAnywhereAndPreservesRelativePaths()
	{
		using TemporaryProject project = new();
		project.WriteSource("Characters/Player.gdc2", CharacterSource("Player"));
		project.WriteSource("Quests/Main/Introduction.gdc2", CharacterSource("Introduction"));
		project.WriteSource("dialogue/merchant.gdc2", CharacterSource("Merchant"));

		GDCProjectCompilationResult result = new GDCProjectCompiler().Compile(project.path);

		Assert.True(result.is_valid);
		Assert.Equal(3, result.compiledFiles.Count);
		Assert.True(File.Exists(project.OutputPath("Characters/Player.gdcb")));
		Assert.True(File.Exists(project.OutputPath("Quests/Main/Introduction.gdcb")));
		Assert.True(File.Exists(project.OutputPath("dialogue/merchant.gdcb")));

		using FileStream stream = File.OpenRead(project.OutputPath("Characters/Player.gdcb"));
		Assert.Equal("Player", new GDCBytecodeReader().Read(stream).characterName);
	}

	[Fact]
	public void Compile_SkipsGodotGitAndProjectAddonsDirectories()
	{
		using TemporaryProject project = new();
		project.WriteSource("Characters/Player.gdc2", CharacterSource("Player"));
		project.WriteSource(".godot/generated.gdc2");
		project.WriteSource(".git/hooks/example.gdc2");
		project.WriteSource("addons/example/plugin.gdc2");
		project.WriteSource("Characters/addons/Dialogue.gdc2", CharacterSource("Dialogue"));

		GDCProjectCompilationResult result = new GDCProjectCompiler().Compile(project.path);

		Assert.True(result.is_valid);
		Assert.Equal(2, result.compiledFiles.Count);
		Assert.True(File.Exists(project.OutputPath("Characters/Player.gdcb")));
		Assert.False(File.Exists(project.OutputPath(".godot/generated.gdcb")));
		Assert.False(File.Exists(project.OutputPath(".git/hooks/example.gdcb")));
		Assert.False(File.Exists(project.OutputPath("addons/example/plugin.gdcb")));
		Assert.True(File.Exists(project.OutputPath("Characters/addons/Dialogue.gdcb")));
	}

	[Fact]
	public void Compile_InvalidSourceReportsDiagnosticsAndRemovesStaleBytecode()
	{
		using TemporaryProject project = new();
		string sourcePath = project.WriteSource("dialogue/Player.gdc2");
		string outputPath = project.OutputPath("dialogue/Player.gdcb");
		Directory.CreateDirectory(Path.GetDirectoryName(outputPath)!);
		File.WriteAllBytes(outputPath, [1, 2, 3]);
		File.WriteAllText(sourcePath, """
character Player
dialogue start:
	say "Hello" $
	end
""");

		GDCProjectCompilationResult result = new GDCProjectCompiler().Compile(project.path);

		Assert.False(result.is_valid);
		Assert.Empty(result.compiledFiles);
		Assert.NotEmpty(result.diagnostics);
		Assert.Empty(result.validationDiagnostics);
		Assert.All(result.diagnostics, diagnostic => Assert.Equal(sourcePath, diagnostic.sourcePath));
		Assert.False(File.Exists(outputPath));
	}

	[Fact]
	public void Compile_ContinuesCompilingOtherSourcesWhenOneSourceFails()
	{
		using TemporaryProject project = new();
		project.WriteSource("valid/Player.gdc2");
		string invalidPath = project.WriteSource("invalid/Player.gdc2");
		File.WriteAllText(invalidPath, """
character Player
dialogue start:
	say "Hello" $
	end
""");

		GDCProjectCompilationResult result = new GDCProjectCompiler().Compile(project.path);

		Assert.False(result.is_valid);
		Assert.Single(result.compiledFiles);
		Assert.True(File.Exists(project.OutputPath("valid/Player.gdcb")));
		Assert.False(File.Exists(project.OutputPath("invalid/Player.gdcb")));
		Assert.Contains(result.diagnostics, diagnostic => diagnostic.sourcePath == invalidPath);
	}

	[Fact]
	public void Compile_ValidatesAllFilesTogetherBeforeWritingBytecode()
	{
		using TemporaryProject project = new();
		project.WriteSource("Characters/Child.gdc2", """
extends MissingParent
character Child
dialogue start:
	switch missing
	end
""");

		GDCProjectCompilationResult result = new GDCProjectCompiler().Compile(project.path);

		Assert.False(result.is_valid);
		Assert.Empty(result.diagnostics);
		Assert.Contains(result.validationDiagnostics, diagnostic => diagnostic.code == "PRJ004");
		Assert.Contains(result.validationDiagnostics, diagnostic => diagnostic.code == "PRJ006");
		Assert.Empty(result.compiledFiles);
		Assert.False(File.Exists(project.OutputPath("Characters/Child.gdcb")));
	}

	[Fact]
	public void Compile_ValidatesCrossFileReferencesBeforeWritingBytecode()
	{
		using TemporaryProject project = new();
		project.WriteSource("Characters/Child.gdc2", """
extends Parent
character Child
dialogue start:
	end
""");
		project.WriteSource("Characters/Parent.gdc2", """
character Parent
dialogue start:
	end
""");

		GDCProjectCompilationResult result = new GDCProjectCompiler().Compile(project.path);

		Assert.True(result.is_valid);
		Assert.Empty(result.validationDiagnostics);
		Assert.Equal(2, result.compiledFiles.Count);
	}

	[Fact]
	public void Compile_EmptyProjectReturnsValidResult()
	{
		using TemporaryProject project = new();

		GDCProjectCompilationResult result = new GDCProjectCompiler().Compile(project.path);

		Assert.True(result.is_valid);
		Assert.Empty(result.compiledFiles);
		Assert.Empty(result.diagnostics);
		Assert.Empty(result.validationDiagnostics);
	}

	[Fact]
	public void Compile_NonexistentProjectThrowsDirectoryNotFoundException()
	{
		using TemporaryProject project = new();

		Assert.Throws<DirectoryNotFoundException>(() =>
			new GDCProjectCompiler().Compile(Path.Combine(project.path, "missing")));
	}

	private static string CharacterSource(string characterName) => $"""
character {{characterName}}
dialogue start:
	end
""";

	private sealed class TemporaryProject : IDisposable
	{
		public string path { get; } = Path.Combine(
			Path.GetTempPath(),
			"GDCProjectCompilerTests",
			Guid.NewGuid().ToString("N"));

		public TemporaryProject()
		{
			Directory.CreateDirectory(path);
		}

		public string WriteSource(string relativePath, string? source = null)
		{
			string sourcePath = Path.Combine(path, relativePath);
			Directory.CreateDirectory(Path.GetDirectoryName(sourcePath)!);
			File.WriteAllText(sourcePath, source ?? """
character Player
dialogue start:
	end
""");
			return sourcePath;
		}

		public string OutputPath(string relativePath) =>
			Path.Combine(path, ".godot", "gdc", relativePath);

		public void Dispose()
		{
			if (Directory.Exists(path))
				Directory.Delete(path, recursive: true);
		}
	}
}
