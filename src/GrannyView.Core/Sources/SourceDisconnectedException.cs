namespace GrannyView.Core.Sources;

/// <summary>The card or camera went away (unplugged) while it was being read.</summary>
public sealed class SourceDisconnectedException : Exception
{
    public SourceDisconnectedException(string message, Exception? inner = null) : base(message, inner) { }
}
