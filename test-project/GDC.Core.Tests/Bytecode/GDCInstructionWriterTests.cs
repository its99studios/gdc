using GDC.Core.Bytecode;
using Xunit;

namespace GDC.Core.Tests.Bytecode;

public class GDCInstructionWriterTests
{
	[Fact]
	public void Write_EndInstruction_WritesEndOpcode()
	{
		using MemoryStream stream = new();
		using BinaryWriter binaryWriter = new(stream);
		GDCInstructionWriter instructionWriter = new();

		instructionWriter.Write(binaryWriter, new GDCEndInstruction());

		Assert.Equal([(byte)GDCOpcode.End], stream.ToArray());
	}

	[Fact]
	public void Write_UnsupportedInstruction_ThrowsNotSupportedException()
	{
		using MemoryStream stream = new();
		using BinaryWriter binaryWriter = new(stream);
		GDCInstructionWriter instructionWriter = new();

		Assert.Throws<NotSupportedException>(() =>
			instructionWriter.Write(binaryWriter, new UnsupportedInstruction()));

		Assert.Empty(stream.ToArray());
	}

	[Fact]
	public void Write_NullWriter_ThrowsArgumentNullException()
	{
		GDCInstructionWriter instructionWriter = new();

		Assert.Throws<ArgumentNullException>(() =>
			instructionWriter.Write(null!, new GDCEndInstruction()));
	}

	[Fact]
	public void Write_NullInstruction_ThrowsArgumentNullException()
	{
		using MemoryStream stream = new();
		using BinaryWriter binaryWriter = new(stream);
		GDCInstructionWriter instructionWriter = new();

		Assert.Throws<ArgumentNullException>(() =>
			instructionWriter.Write(binaryWriter, null!));
	}

	private sealed class UnsupportedInstruction : GDCInstruction
	{
	}
}
