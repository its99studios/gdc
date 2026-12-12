using GDC.Mono.Bytecode;
using GDC.Mono.Language;
using Xunit;

namespace GDC.Mono.Tests.Language;

public sealed class GDCCompilerTests
{
	[Fact]
	public void Compiler_ExposesSupportedLanguageVersion()
	{
		GDCCompiler compiler = new();

		Assert.Equal(GDCLanguageVersion.current, compiler.languageVersion);
	}

	[Fact]
	public void Compile_ValidSource_ProducesReadableBytecode()
	{
		const string source = """
extends BaseCharacter, SecondaryCharacter
character Player
dialogue greeting as Narrator:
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
		Assert.Equal(new[] { "BaseCharacter", "SecondaryCharacter" }, file.parents);
		GDCBytecodeDialogue dialogue = Assert.Single(file.dialogues);
		Assert.Equal("Narrator", dialogue.speakerOverride);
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
extends BaseCharacter
character Player
dialogue greeting:
	end
""";

		GDCCompilationResult result = new GDCCompiler().Compile(source);

		Assert.True(result.is_valid, string.Join(Environment.NewLine, result.diagnostics.Select(d => d.message)));
		Assert.NotNull(result.bytecode);

		using MemoryStream stream = new(result.bytecode);
		GDCBytecodeFile file = new GDCBytecodeReader().Read(stream);
		Assert.Equal(new[] { "BaseCharacter" }, file.parents);
		Assert.IsType<GDCEndInstruction>(Assert.Single(file.dialogues).instructions[^1]);
	}

	[Fact]
	public void Compile_AllInstructionKindsAndMultipleDialogues_RoundTrip()
	{
		const string source = """
extends BaseCharacter, SecondaryCharacter
character Player
dialogue base:
	end
dialogue secondary:
	end
dialogue start as Narrator:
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
		Assert.Equal(new[] { "BaseCharacter", "SecondaryCharacter" }, file.parents);
		Assert.Equal(4, file.dialogues.Count);
		Assert.Equal(new[] { "base", "secondary", "start", "ending" },
			file.dialogues.Select(dialogue => dialogue.identifier));

		GDCBytecodeDialogue start = file.dialogues[2];
		Assert.Equal("Narrator", start.speakerOverride);
		Assert.Equal("Narrator", Assert.IsType<GDCSetSpeakerInstruction>(start.instructions[0]).speaker);
		GDCSayInstruction say = Assert.IsType<GDCSayInstruction>(start.instructions[1]);
		Assert.Equal("Welcome.", say.text);
		Assert.Equal("Player", say.speaker_override);
		Assert.Equal(1.25f, Assert.IsType<GDCWaitInstruction>(start.instructions[2]).seconds);
		Assert.Equal(3u, Assert.IsType<GDCWaitInstruction>(start.instructions[3]).frames);

		GDCChoiceInstruction choice = Assert.IsType<GDCChoiceInstruction>(start.instructions[4]);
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
