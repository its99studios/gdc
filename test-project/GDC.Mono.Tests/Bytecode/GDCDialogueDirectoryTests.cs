using GDC.Mono.Bytecode;
using Xunit;

namespace GDC.Mono.Tests.Bytecode;

public class GDCDialogueDirectoryTests
{
	[Fact]
	public void Add_AssignsSequentialIdsInDeclarationOrder()
	{
		GDCDialogueDirectory directory = new();

		GDCDialogueDirectory.GDCDialogueDirectoryEntry first = directory.Add(3, 0, 12);
		GDCDialogueDirectory.GDCDialogueDirectoryEntry second = directory.Add(4, 12, 25);

		Assert.Equal(0UL, first.dialogueId);
		Assert.Equal(3UL, first.dialogueIdentifierStringIndex);
		Assert.Equal(0UL, first.speakerOverrideStringIndexPlusOne);
		Assert.Equal(1UL, second.dialogueId);
		Assert.Equal(4UL, second.dialogueIdentifierStringIndex);
		Assert.Equal(2, directory.count);
	}

	[Fact]
	public void Entries_CannotBeModifiedThroughExposedInterface()
	{
		GDCDialogueDirectory directory = new();
		directory.Add(3, 0, 12);

		Assert.IsNotType<List<GDCDialogueDirectory.GDCDialogueDirectoryEntry>>(directory.entries);
		Assert.Throws<NotSupportedException>(() =>
			((IList<GDCDialogueDirectory.GDCDialogueDirectoryEntry>)directory.entries).Add(
				directory.entries[0]));
		Assert.Single(directory.entries);
	}

	[Fact]
	public void Write_UsesUnsignedLeb128ForEachEntryField()
	{
		GDCDialogueDirectory directory = new();
		directory.Add(0, 0, 12);
		directory.Add(0, 12, 300);

		using MemoryStream stream = new();
		using BinaryWriter writer = new(stream);

		directory.Write(writer);

		Assert.Equal(
			new byte[] { 0x00, 0x00, 0x00, 0x00, 0x0C, 0x01, 0x00, 0x00, 0x0C, 0xAC, 0x02 },
			stream.ToArray());
	}

	[Theory]
	[InlineData(0UL, 0UL, 0UL)]
	[InlineData(127UL, 128UL, 16_384UL)]
	[InlineData(9_223_372_036_854_775_807UL, 9_223_372_036_854_775_807UL, 9_223_372_036_854_775_807UL)]
	public void Write_ThenRead_ReturnsOriginalEntries(ulong firstOffset, ulong firstLength, ulong secondLength)
	{
		GDCDialogueDirectory directory = new();
		directory.Add(5, firstOffset, firstLength);
		directory.Add(6, 128, secondLength);

		using MemoryStream stream = new();
		using BinaryWriter writer = new(stream, System.Text.Encoding.UTF8, leaveOpen: true);
		using BinaryReader reader = new(stream, System.Text.Encoding.UTF8, leaveOpen: true);

		directory.Write(writer);
		writer.Flush();
		stream.Position = 0;

		GDCDialogueDirectory result = GDCDialogueDirectory.Read(reader, 2);

		Assert.Equal(2, result.count);
		Assert.Equal(0UL, result.entries[0].dialogueId);
		Assert.Equal(5UL, result.entries[0].dialogueIdentifierStringIndex);
		Assert.Equal(firstOffset, result.entries[0].instructionOffset);
		Assert.Equal(firstLength, result.entries[0].instructionLength);
		Assert.Equal(1UL, result.entries[1].dialogueId);
		Assert.Equal(6UL, result.entries[1].dialogueIdentifierStringIndex);
		Assert.Equal(128UL, result.entries[1].instructionOffset);
		Assert.Equal(secondLength, result.entries[1].instructionLength);
	}

	[Fact]
	public void Read_WhenIdsAreNotSequential_ThrowsInvalidDataException()
	{
		using MemoryStream stream = new([0x01, 0x00, 0x00, 0x00, 0x00]);
		using BinaryReader reader = new(stream);

		Assert.Throws<InvalidDataException>(() => GDCDialogueDirectory.Read(reader, 1));
	}

	[Fact]
	public void Read_WhenDirectoryIsIncomplete_ThrowsEndOfStreamException()
	{
		using MemoryStream stream = new([0x00, 0x00, 0x00]);
		using BinaryReader reader = new(stream);

		Assert.Throws<EndOfStreamException>(() => GDCDialogueDirectory.Read(reader, 1));
	}

	[Fact]
	public void Read_WhenDialogueCountExceedsSupportedSize_ThrowsInvalidDataException()
	{
		using MemoryStream stream = new();
		using BinaryReader reader = new(stream);

		Assert.Throws<InvalidDataException>(() => GDCDialogueDirectory.Read(reader, (ulong)int.MaxValue + 1));
	}

	[Fact]
	public void Write_WhenWriterIsNull_ThrowsArgumentNullException()
	{
		GDCDialogueDirectory directory = new();

		Assert.Throws<ArgumentNullException>(() => directory.Write(null!));
	}

	[Fact]
	public void Read_WhenReaderIsNull_ThrowsArgumentNullException()
	{
		Assert.Throws<ArgumentNullException>(() => GDCDialogueDirectory.Read(null!, 0));
	}
}
