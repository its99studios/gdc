using GDC.Mono.Bytecode;
using Xunit;

namespace GDC.Mono.Tests.Bytecode;

public class GDCStringTableTests
{
	[Fact]
	public void Add_WhenEntryIsNew_ReturnsNextIndex()
	{
		GDCStringTable stringTable = new();

		Assert.Equal(0UL, stringTable.Add(0x00, "Hello"));
		Assert.Equal(1UL, stringTable.Add(0x01, "Player"));
		Assert.Equal(2, stringTable.count);
	}

	[Fact]
	public void Add_WhenEntryAlreadyExists_ReturnsExistingIndex()
	{
		GDCStringTable stringTable = new();

		ulong firstIndex = stringTable.Add(0x00, "Hello");
		ulong secondIndex = stringTable.Add(0x00, "Hello");

		Assert.Equal(firstIndex, secondIndex);
		Assert.Equal(1, stringTable.count);
	}

	[Fact]
	public void Add_WhenStringTypeDiffers_CreatesSeparateEntries()
	{
		GDCStringTable stringTable = new();

		ulong firstIndex = stringTable.Add(0x00, "Alex");
		ulong secondIndex = stringTable.Add(0x01, "Alex");

		Assert.NotEqual(firstIndex, secondIndex);
		Assert.Equal(2, stringTable.count);
	}

	[Fact]
	public void Write_UsesExpectedTypedUtf8Format()
	{
		GDCStringTable stringTable = new();
		stringTable.Add(0x00, "A");
		stringTable.Add(0x01, "é");

		using MemoryStream stream = new();
		using BinaryWriter writer = new(stream);

		stringTable.Write(writer);

		Assert.Equal(
			new byte[] { 0x02, 0x00, 0x01, 0x41, 0x01, 0x02, 0xC3, 0xA9 },
			stream.ToArray());
	}

	[Fact]
	public void Write_WhenStringIsEmpty_WritesZeroByteLength()
	{
		GDCStringTable stringTable = new();
		stringTable.Add(0x04, "");

		using MemoryStream stream = new();
		using BinaryWriter writer = new(stream);

		stringTable.Write(writer);

		Assert.Equal(new byte[] { 0x01, 0x04, 0x00 }, stream.ToArray());
	}

	[Fact]
	public void Add_WhenValueIsNull_ThrowsArgumentNullException()
	{
		GDCStringTable stringTable = new();

		Assert.Throws<ArgumentNullException>(() => stringTable.Add(0x00, null!));
	}

	[Fact]
	public void Read_RestoresStringValuesTypesAndIndices()
	{
		byte[] data = [0x02, 0x00, 0x01, 0x41, 0x01, 0x02, 0xC3, 0xA9];
		using MemoryStream stream = new(data);
		using BinaryReader reader = new(stream);

		GDCStringTable stringTable = GDCStringTable.Read(reader);

		Assert.Equal(2, stringTable.count);
		Assert.Equal("A", stringTable.Get(0));
		Assert.Equal(GDCStringTable.DIALOGUE_TEXT, stringTable.GetStringType(0));
		Assert.Equal("é", stringTable.Get(1));
		Assert.Equal(GDCStringTable.CHARACTER_NAME, stringTable.GetStringType(1));
	}

	[Fact]
	public void Read_RejectsUnknownStringType()
	{
		using MemoryStream stream = new([0x01, 0x05, 0x00]);
		using BinaryReader reader = new(stream);

		Assert.Throws<InvalidDataException>(() => GDCStringTable.Read(reader));
	}

	[Fact]
	public void Read_RejectsDuplicateEntries()
	{
		using MemoryStream stream = new([0x02, 0x00, 0x01, 0x41, 0x00, 0x01, 0x41]);
		using BinaryReader reader = new(stream);

		Assert.Throws<InvalidDataException>(() => GDCStringTable.Read(reader));
	}

	[Fact]
	public void Read_RejectsIncompleteStringData()
	{
		using MemoryStream stream = new([0x01, 0x00, 0x02, 0x41]);
		using BinaryReader reader = new(stream);

		Assert.Throws<EndOfStreamException>(() => GDCStringTable.Read(reader));
	}

	[Fact]
	public void Read_RejectsStringCountBeyondSupportedSize()
	{
		using MemoryStream stream = new([0xFF, 0xFF, 0xFF, 0xFF, 0x0F]);
		using BinaryReader reader = new(stream);
		Assert.Throws<InvalidDataException>(() => GDCStringTable.Read(reader));
	}

	[Fact]
	public void Read_RejectsStringLengthBeyondSupportedSize()
	{
		using MemoryStream stream = new([0x01, 0x00, 0xFF, 0xFF, 0xFF, 0xFF, 0x0F]);
		using BinaryReader reader = new(stream);
		Assert.Throws<InvalidDataException>(() => GDCStringTable.Read(reader));
	}

	[Fact]
	public void Read_WhenReaderIsNull_ThrowsArgumentNullException()
	{
		Assert.Throws<ArgumentNullException>(() => GDCStringTable.Read(null!));
	}

	[Fact]
	public void Write_WhenWriterIsNull_ThrowsArgumentNullException()
	{
		Assert.Throws<ArgumentNullException>(() => new GDCStringTable().Write(null!));
	}

	[Fact]
	public void Read_RejectsInvalidUtf8()
	{
		using MemoryStream stream = new([0x01, 0x00, 0x01, 0xFF]);
		using BinaryReader reader = new(stream);

		Assert.Throws<InvalidDataException>(() => GDCStringTable.Read(reader));
	}
}
