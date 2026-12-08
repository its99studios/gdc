using GDC.Core.Bytecode;
using GDC.Core.Language;
using Xunit;

namespace GDC.Core.Tests.Language;

public sealed class GDCCompilerTests
{
	[Fact]
	public void Compile_ValidSource_ProducesReadableBytecode()
	{
		const string source = """
character Player
dialogue greeting:
	say "Hello!"
	autoadvance 1.5
	choice:
		"Continue":
			event continued
		"Leave":
			say "Goodbye."
	end
""";

		GDCCompilationResult result = new GDCCompiler().Compile(source);

		Assert.True(result.is_valid, string.Join(Environment.NewLine, result.diagnostics.Select(d => d.message)));
		Assert.NotNull(result.bytecode);

		using MemoryStream stream = new(result.bytecode);
		GDCBytecodeFile file = new GDCBytecodeReader().Read(stream);

		Assert.Equal("Player", file.characterName);
		GDCBytecodeDialogue dialogue = Assert.Single(file.dialogues);
		Assert.IsType<GDCSayInstruction>(dialogue.instructions[0]);
		GDCChoiceInstruction choice = Assert.IsType<GDCChoiceInstruction>(dialogue.instructions[1]);
		Assert.Equal(2, choice.options.Count);
		Assert.Equal("continued", Assert.IsType<GDCEventInstruction>(choice.options[0].instructions[0]).identifier);
		Assert.IsType<GDCEndInstruction>(dialogue.instructions[^1]);
	}

	[Fact]
	public void Compile_LexicalError_DoesNotProduceBytecode()
	{
		const string source = """
character Player
dialogue greeting:
	say "Hello" $
	end
""";

		GDCCompilationResult result = new GDCCompiler().Compile(source);

		Assert.False(result.is_valid);
		Assert.Null(result.bytecode);
		Assert.Contains(result.diagnostics, diagnostic =>
			diagnostic.stage == GDCCompilationStage.LEXING && diagnostic.code == "LEX003");
	}

	[Fact]
	public void Compile_SyntaxError_DoesNotProduceBytecode()
	{
		const string source = """
character Player
dialogue greeting:
	say "Hello"
""";

		GDCCompilationResult result = new GDCCompiler().Compile(source);

		Assert.False(result.is_valid);
		Assert.Null(result.bytecode);
		Assert.Contains(result.diagnostics, diagnostic =>
			diagnostic.stage == GDCCompilationStage.PARSING && diagnostic.code == "PAR004");
	}

	[Fact]
	public void Compile_SemanticError_DoesNotProduceBytecode()
	{
		const string source = """
character Player
dialogue greeting:
	extends missing_dialogue
	end
""";

		GDCCompilationResult result = new GDCCompiler().Compile(source);

		Assert.False(result.is_valid);
		Assert.Null(result.bytecode);
		Assert.Contains(result.diagnostics, diagnostic =>
			diagnostic.stage == GDCCompilationStage.SEMANTIC_ANALYSIS && diagnostic.code == "SEM004");
	}

	[Fact]
	public void Compile_NullSource_ThrowsArgumentNullException()
	{
		Assert.Throws<ArgumentNullException>(() => new GDCCompiler().Compile(null!));
	}
}
