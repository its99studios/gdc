using GDC.Core.Bytecode;
using Xunit;

namespace GDC.Core.Tests.Bytecode;

public class GDCBytecodeHeaderTests
{
	[Fact]
	public void Write_UsesSixteenByteLittleEndianHeader()
	{
		GDCBytecodeHeader header = new(GDCBytecodeVersion.CURRENT, 0x0102030405060708);
		using MemoryStream stream = new();
		using BinaryWriter writer = new(stream);

		header.Write(writer);

		Assert.Equal(
			new byte[]
			{
				0x47, 0x44, 0x43, 0x42,
				0x04, 0x00, 0x00, 0x00,
				0x08, 0x07, 0x06, 0x05, 0x04, 0x03, 0x02, 0x01
			},
			stream.ToArray());
	}

	[Fact]
	public void Read_RestoresVersionAndPayloadLength()
	{
		using MemoryStream stream = new();
		using (BinaryWriter writer = new(stream, System.Text.Encoding.UTF8, leaveOpen: true))
			new GDCBytecodeHeader(GDCBytecodeVersion.CURRENT, 123456).Write(writer);
		stream.Position = 0;
		using BinaryReader reader = new(stream);

		GDCBytecodeHeader header = GDCBytecodeHeader.Read(reader);

		Assert.Equal(GDCBytecodeVersion.CURRENT, header.bytecodeVersion);
		Assert.Equal(123456, header.payloadLength);
		Assert.Equal(16, stream.Position);
	}

	[Fact]
	public void Read_RejectsIncompleteSignature()
	{
		using MemoryStream stream = new([0x47, 0x44, 0x43]);
		using BinaryReader reader = new(stream);
		Assert.Throws<EndOfStreamException>(() => GDCBytecodeHeader.Read(reader));
	}

	[Fact]
	public void Read_RejectsNegativeVersion()
	{
		using MemoryStream stream = CreateHeaderBytes(-1, 0);
		using BinaryReader reader = new(stream);
		Assert.Throws<InvalidDataException>(() => GDCBytecodeHeader.Read(reader));
	}

	[Fact]
	public void Read_RejectsNegativePayloadLength()
	{
		using MemoryStream stream = CreateHeaderBytes(GDCBytecodeVersion.CURRENT, -1);
		using BinaryReader reader = new(stream);
		Assert.Throws<InvalidDataException>(() => GDCBytecodeHeader.Read(reader));
	}

	[Fact]
	public void Constructor_RejectsNegativeVersion()
	{
		Assert.Throws<ArgumentOutOfRangeException>(() => new GDCBytecodeHeader(-1, 0));
	}

	[Fact]
	public void Constructor_RejectsNegativePayloadLength()
	{
		Assert.Throws<ArgumentOutOfRangeException>(() => new GDCBytecodeHeader(GDCBytecodeVersion.CURRENT, -1));
	}

	[Fact]
	public void Write_WhenWriterIsNull_ThrowsArgumentNullException()
	{
		Assert.Throws<ArgumentNullException>(() => new GDCBytecodeHeader(GDCBytecodeVersion.CURRENT, 0).Write(null!));
	}

	[Fact]
	public void Read_WhenReaderIsNull_ThrowsArgumentNullException()
	{
		Assert.Throws<ArgumentNullException>(() => GDCBytecodeHeader.Read(null!));
	}

	private static MemoryStream CreateHeaderBytes(int version, long payloadLength)
	{
		MemoryStream stream = new();
		using BinaryWriter writer = new(stream, System.Text.Encoding.UTF8, leaveOpen: true);
		writer.Write(System.Text.Encoding.ASCII.GetBytes(GDCBytecodeHeader.MAGIC_SIGNATURE));
		writer.Write(version);
		writer.Write(payloadLength);
		stream.Position = 0;
		return stream;
	}
}
