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
		project.WriteSource("Characters/Player.gdc2");
		project.WriteSource("Quests/Main/Introduction.gdc2");
		project.WriteSource("dialogue/merchant.gdc2");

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
	public void Compile_SkipsGodotGitAndAddonsDirectories()
	{
		using TemporaryProject project = new();
		project.WriteSource("Characters/Player.gdc2");
		project.WriteSource(".godot/generated.gdc2");
		project.WriteSource(".git/hooks/example.gdc2");
		project.WriteSource("addons/example/plugin.gdc2");
		project.WriteSource("Characters/addons/ignored.gdc2");

		GDCProjectCompilationResult result = new GDCProjectCompiler().Compile(project.path);

		Assert.True(result.is_valid);
		Assert.Equal(2, result.compiledFiles.Count);
		Assert.True(File.Exists(project.OutputPath("Characters/Player.gdcb")));
		Assert.False(File.Exists(project.OutputPath(".godot/generated.gdcb")));
		Assert.False(File.Exists(project.OutputPath(".git/hooks/example.gdcb")));
		Assert.False(File.Exists(project.OutputPath("addons/example/plugin.gdcb")));
		Assert.True(File.Exists(project.OutputPath("Characters/addons/ignored.gdcb")));
	}

	[Fact]
	public void Compile_InvalidSourceReportsDiagnosticsAndRemovesStaleBytecode()
	{
		using TemporaryProject project = new();
		string sourcePath = project.WriteSource("dialogue/Player.gdc2");
		string outputPath = project.OutputPath("dialogue/Player.gdcb");
		Directory.CreateDirectory(Path.GetDirectoryName(outputPath)!);
		File.WriteAllBytes(outputPath, [1, 2, 3]);
		File.WriteAllText(sourcePath, "character Player\ndialogue start:\n\tsay \"Hello\" $\n\tend\n");

		GDCProjectCompilationResult result = new GDCProjectCompiler().Compile(project.path);

		Assert.False(result.is_valid);
		Assert.Empty(result.compiledFiles);
		Assert.NotEmpty(result.diagnostics);
		Assert.All(result.diagnostics, diagnostic => Assert.Equal(sourcePath, diagnostic.sourcePath));
		Assert.False(File.Exists(outputPath));
	}

	[Fact]
	public void Compile_ContinuesCompilingOtherSourcesWhenOneSourceFails()
	{
		using TemporaryProject project = new();
		project.WriteSource("valid/Player.gdc2");
		string invalidPath = project.WriteSource("invalid/Player.gdc2");
		File.WriteAllText(invalidPath, "character Player\\ndialogue start:\\n\\tsay \\"Hello\\" $\\n\\tend\\n");

		GDCProjectCompilationResult result = new GDCProjectCompiler().Compile(project.path);

		Assert.False(result.is_valid);
		Assert.Single(result.compiledFiles);
		Assert.True(File.Exists(project.OutputPath("valid/Player.gdcb")));
		Assert.False(File.Exists(project.OutputPath("invalid/Player.gdcb")));
		Assert.Contains(result.diagnostics, diagnostic => diagnostic.sourcePath == invalidPath);
	}

	[Fact]
	public void Compile_EmptyProjectReturnsValidResult()
	{
		using TemporaryProject project = new();

		GDCProjectCompilationResult result = new GDCProjectCompiler().Compile(project.path);

		Assert.True(result.is_valid);
		Assert.Empty(result.compiledFiles);
		Assert.Empty(result.diagnostics);
	}

	[Fact]
	public void Compile_NonexistentProjectThrowsDirectoryNotFoundException()
	{
		using TemporaryProject project = new();

		Assert.Throws<DirectoryNotFoundException>(() =>
			new GDCProjectCompiler().Compile(Path.Combine(project.path, "missing")));
	}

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

		public string WriteSource(string relativePath)
		{
			string sourcePath = Path.Combine(path, relativePath);
			Directory.CreateDirectory(Path.GetDirectoryName(sourcePath)!);
			File.WriteAllText(sourcePath, $"character Player\ndialogue start:\n\tend\n");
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
