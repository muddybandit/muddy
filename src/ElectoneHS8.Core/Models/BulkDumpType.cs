namespace ElectoneHS8.Core.Models;

/// <summary>
/// Defines the types of bulk data dumps that can be requested from the HS-8.
/// The values are based on the codes found in the MDR Emulator project.
/// </summary>
public enum BulkDumpType : byte
{
    /// <summary>
    /// Request all RAM data. Code 0x10.
    /// </summary>
    AllRam = 0x10,

    /// <summary>
    /// Request only the Registration Memory. Code 0x11.
    /// </summary>
    RegistrationMemory = 0x11,

    /// <summary>
    /// Request the Chord/Rhythm Sequence Programmer data. Code 0x12.
    /// </summary>
    CspRsp = 0x12,

    /// <summary>
    /// Request the Full Music Programmer data. Code 0x13.
    /// </summary>
    Fmp = 0x13
}
