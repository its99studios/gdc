using GDC.Mono.Bytecode;

namespace GDC.Mono.Runtime;

public sealed class GDCExecutionFrame
{
	public IReadOnlyList<GDCInstruction> instructions { get; }
	public int instructionIndex { get; private set; }

	public bool isFinished => instructionIndex >= instructions.Count;

	public GDCExecutionFrame(IEnumerable<GDCInstruction> instructions)
	{
		ArgumentNullException.ThrowIfNull(instructions);

		List<GDCInstruction> instructionList = instructions.ToList();

		if (instructionList.Any(instruction => instruction is null))
			throw new ArgumentException("Frame instructions cannot contain null entries.", nameof(instructions));

		this.instructions = Array.AsReadOnly(instructionList.ToArray());
	}

	public GDCInstruction? GetNextInstruction()
	{
		if (isFinished)
			return null;

		GDCInstruction instruction = instructions[instructionIndex];
		instructionIndex++;

		return instruction;
	}
}
