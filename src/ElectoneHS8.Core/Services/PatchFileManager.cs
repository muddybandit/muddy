using System.Threading.Tasks;
using ElectoneHS8.Core.Interfaces;
using ElectoneHS8.Core.Models;

namespace ElectoneHS8.Core.Services;

/// <summary>
/// A service to manage saving and loading registration patches to and from files.
/// </summary>
public class PatchFileManager
{
    private readonly ISysExManager _sysExManager;

    public PatchFileManager(ISysExManager sysExManager)
    {
        _sysExManager = sysExManager;
    }

    /// <summary>
    /// Saves a registration to a .syx file.
    /// </summary>
    /// <param name="registration">The registration object to save.</param>
    /// <param name="filePath">The path to the file.</param>
    public async Task SavePatchAsync(Registration registration, string filePath)
    {
        var sysexData = _sysExManager.BuildBulkRegistrationDump(registration);
        await File.WriteAllBytesAsync(filePath, sysexData);
    }

    /// <summary>
    /// Loads a registration from a .syx file.
    /// </summary>
    /// <param name="filePath">The path to the file.</param>
    /// <returns>The loaded registration object.</returns>
    public async Task<Registration> LoadPatchAsync(string filePath)
    {
        var sysexData = await File.ReadAllBytesAsync(filePath);
        if (_sysExManager.TryParseBulkRegistrationDump(sysexData, out var registration) && registration != null)
        {
            return registration;
        }

        throw new InvalidDataException("The specified file is not a valid HS-8 patch file.");
    }
}
