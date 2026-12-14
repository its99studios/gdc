using GDC.Mono.Bytecode;
using GDC.Mono.Runtime;
using Xunit;

namespace GDC.Mono.Tests.Runtime;

public sealed class GDCExecutionStateTests
{
	[Fact]
	public void Constructor_InitializesDefaultState()
	{
		GDCExecutionState state = new();

		Assert.Null(state.currentDialogue);
		Assert.Equal(string.Empty, state.currentSpeaker);
		Assert.Empty(state.executionStack);
		Assert.Empty(state.availableChoices);
		Assert.Equal(GDCExecutionStatus.Stopped, state.status);
		Assert.True(state.isFinished);
	}

	[Fact]
	public void PushFrame_AddsFrameToExecutionStack()
	{
		GDCExecutionState state = new();
		GDCExecutionFrame frame = new([new GDCEndInstruction()]);

		state.PushFrame(frame);

		Assert.Single(state.executionStack);
		Assert.Same(frame, state.GetCurrentFrame());
		Assert.False(state.isFinished);
	}

	[Fact]
	public void PushFrame_RejectsNullFrame()
	{
		GDCExecutionState state = new();

		Assert.Throws<ArgumentNullException>(() => state.PushFrame(null!));
	}

	[Fact]
	public void PopFrame_RemovesAndReturnsCurrentFrame()
	{
		GDCExecutionState state = new();
		GDCExecutionFrame first = new([new GDCEndInstruction()]);
		GDCExecutionFrame second = new([new GDCSayInstruction("Hello")]);

		state.PushFrame(first);
		state.PushFrame(second);

		Assert.Same(second, state.PopFrame());
		Assert.Same(first, state.GetCurrentFrame());
		Assert.Single(state.executionStack);
	}

	[Fact]
	public void PopFrame_WhenStackIsEmpty_ReturnsNull()
	{
		GDCExecutionState state = new();

		Assert.Null(state.PopFrame());
		Assert.True(state.isFinished);
	}

	[Fact]
	public void GetCurrentFrame_WhenStackIsEmpty_ReturnsNull()
	{
		GDCExecutionState state = new();

		Assert.Null(state.GetCurrentFrame());
	}

	[Fact]
	public void IsFinished_ReflectsWhetherExecutionStackIsEmpty()
	{
		GDCExecutionState state = new();
		GDCExecutionFrame frame = new([new GDCEndInstruction()]);

		Assert.True(state.isFinished);

		state.PushFrame(frame);
		Assert.False(state.isFinished);

		state.PopFrame();
		Assert.True(state.isFinished);
	}
}
