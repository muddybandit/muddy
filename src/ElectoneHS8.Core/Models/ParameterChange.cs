namespace ElectoneHS8.Core.Models;

/// <summary>
/// Represents the data parsed from a parameter change SysEx message.
/// </summary>
public class ParameterChange
{
    public VoiceSectionId Section { get; init; }
    public byte ParameterAddress { get; init; }
    public byte Value { get; init; }
}
