using System.Text;

namespace GDC.Mono.Bytecode;

public class GDCStringTable
{
	public const byte DIALOGUE_TEXT = 0x00;
	public const byte CHARACTER_NAME = 0x01;
	public const byte EVENT_NAME = 0x02;
	public const byte DIALOGUE_IDENTIFIER = 0x03;
	public const byte GENERAL_STRING = 0x04;

	private static readonly UTF8Encoding _strictUtf8 = new(false, true);

	private readonly List<byte[]> _stringData = [];
	private readonly List<byte> _stringTypes = [];
	private readonly Dictionary<(byte stringType, string value), ulong> _indices = new();

	public int count => _stringData.Count;

	public ulong Add(byte stringType, string value)
	{
		ArgumentNullException.ThrowIfNull(value);

		(byte stringType, string value) key = (stringType, value);

		if (_indices.TryGetValue(key, out ulong existingIndex))
			return existingIndex;

		ulong index = (ulong)_stringData.Count;

		_stringTypes.Add(stringType);
		_stringData.Add(Encoding.UTF8.GetBytes(value));
		_indices.Add(key, index);

		return index;
	}

	public string Get(ulong index)
	{
		if (index >= (ulong)_stringData.Count)
			throw new ArgumentOutOfRangeException(nameof(index));

		return _strictUtf8.GetString(_stringData[(int)index]);
	}

	public byte GetStringType(ulong index)
	{
		if (index >= (ulong)_stringTypes.Count)
			throw new ArgumentOutOfRangeException(nameof(index));

		return _stringTypes[(int)index];
	}

	public void Write(BinaryWriter writer)
	{
		ArgumentNullException.ThrowIfNull(writer);

		LEB128.WriteUnsigned(writer, (ulong)count);

		for (int i = 0; i < count; i++)
		{
			byte[] data = _stringData[i];

			writer.Write(_stringTypes[i]);
			LEB128.WriteUnsigned(writer, (ulong)data.Length);
			writer.Write(data);
		}
	}

	public static GDCStringTable Read(BinaryReader reader)
	{
		ArgumentNullException.ThrowIfNull(reader);

		ulong stringCount = LEB128.ReadUnsigned(reader);

		if (stringCount > int.MaxValue)
			throw new InvalidDataException("The string count exceeds the supported table size.");

		GDCStringTable stringTable = new();

		for (ulong i = 0; i < stringCount; i++)
		{
			byte stringType = reader.ReadByte();

			if (stringType > GENERAL_STRING)
				throw new InvalidDataException($"Unknown string type: 0x{stringType:X2}.");

			ulong byteLength = LEB128.ReadUnsigned(reader);

			if (byteLength > int.MaxValue)
				throw new InvalidDataException("A string exceeds the supported byte length.");

			byte[] data = reader.ReadBytes((int)byteLength);

			if ((ulong)data.Length != byteLength)
				throw new EndOfStreamException("The string table contains an incomplete string.");

			string value;

			try
			{
				value = _strictUtf8.GetString(data);
			}
			catch (DecoderFallbackException exception)
			{
				throw new InvalidDataException("The string table contains invalid UTF-8 data.", exception);
			}

			ulong index = stringTable.Add(stringType, value);

			if (index != i)
				throw new InvalidDataException("The string table contains duplicate entries.");
		}

		return stringTable;
	}
}
