namespace ElectoneHS8.Core.Models;

/// <summary>
/// Represents the specific voice section ID used in SysEx messages to target a voice block.
/// Based on research from https://www.evilturtle.nl/projects/hs-expander
/// </summary>
public enum VoiceSectionId : byte
{
    Lead = 0x00,
    UpperOrchestra = 0x08,
    LowerOrchestra = 0x10,
    UpperCombi = 0x18,
    LowerCombi = 0x20,
    Bass = 0x28,
    Arpeggio = 0x30,
    Percussive = 0x38
}
