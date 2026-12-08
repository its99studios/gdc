using GDC.Core.Bytecode;
using Xunit;

namespace GDC.Core.Tests.Bytecode;

public class GDCBytecodeRobustnessTests
{
	[Fact]
	public void InstructionReader_RejectsTruncatedSayFlags()
	{
		Assert.Throws<EndOfStreamException>(() =>
			ReadInstructions([0x01, 0x00], [(GDCStringTable.DIALOGUE_TEXT, "Hello")]));
	}

	[Fact]
	public void InstructionReader_RejectsTruncatedSaySpeakerIndex()
	{
		Assert.Throws<EndOfStreamException>(() =>
			ReadInstructions([0x01, 0x00, 0x02, 0x80], [(GDCStringTable.DIALOGUE_TEXT, "Hello")]));
	}

	[Fact]
	public void InstructionReader_RejectsTruncatedSayAutoAdvanceDuration()
	{
		Assert.Throws<EndOfStreamException>(() =>
			ReadInstructions(
				[0x01, 0x00, 0x01, 0x00, 0x00],
				[(GDCStringTable.DIALOGUE_TEXT, "Hello")]));
	}

	[Fact]
	public void InstructionReader_RejectsTruncatedWaitUnit()
	{
		Assert.Throws<EndOfStreamException>(() => ReadInstructions([0x03], []));
	}

	[Fact]
	public void InstructionReader_RejectsTruncatedWaitSeconds()
	{
		Assert.Throws<EndOfStreamException>(() => ReadInstructions([0x03, 0x00, 0x00, 0x00], []));
	}

	[Fact]
	public void InstructionReader_RejectsTruncatedWaitFrames()
	{
		Assert.Throws<EndOfStreamException>(() => ReadInstructions([0x03, 0x01, 0x00, 0x00], []));
	}

	[Fact]
	public void InstructionReader_RejectsTruncatedChoiceOptionStringIndex()
	{
		Assert.Throws<EndOfStreamException>(() => ReadInstructions([0x04, 0x01, 0x80], []));
	}

	[Fact]
	public void InstructionReader_RejectsTruncatedChoiceInstructionCount()
	{
		Assert.Throws<EndOfStreamException>(() =>
			ReadInstructions([0x04, 0x01, 0x00], [(GDCStringTable.DIALOGUE_TEXT, "Option")]));
	}

	[Fact]
	public void InstructionReader_RejectsTruncatedNestedChoiceInstruction()
	{
		Assert.Throws<EndOfStreamException>(() =>
			ReadInstructions(
				[0x04, 0x01, 0x00, 0x01, 0x03],
				[(GDCStringTable.DIALOGUE_TEXT, "Option")]));
	}

	[Fact]
	public void InstructionReader_RejectsMissingEventStringIndex()
	{
		Assert.Throws<EndOfStreamException>(() => ReadInstructions([0x05, 0x80], []));
	}

	[Fact]
	public void InstructionReader_RejectsMissingSwitchStringIndex()
	{
		Assert.Throws<EndOfStreamException>(() => ReadInstructions([0x06, 0x80], []));
	}

	[Fact]
	public void InstructionReader_RejectsTruncatedExtendsParentIndex()
	{
		Assert.Throws<EndOfStreamException>(() => ReadInstructions([0x07, 0x01, 0x80], []));
	}

	[Fact]
	public void Bytecode_RoundTripsLargeMultiDialogueFileWithDeeplyNestedChoices()
	{
		List<GDCInstruction> manyInstructions = [];

		for (int i = 0; i < 100; i++)
			manyInstructions.Add(new GDCSayInstruction($"Dialogue line {i}"));

		manyInstructions.Add(new GDCEndInstruction());

		GDCBytecodeDialogue firstDialogue = new(manyInstructions);
		GDCBytecodeDialogue secondDialogue = new(
		[
			CreateNestedChoice(6),
			new GDCEventInstruction("finish_nested_choice"),
			new GDCEndInstruction()
		]);
		GDCBytecodeDialogue thirdDialogue = new(
		[
			new GDCSayInstruction("Shared line"),
			new GDCSayInstruction("Shared line"),
			new GDCEndInstruction()
		]);

		using MemoryStream stream = new();
		new GDCBytecodeWriter().Write(
			stream,
			"Alex",
			[firstDialogue, secondDialogue, thirdDialogue],
			GDCBytecodeVersion.CURRENT);
		stream.Position = 0;

		GDCBytecodeFile file = new GDCBytecodeReader().Read(stream);

		Assert.Equal(GDCBytecodeVersion.CURRENT, file.bytecodeVersion);
		Assert.Equal(3, file.dialogues.Count);
		Assert.Equal(101, file.dialogues[0].instructions.Count);
		Assert.Equal("Dialogue line 0", Assert.IsType<GDCSayInstruction>(file.dialogues[0].instructions[0]).text);
		Assert.Equal("Dialogue line 99", Assert.IsType<GDCSayInstruction>(file.dialogues[0].instructions[99]).text);
		AssertNestedChoiceDepth(
			Assert.IsType<GDCChoiceInstruction>(file.dialogues[1].instructions[0]),
			6);
		Assert.Equal(
			"finish_nested_choice",
			Assert.IsType<GDCEventInstruction>(file.dialogues[1].instructions[1]).identifier);
		Assert.Equal(
			"Shared line",
			Assert.IsType<GDCSayInstruction>(file.dialogues[2].instructions[0]).text);
		Assert.Equal(
			"Shared line",
			Assert.IsType<GDCSayInstruction>(file.dialogues[2].instructions[1]).text);
		Assert.All(
			file.dialogues,
			dialogue => Assert.IsType<GDCEndInstruction>(dialogue.instructions[^1]));
	}

	private static GDCChoiceInstruction CreateNestedChoice(int depth)
	{
		List<GDCInstruction> nestedInstructions = depth == 1
			? [new GDCSayInstruction("Deepest selection")]
			: [CreateNestedChoice(depth - 1)];

		return new GDCChoiceInstruction(
		[
			new GDCChoiceOption($"Choice depth {depth}", nestedInstructions)
		]);
	}

	private static void AssertNestedChoiceDepth(GDCChoiceInstruction choice, int expectedDepth)
	{
		for (int depth = expectedDepth; depth > 1; depth--)
		{
			GDCChoiceOption option = Assert.Single(choice.options);
			Assert.Equal($"Choice depth {depth}", option.text);
			choice = Assert.IsType<GDCChoiceInstruction>(Assert.Single(option.instructions));
		}

		GDCChoiceOption deepestOption = Assert.Single(choice.options);
		Assert.Equal("Choice depth 1", deepestOption.text);
		Assert.Equal(
			"Deepest selection",
			Assert.IsType<GDCSayInstruction>(Assert.Single(deepestOption.instructions)).text);
	}

	private static IReadOnlyList<GDCInstruction> ReadInstructions(
		byte[] instructionData,
		(byte stringType, string value)[] strings)
	{
		GDCStringTable stringTable = new();

		foreach ((byte stringType, string value) in strings)
			stringTable.Add(stringType, value);

		using MemoryStream stream = new(instructionData);
		using BinaryReader reader = new(stream);

		return new GDCInstructionReader().Read(
			reader,
			stringTable,
			(ulong)instructionData.Length);
	}
}
