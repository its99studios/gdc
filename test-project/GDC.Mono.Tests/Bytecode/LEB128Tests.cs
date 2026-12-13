using GDC.Mono.Bytecode;
using Xunit;

namespace GDC.Mono.Tests.Bytecode;

public class LEB128Tests
{
	[Theory]
	[InlineData(0UL)]
	[InlineData(1UL)]
	[InlineData(127UL)]
	[InlineData(128UL)]
	[InlineData(300UL)]
	[InlineData(16_383UL)]
	[InlineData(16_384UL)]
	[InlineData(9_223_372_036_854_775_807UL)]
	public void WriteUnsigned_ThenReadUnsigned_ReturnsOriginalValue(ulong value)
	{
		using MemoryStream stream = new();
		using BinaryWriter writer = new(stream, System.Text.Encoding.UTF8, leaveOpen: true);
		using BinaryReader reader = new(stream, System.Text.Encoding.UTF8, leaveOpen: true);

		LEB128.WriteUnsigned(writer, value);
		writer.Flush();
		stream.Position = 0;

		ulong result = LEB128.ReadUnsigned(reader);

		Assert.Equal(value, result);
	}

	[Fact]
	public void WriteUnsigned_300_WritesExpectedBytes()
	{
		using MemoryStream stream = new();
		using BinaryWriter writer = new(stream);

		LEB128.WriteUnsigned(writer, 300);

		Assert.Equal(new byte[] { 0xAC, 0x02 }, stream.ToArray());
	}

	[Theory]
	[InlineData(0UL, 1)]
	[InlineData(127UL, 1)]
	[InlineData(128UL, 2)]
	[InlineData(16_383UL, 2)]
	[InlineData(16_384UL, 3)]
	public void WriteUnsigned_UsesExpectedNumberOfBytes(ulong value, int expectedLength)
	{
		using MemoryStream stream = new();
		using BinaryWriter writer = new(stream);

		LEB128.WriteUnsigned(writer, value);

		Assert.Equal(expectedLength, stream.Length);
	}

	[Fact]
	public void ReadUnsigned_WhenInputEndsEarly_ThrowsEndOfStreamException()
	{
		using MemoryStream stream = new([0x80]);
		using BinaryReader reader = new(stream);

		Assert.Throws<EndOfStreamException>(() => LEB128.ReadUnsigned(reader));
	}

	[Fact]
	public void ReadUnsigned_WhenValueExceedsSigned64_ThrowsInvalidDataException()
	{
		using MemoryStream stream = new(Enumerable.Repeat((byte)0xFF, 9).Append((byte)0x02).ToArray());
		using BinaryReader reader = new(stream);

		Assert.Throws<InvalidDataException>(() => LEB128.ReadUnsigned(reader));
	}

	[Fact]
	public void ReadUnsigned_WhenNineByteValueContinues_ThrowsInvalidDataException()
	{
		using MemoryStream stream = new(Enumerable.Repeat((byte)0xFF, 9).ToArray());
		using BinaryReader reader = new(stream);

		Assert.Throws<InvalidDataException>(() => LEB128.ReadUnsigned(reader));
	}

	[Fact]
	public void WriteUnsigned_WhenValueExceedsSigned64_ThrowsArgumentOutOfRangeException()
	{
		using MemoryStream stream = new();
		using BinaryWriter writer = new(stream);

		Assert.Throws<ArgumentOutOfRangeException>(() => LEB128.WriteUnsigned(writer, ulong.MaxValue));
	}

	[Theory]
	[InlineData(new byte[] { 0x80, 0x00 })]
	[InlineData(new byte[] { 0x81, 0x00 })]
	[InlineData(new byte[] { 0xFF, 0x00 })]
	public void ReadUnsigned_WhenEncodingIsNonCanonical_ThrowsInvalidDataException(byte[] bytes)
	{
		using MemoryStream stream = new(bytes);
		using BinaryReader reader = new(stream);

		Assert.Throws<InvalidDataException>(() => LEB128.ReadUnsigned(reader));
	}

	[Theory]
	[InlineData(new byte[] { 0x80 })]
	[InlineData(new byte[] { 0x80, 0x80 })]
	public void ReadUnsigned_WhenInputEndsBeforeNineBytes_ThrowsEndOfStreamException(byte[] bytes)
	{
		using MemoryStream stream = new(bytes);
		using BinaryReader reader = new(stream);

		Assert.Throws<EndOfStreamException>(() => LEB128.ReadUnsigned(reader));
	}

}
