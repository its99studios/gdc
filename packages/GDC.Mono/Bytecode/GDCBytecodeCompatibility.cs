namespace GDC.Core.Bytecode;

/// <summary>
/// Defines which bytecode format the current GDC language version supports.
/// </summary>
public static class GDCBytecodeCompatibility
{
	public static bool IsSupported(int bytecodeVersion)
	{
		return bytecodeVersion == GDCBytecodeVersion.CURRENT;
	}

	public static void Validate(int bytecodeVersion)
	{
		if (!IsSupported(bytecodeVersion))
		{
			throw new InvalidDataException(
				$"Bytecode version {bytecodeVersion} is not supported. The current supported version is {GDCBytecodeVersion.CURRENT}.");
		}
	}
}
