using GDC.Mono.Bytecode;
using GDC.Mono.Runtime;
using Xunit;

namespace GDC.Mono.Tests.Runtime;

public sealed class GDCExecutionFrameTests
{
	[Fact]
	public void Constructor_StoresInstructions()
	{
		List<GDCInstruction> instructions = [new GDCSayInstruction("Hello"), new GDCEndInstruction()];

		GDCExecutionFrame frame = new(instructions);

		Assert.Equal(instructions, frame.instructions);
		Assert.Equal(0, frame.instructionIndex);
		Assert.False(frame.isFinished);
	}

	[Fact]
	public void GetNextInstruction_ReturnsInstructionsInOrder()
	{
		GDCInstruction first = new GDCSayInstruction("Hello");
		GDCInstruction second = new GDCEndInstruction();
		GDCExecutionFrame frame = new([first, second]);

		Assert.Same(first, frame.GetNextInstruction());
		Assert.Equal(1, frame.instructionIndex);
		Assert.False(frame.isFinished);

		Assert.Same(second, frame.GetNextInstruction());
		Assert.Equal(2, frame.instructionIndex);
		Assert.True(frame.isFinished);
	}

	[Fact]
	public void GetNextInstruction_AfterCompletion_ReturnsNull()
	{
		GDCExecutionFrame frame = new([new GDCEndInstruction()]);

		Assert.NotNull(frame.GetNextInstruction());
		Assert.Null(frame.GetNextInstruction());
		Assert.Equal(1, frame.instructionIndex);
		Assert.True(frame.isFinished);
	}

	[Fact]
	public void EmptyFrame_IsFinishedImmediately()
	{
		GDCExecutionFrame frame = new([]);

		Assert.True(frame.isFinished);
		Assert.Null(frame.GetNextInstruction());
		Assert.Equal(0, frame.instructionIndex);
	}

	[Fact]
	public void Constructor_RejectsNullInstructions()
	{
		Assert.Throws<ArgumentNullException>(() => new GDCExecutionFrame(null!));
	}

	[Fact]
	public void Constructor_RejectsNullInstructionEntries()
	{
		List<GDCInstruction> instructions = [new GDCEndInstruction(), null!];

		Assert.Throws<ArgumentException>(() => new GDCExecutionFrame(instructions));
	}

	[Fact]
	public void Constructor_CopiesInstructionSequence()
	{
		List<GDCInstruction> instructions = [new GDCEndInstruction()];
		GDCExecutionFrame frame = new(instructions);

		instructions.Add(new GDCEndInstruction());

		Assert.Single(frame.instructions);
	}
}
