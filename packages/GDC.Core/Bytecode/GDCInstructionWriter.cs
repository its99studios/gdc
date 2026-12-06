namespace GDC.Core.Bytecode;

public class GDCInstructionWriter
{
	public void Write(BinaryWriter writer, GDCInstruction instruction)
	{
		ArgumentNullException.ThrowIfNull(writer);
		ArgumentNullException.ThrowIfNull(instruction);

		switch (instruction)
		{
			case GDCEndInstruction:
				writer.Write((byte)GDCOpcode.End);
				break;

			default:
				throw new NotSupportedException(
					$"Instruction type '{instruction.GetType().Name}' is not supported.");
		}
	}
}
