using GDC.Mono.Bytecode;
using Xunit;

namespace GDC.Mono.Tests.Bytecode;

public class GDCBytecodeMetadataTests
{
	[Fact]
	public void Write_UsesUnsignedLeb128ForAllFields()
	{
		GDCBytecodeMetadata metadata = new(2, 300, 4);

		using MemoryStream stream = new();
		using BinaryWriter writer = new(stream);

		metadata.Write(writer);

		Assert.Equal(new byte[] { 0x02, 0xAC, 0x02, 0x04, 0x00 }, stream.ToArray());
	}

	[Theory]
	[InlineData(0UL, 0UL)]
	[InlineData(1UL, 127UL)]
	[InlineData(128UL, 16_384UL)]
	[InlineData(9_223_372_036_854_775_807UL, 9_223_372_036_854_775_807UL)]
	public void Write_ThenRead_ReturnsOriginalValues(ulong dialogueCount, ulong instructionDataLength)
	{
		GDCBytecodeMetadata metadata = new(dialogueCount, instructionDataLength, 2);

		using MemoryStream stream = new();
		using BinaryWriter writer = new(stream, System.Text.Encoding.UTF8, leaveOpen: true);
		using BinaryReader reader = new(stream, System.Text.Encoding.UTF8, leaveOpen: true);

		metadata.Write(writer);
		writer.Flush();
		stream.Position = 0;

		GDCBytecodeMetadata result = GDCBytecodeMetadata.Read(reader);

		Assert.Equal(dialogueCount, result.dialogueCount);
		Assert.Equal(instructionDataLength, result.instructionDataLength);
			Assert.Equal(2UL, result.characterNameStringIndex);
		Assert.Empty(result.parentCharacterStringIndices);
	}

	[Fact]
	public void Read_WhenMetadataIsIncomplete_ThrowsEndOfStreamException()
	{
		using MemoryStream stream = new([0x02]);
		using BinaryReader reader = new(stream);

		Assert.Throws<EndOfStreamException>(() => GDCBytecodeMetadata.Read(reader));
	}

	[Fact]
	public void Read_WhenParentCountIsLargeButPayloadIsShort_ThrowsEndOfStreamException()
	{
		using MemoryStream stream = new([0x00, 0x00, 0x00, 0xFF, 0xFF, 0xFF, 0xFF, 0x07]);
		using BinaryReader reader = new(stream);

		Assert.Throws<EndOfStreamException>(() => GDCBytecodeMetadata.Read(reader));
	}

	[Fact]
	public void Write_WhenWriterIsNull_ThrowsArgumentNullException()
	{
		GDCBytecodeMetadata metadata = new(1, 1, 0);

		Assert.Throws<ArgumentNullException>(() => metadata.Write(null!));
	}

	[Fact]
	public void Read_WhenReaderIsNull_ThrowsArgumentNullException()
	{
		Assert.Throws<ArgumentNullException>(() => GDCBytecodeMetadata.Read(null!));
	}
}
