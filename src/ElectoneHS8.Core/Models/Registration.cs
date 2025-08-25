namespace ElectoneHS8.Core.Models;

/// <summary>
/// Represents a full registration memory slot, containing all voice
/// settings and other panel parameters.
/// </summary>
public class Registration
{
    // These constants are based on the research from evilturtle.nl,
    // which mentions 77 bytes for orchestra/combi voices and 57 for others.
    private const int OrchestraVoiceSize = 77;
    private const int CombiVoiceSize = 77;
    private const int OtherVoiceSize = 57;

    public FmVoice Lead { get; set; } = new(OtherVoiceSize);
    public FmVoice UpperOrchestra { get; set; } = new(OrchestraVoiceSize);
    public FmVoice LowerOrchestra { get; set; } = new(OrchestraVoiceSize);
    public FmVoice UpperCombi { get; set; } = new(CombiVoiceSize);
    public FmVoice LowerCombi { get; set; } = new(CombiVoiceSize);
    public FmVoice Bass { get; set; } = new(OtherVoiceSize);
    public FmVoice Arpeggio { get; set; } = new(OtherVoiceSize);
    public FmVoice Percussive { get; set; } = new(OtherVoiceSize);

    // Placeholder for other global parameters
    public int ReverbLevel { get; set; }
    public int Tempo { get; set; }
    // etc.
}
