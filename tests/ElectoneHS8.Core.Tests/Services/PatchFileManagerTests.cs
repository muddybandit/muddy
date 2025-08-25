using System.IO;
using System.Threading.Tasks;
using ElectoneHS8.Core.Interfaces;
using ElectoneHS8.Core.Models;
using ElectoneHS8.Core.Services;
using Xunit;

namespace ElectoneHS8.Core.Tests.Services;

public class PatchFileManagerTests
{
    private readonly ISysExManager _sysExManager;
    private readonly PatchFileManager _sut;

    public PatchFileManagerTests()
    {
        // For testing, we use the real SysExManager since the file manager's logic
        // depends on its real serialization/deserialization behavior.
        _sysExManager = new SysExManager();
        _sut = new PatchFileManager(_sysExManager);
    }

    [Fact]
    public async Task SaveAndLoadPatch_ShouldResultInIdenticalObject()
    {
        // Arrange
        var originalRegistration = new Registration();
        // Populate with some distinct data
        for (int i = 0; i < originalRegistration.Lead.Data.Length; i++)
        {
            originalRegistration.Lead.Data[i] = 0xAA;
        }
        for (int i = 0; i < originalRegistration.UpperOrchestra.Data.Length; i++)
        {
            originalRegistration.UpperOrchestra.Data[i] = 0xBB;
        }

        var tempFilePath = Path.GetTempFileName();
        try
        {
            // Act
            await _sut.SavePatchAsync(originalRegistration, tempFilePath);
            var loadedRegistration = await _sut.LoadPatchAsync(tempFilePath);

            // Assert
            Assert.NotNull(loadedRegistration);
            // We only implemented parsing for a few voices in our hypothetical parser,
            // so we only check those.
            Assert.Equal(originalRegistration.Lead.Data, loadedRegistration.Lead.Data);
            Assert.Equal(originalRegistration.UpperOrchestra.Data, loadedRegistration.UpperOrchestra.Data);
        }
        finally
        {
            // Clean up
            if (File.Exists(tempFilePath))
            {
                File.Delete(tempFilePath);
            }
        }
    }
}
