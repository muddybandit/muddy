namespace ElectoneHS8.Core.Models;

/// <summary>
/// Represents a single FM voice patch.
/// The HS-8 uses a block of 77 bytes for Orchestra/Combi voices and 57 for others.
/// This class will encapsulate the raw byte data for a voice.
/// </summary>
public class FmVoice
{
    /// <summary>
    /// The raw byte data for the voice patch.
    /// </summary>
    public byte[] Data { get; private set; }

    /// <summary>
    /// Initializes a new instance of the <see cref="FmVoice"/> class with a specified size.
    /// </summary>
    /// <param name="size">The size of the voice data block (e.g., 77 or 57).</param>
    public FmVoice(int size)
    {
        if (size <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(size), "Voice data size must be positive.");
        }
        Data = new byte[size];
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="FmVoice"/> class from existing data.
    /// </summary>
    /// <param name="data">The voice data block.</param>
    public FmVoice(byte[] data)
    {
        Data = data ?? throw new ArgumentNullException(nameof(data));
    }
}
