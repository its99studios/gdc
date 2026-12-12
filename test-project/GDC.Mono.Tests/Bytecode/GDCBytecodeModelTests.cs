using GDC.Mono.Bytecode;
using Xunit;

namespace GDC.Mono.Tests.Bytecode;

public class GDCBytecodeModelTests
{
	[Fact]
	public void Dialogue_StoresInstructions()
	{
		List<GDCInstruction> instructions = [new GDCSayInstruction("Hello"), new GDCEndInstruction()];

		GDCBytecodeDialogue dialogue = new(instructions);

		Assert.Equal(instructions, dialogue.instructions);
	}

	[Fact]
	public void Dialogue_RejectsNullInstructions()
	{
		Assert.Throws<ArgumentNullException>(() => new GDCBytecodeDialogue(null!));
	}

	[Fact]
	public void Dialogue_RejectsNullInstructionEntries()
	{
		List<GDCInstruction> instructions = [new GDCEndInstruction(), null!];

		Assert.Throws<ArgumentException>(() => new GDCBytecodeDialogue(instructions));
	}

	[Fact]
	public void File_StoresVersionAndDialogues()
	{
		List<GDCBytecodeDialogue> dialogues = [new([new GDCEndInstruction()])];

		GDCBytecodeFile file = new(GDCBytecodeVersion.CURRENT, "Alex", dialogues);

		Assert.Equal(GDCBytecodeVersion.CURRENT, file.bytecodeVersion);
		Assert.Equal("Alex", file.characterName);
		Assert.Equal(dialogues, file.dialogues);
	}

	[Fact]
	public void File_RejectsNegativeBytecodeVersion()
	{
		Assert.Throws<ArgumentOutOfRangeException>(() =>
			new GDCBytecodeFile(-1, "Alex", []));
	}

	[Fact]
	public void File_RejectsNullDialogues()
	{
		Assert.Throws<ArgumentNullException>(() =>
			new GDCBytecodeFile(GDCBytecodeVersion.CURRENT, "Alex", null!));
	}

	[Fact]
	public void File_RejectsNullDialogueEntries()
	{
		List<GDCBytecodeDialogue> dialogues = [new([new GDCEndInstruction()]), null!];

		Assert.Throws<ArgumentException>(() =>
			new GDCBytecodeFile(GDCBytecodeVersion.CURRENT, "Alex", dialogues));
	}

	[Fact]
	public void ChoiceOption_RejectsNullText()
	{
		Assert.Throws<ArgumentNullException>(() => new GDCChoiceOption(null!));
	}
}
