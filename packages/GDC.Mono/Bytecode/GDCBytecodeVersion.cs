namespace GDC.Mono.Bytecode;

/// <summary>
/// Identifies the binary bytecode format independently of the GDC software and language versions.
/// The version advances once per GDC release.
/// </summary>
public static class GDCBytecodeVersion
{
	public const int V1 = 1;
	public const int CURRENT = V1;
}
