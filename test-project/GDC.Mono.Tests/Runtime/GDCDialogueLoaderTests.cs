using GDC.Mono;
using GDC.Mono.Bytecode;
using GDC.Mono.Language;
using GDC.Mono.Runtime;
using Xunit;

namespace GDC.Mono.Tests.Runtime;

public sealed class GDCDialogueLoaderTests
{
	[Fact]
	public void Load_ReadsCompiledBytecodeAndCachesByResolvedSourcePath()
	{
		using TemporaryProject project = new();
		project.WriteSourceAndBytecode("Characters/Player.gdc2", "Player");

		GDCDialogueLoader loader = new(project.path, _ => null);
		GDCLoadResult first = loader.Load("res://Characters/Player.gdc2");
		GDCLoadResult second = loader.Load("res://Characters/Player.gdc2");

		Assert.True(first.is_valid);
		Assert.Same(first.bytecodeFile, second.bytecodeFile);
		Assert.Equal("Player", first.bytecodeFile!.characterName);
	}

	[Fact]
	public void Load_PathAndUidShareTheSameCacheEntry()
	{
		using TemporaryProject project = new();
		project.WriteSourceAndBytecode("Characters/Player.gdc2", "Player");

		GDCDialogueLoader loader = new(project.path, _ => "res://Characters/Player.gdc2");
		GDCLoadResult fromPath = loader.Load("res://Characters/Player.gdc2");
		GDCLoadResult fromUid = loader.Load("uid://player");

		Assert.True(fromPath.is_valid);
		Assert.Same(fromPath.bytecodeFile, fromUid.bytecodeFile);
	}

	[Fact]
	public void Load_InvalidUidReturnsDiagnostic()
	{
		using TemporaryProject project = new();
		GDCDialogueLoader loader = new(project.path, _ => null);

		GDCLoadResult result = loader.Load("uid://missing");

		Assert.False(result.is_valid);
		Assert.Null(result.bytecodeFile);
		Assert.Equal("LOAD002", result.diagnostic!.code);
	}

	[Fact]
	public void Load_MissingSourceReturnsDiagnostic()
	{
		using TemporaryProject project = new();
		GDCDialogueLoader loader = new(project.path, _ => null);

		GDCLoadResult result = loader.Load("res://Characters/Missing.gdc2");

		Assert.False(result.is_valid);
		Assert.Equal("LOAD001", result.diagnostic!.code);
	}

	[Fact]
	public void Load_MissingBytecodeReturnsDiagnostic()
	{
		using TemporaryProject project = new();
		project.WriteSource("Characters/Player.gdc2");
		GDCDialogueLoader loader = new(project.path, _ => null);

		GDCLoadResult result = loader.Load("res://Characters/Player.gdc2");

		Assert.False(result.is_valid);
		Assert.Equal("LOAD003", result.diagnostic!.code);
	}

	[Fact]
	public void Load_CorruptBytecodeReturnsDiagnostic()
	{
		using TemporaryProject project = new();
		project.WriteSource("Characters/Player.gdc2");
		project.WriteBytecode("Characters/Player.gdcb", [1, 2, 3]);
		GDCDialogueLoader loader = new(project.path, _ => null);

		GDCLoadResult result = loader.Load("res://Characters/Player.gdc2");

		Assert.False(result.is_valid);
		Assert.Equal("LOAD004", result.diagnostic!.code);
	}

	[Fact]
	public void Load_DoesNotCacheFailures()
	{
		using TemporaryProject project = new();
		project.WriteSource("Characters/Player.gdc2");
		GDCDialogueLoader loader = new(project.path, _ => null);

		GDCLoadResult first = loader.Load("res://Characters/Player.gdc2");
		project.WriteBytecode("Characters/Player.gdcb", Compile("Player"));
		GDCLoadResult second = loader.Load("res://Characters/Player.gdc2");

		Assert.False(first.is_valid);
		Assert.True(second.is_valid);
	}

	[Fact]
	public void ClearCache_ForcesBytecodeToBeReadAgain()
	{
		using TemporaryProject project = new();
		project.WriteSourceAndBytecode("Characters/Player.gdc2", "Player");
		GDCDialogueLoader loader = new(project.path, _ => null);

		GDCBytecodeFile first = loader.Load("res://Characters/Player.gdc2").bytecodeFile!;
		project.WriteBytecode("Characters/Player.gdcb", Compile("Changed"));
		loader.ClearCache();
		GDCBytecodeFile second = loader.Load("res://Characters/Player.gdc2").bytecodeFile!;

		Assert.NotSame(first, second);
		Assert.Equal("Changed", second.characterName);
	}

	[Fact]
	public void Load_PathOutsideProjectReturnsDiagnostic()
	{
		using TemporaryProject project = new();
		GDCDialogueLoader loader = new(project.path, _ => null);

		GDCLoadResult result = loader.Load("res://../outside.gdc2");

		Assert.False(result.is_valid);
		Assert.Equal("LOAD005", result.diagnostic!.code);
	}

	[Fact]
	public void Load_PathWithoutSupportedSchemeReturnsDiagnostic()
	{
		using TemporaryProject project = new();
		GDCDialogueLoader loader = new(project.path, _ => null);

		GDCLoadResult result = loader.Load("Characters/Player.gdc2");

		Assert.False(result.is_valid);
		Assert.Equal("LOAD000", result.diagnostic!.code);
	}

	[Fact]
	public void Load_EmptyPathReturnsDiagnostic()
	{
		using TemporaryProject project = new();
		GDCDialogueLoader loader = new(project.path, _ => null);

		GDCLoadResult result = loader.Load(string.Empty);

		Assert.False(result.is_valid);
		Assert.Equal("LOAD000", result.diagnostic!.code);
	}

	[Fact]
	public void Load_UnsupportedExtensionReturnsDiagnostic()
	{
		using TemporaryProject project = new();
		GDCDialogueLoader loader = new(project.path, _ => null);

		GDCLoadResult result = loader.Load("res://Characters/Player.txt");

		Assert.False(result.is_valid);
		Assert.Equal("LOAD005", result.diagnostic!.code);
	}

	private static byte[] Compile(string characterName)
	{
		GDCCompilationResult result = new GDCCompiler().Compile(
			$"character {characterName}\ndialogue start:\n\tend\n");
		Assert.True(result.is_valid);
		return result.bytecode!;
	}

	private sealed class TemporaryProject : IDisposable
	{
		public string path { get; } = Path.Combine(
			Path.GetTempPath(),
			"GDCDialogueLoaderTests",
			Guid.NewGuid().ToString("N"));

		public TemporaryProject() => Directory.CreateDirectory(path);

		public void WriteSource(string relativePath)
		{
			string fullPath = Path.Combine(path, relativePath);
			Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
			File.WriteAllText(fullPath, "source");
		}

		public void WriteSourceAndBytecode(string relativePath, string characterName)
		{
			WriteSource(relativePath);
			WriteBytecode(Path.ChangeExtension(relativePath, ".gdcb"), Compile(characterName));
		}

		public void WriteBytecode(string relativePath, byte[] bytes)
		{
			string fullPath = Path.Combine(path, ".godot", "gdc", relativePath);
			Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
			File.WriteAllBytes(fullPath, bytes);
		}

		public void Dispose()
		{
			if (Directory.Exists(path))
				Directory.Delete(path, recursive: true);
		}
	}
}
