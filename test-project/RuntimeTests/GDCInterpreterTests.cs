using GDC.Mono.Runtime;
using GdUnit4;
using static GdUnit4.Assertions;

namespace GDC.Mono.Godot.Tests;

[TestSuite]
public sealed class GDCInterpreterTests
{
    [TestCase]
    [RequireGodotRuntime]
    public void CanInstantiateInterpreterNode()
    {
        GDCInterpreter interpreter = new();

        AssertThat(interpreter).IsNotNull();

        interpreter.Free();
    }
}
