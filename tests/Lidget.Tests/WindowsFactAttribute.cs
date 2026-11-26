namespace Lidget.Tests;

/// <summary>A fact that runs only on Windows. Other systems skip it and report the reason.</summary>
public sealed class WindowsFactAttribute : FactAttribute
{
    public WindowsFactAttribute(string reason)
    {
        if (!OperatingSystem.IsWindows())
        {
            Skip = reason;
        }
    }
}
