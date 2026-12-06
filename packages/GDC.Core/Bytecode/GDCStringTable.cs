using System.Text;

namespace GDC.Core.Bytecode;

public class GDCStringTable
{
	public const byte DIALOGUE_TEXT = 0x00;
	public const byte CHARACTER_NAME = 0x01;
	public const byte EVENT_NAME = 0x02;
	public const byte DIALOGUE_IDENTIFIER = 0x03;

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
}
