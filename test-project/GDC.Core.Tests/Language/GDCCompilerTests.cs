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
		Assert.Equal("greeting", dialogue.identifier);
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
	public void Compile_ParentCharacterReference_DoesNotRequireProjectContext()
	{
		const string source = """
character Player
dialogue greeting:
	extends BaseCharacter
	end
""";

		GDCCompilationResult result = new GDCCompiler().Compile(source);

		Assert.True(result.is_valid, string.Join(Environment.NewLine, result.diagnostics.Select(d => d.message)));
		Assert.NotNull(result.bytecode);

		using MemoryStream stream = new(result.bytecode);
		GDCBytecodeFile file = new GDCBytecodeReader().Read(stream);
		GDCExtendsInstruction extends = Assert.IsType<GDCExtendsInstruction>(Assert.Single(file.dialogues).instructions[0]);
		Assert.Equal(new[] { "BaseCharacter" }, extends.parents);
	}

	[Fact]
	public void Compile_AllInstructionKindsAndMultipleDialogues_RoundTrip()
	{
		const string source = """
character Player
dialogue base:
	end
dialogue secondary:
	end
dialogue start:
	extends BaseCharacter, SecondaryCharacter
	speaker Narrator
	speaker Player say "Welcome."
	wait 1.25
	wait 3f
	choice:
		"Continue":
			event continued
		"Finish":
			switch ending
	end
dialogue ending:
	say "The end."
	end
""";

		GDCCompilationResult result = new GDCCompiler().Compile(source);

		Assert.True(result.is_valid, string.Join(Environment.NewLine, result.diagnostics.Select(d => d.message)));
		Assert.NotNull(result.bytecode);

		using MemoryStream stream = new(result.bytecode);
		GDCBytecodeFile file = new GDCBytecodeReader().Read(stream);

		Assert.Equal("Player", file.characterName);
		Assert.Equal(4, file.dialogues.Count);
		Assert.Equal(new[] { "base", "secondary", "start", "ending" },
			file.dialogues.Select(dialogue => dialogue.identifier));

		GDCBytecodeDialogue start = file.dialogues[2];
		Assert.Equal(new[] { "BaseCharacter", "SecondaryCharacter" },
			Assert.IsType<GDCExtendsInstruction>(start.instructions[0]).parents);
		Assert.Equal("Narrator", Assert.IsType<GDCSetSpeakerInstruction>(start.instructions[1]).speaker);
		GDCSayInstruction say = Assert.IsType<GDCSayInstruction>(start.instructions[2]);
		Assert.Equal("Welcome.", say.text);
		Assert.Equal("Player", say.speaker_override);
		Assert.Equal(1.25f, Assert.IsType<GDCWaitInstruction>(start.instructions[3]).seconds);
		Assert.Equal(3u, Assert.IsType<GDCWaitInstruction>(start.instructions[4]).frames);

		GDCChoiceInstruction choice = Assert.IsType<GDCChoiceInstruction>(start.instructions[5]);
		Assert.IsType<GDCEventInstruction>(choice.options[0].instructions[0]);
		Assert.IsType<GDCSwitchInstruction>(choice.options[1].instructions[0]);
		Assert.IsType<GDCEndInstruction>(start.instructions[^1]);
		Assert.IsType<GDCSayInstruction>(file.dialogues[3].instructions[0]);
	}

	[Fact]
	public void Compile_NullSource_ThrowsArgumentNullException()
	{
		Assert.Throws<ArgumentNullException>(() => new GDCCompiler().Compile(null!));
	}
}
