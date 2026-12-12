using GDC.Mono.Bytecode;

namespace GDC.Mono.Runtime;

public sealed class GDCExecutionState
{
	public GDCBytecodeDialogue? currentDialogue { get; set; }
	public string currentSpeaker { get; set; } = string.Empty;
	public List<GDCExecutionFrame> executionStack { get; } = [];
	public List<GDCChoiceOption> availableChoices { get; set; } = [];
	public GDCExecutionStatus status { get; set; } = GDCExecutionStatus.Stopped;

	public bool isFinished => executionStack.Count == 0;

	public void PushFrame(GDCExecutionFrame frame)
	{
		ArgumentNullException.ThrowIfNull(frame);

		executionStack.Add(frame);
	}

	public GDCExecutionFrame? PopFrame()
	{
		if (executionStack.Count == 0)
			return null;

		int lastIndex = executionStack.Count - 1;
		GDCExecutionFrame frame = executionStack[lastIndex];
		executionStack.RemoveAt(lastIndex);

		return frame;
	}

	public GDCExecutionFrame? GetCurrentFrame()
	{
		if (executionStack.Count == 0)
			return null;

		return executionStack[^1];
	}
}
