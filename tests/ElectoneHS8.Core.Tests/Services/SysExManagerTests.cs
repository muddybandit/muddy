using ElectoneHS8.Core.Models;
using ElectoneHS8.Core.Services;
using Xunit;

namespace ElectoneHS8.Core.Tests.Services;

public class SysExManagerTests
{
    private readonly SysExManager _sut; // System Under Test

    public SysExManagerTests()
    {
        _sut = new SysExManager();
    }

    [Theory]
    [InlineData(new byte[] { 0x01, 0x02, 0x03 }, 0x06)] // Sum = 6, 6 & 0x7F = 6
    [InlineData(new byte[] { 0x40, 0x40 }, 0x00)]      // Sum = 128 (0x80), 128 & 0x7F = 0
    [InlineData(new byte[] { 0x41, 0x42 }, 0x03)]      // Sum = 131 (0x83), 131 & 0x7F = 3
    [InlineData(new byte[] { 0x7F, 0x01 }, 0x00)]      // Sum = 128 (0x80), 128 & 0x7F = 0
    [InlineData(new byte[] { }, 0x00)]                 // Empty array, sum = 0
    public void CalculateChecksum_ShouldReturnCorrectChecksum(byte[] data, byte expectedChecksum)
    {
        // Act
        var actualChecksum = _sut.CalculateChecksum(data);

        // Assert
        Assert.Equal(expectedChecksum, actualChecksum);
    }

    [Theory]
    [InlineData(42, new byte[] { 42 })] // Values <= 63 are not converted
    [InlineData(127, new byte[] { 127, 65 })] // 01111111 -> [01111111, 01000001]
    [InlineData(192, new byte[] { 64, 67 })]  // 11000000 -> [01000000, 01000011]
    [InlineData(255, new byte[] { 127, 67 })] // 11111111 -> [01111111, 01000011]
    [InlineData(63, new byte[] { 63 })] // Boundary case, should not convert
    [InlineData(64, new byte[] { 64, 65 })]   // Boundary case, should convert
    public void ConvertTo7Bit_ShouldReturnCorrectByteArray(byte value, byte[] expected)
    {
        // Act
        var actual = _sut.ConvertTo7Bit(value);

        // Assert
        Assert.Equal(expected, actual);
    }

    [Fact]
    public void BuildParameterChangeMessage_ShouldConstructCorrectMessages()
    {
        // Arrange
        var section = VoiceSectionId.Lead; // 0x00
        byte parameterAddress = 0x05; // Example parameter address
        byte value = 192; // Example value > 63, requires 2-byte conversion -> [64, 67]

        var expectedAddressMessage = new byte[]
        {
            0xF0, 0x43, 0x70, 0x70, 0x02, 0x00, 0x00, 0x05, 0x00, 0x02, 0x00, 0xF7
        };

        // Data payload: 0x00 (prefix) + 64 (from conversion) + 67 (from conversion) = 131
        // Checksum: 131 & 0x7F = 3
        var expectedDataMessage = new byte[]
        {
            0xF0, 0x43, 0x70, 0x72, 0x00, 64, 67, 3, 0xF7
        };

        // Act
        var actualMessages = _sut.BuildParameterChangeMessage(section, parameterAddress, value);

        // Assert
        Assert.Equal(2, actualMessages.Count);
        Assert.Equal(expectedAddressMessage, actualMessages[0]);
        Assert.Equal(expectedDataMessage, actualMessages[1]);
    }

    [Theory]
    [InlineData(new byte[] { 42 }, 42)]
    [InlineData(new byte[] { 127, 65 }, 127)]
    [InlineData(new byte[] { 64, 67 }, 192)]
    [InlineData(new byte[] { 127, 67 }, 255)]
    [InlineData(new byte[] { 63 }, 63)]
    [InlineData(new byte[] { 64, 65 }, 64)]
    public void ConvertFrom7Bit_ShouldReturnCorrectByte(byte[] data, byte expected)
    {
        // Act
        var actual = _sut.ConvertFrom7Bit(data);

        // Assert
        Assert.Equal(expected, actual);
    }

    [Fact]
    public void TryParseParameterChange_WithValidMessage_ShouldSucceedAndReturnCorrectData()
    {
        // Arrange: Create a valid message using the builder we already tested.
        var section = VoiceSectionId.Lead;
        byte parameterAddress = 0x05;
        byte value = 192;
        var messages = _sut.BuildParameterChangeMessage(section, parameterAddress, value);

        // Act
        var success = _sut.TryParseParameterChange(messages, out var result);

        // Assert
        Assert.True(success);
        Assert.NotNull(result);
        Assert.Equal(section, result.Section);
        Assert.Equal(parameterAddress, result.ParameterAddress);
        Assert.Equal(value, result.Value);
    }

    [Theory]
    [MemberData(nameof(GetInvalidMessages))]
    public void TryParseParameterChange_WithInvalidMessages_ShouldFail(List<byte[]> messages)
    {
        // Act
        var success = _sut.TryParseParameterChange(messages, out var result);

        // Assert
        Assert.False(success);
        Assert.Null(result);
    }

    public static IEnumerable<object[]> GetInvalidMessages()
    {
        var validAddressMessage = new byte[] { 0xF0, 0x43, 0x70, 0x70, 0x02, 0x00, 0x00, 0x05, 0x00, 0x02, 0x00, 0xF7 };
        var validDataMessage = new byte[] { 0xF0, 0x43, 0x70, 0x72, 0x00, 64, 67, 3, 0xF7 };

        // Case 1: Wrong number of messages
        yield return new object[] { new List<byte[]> { validAddressMessage } };

        // Case 2: Invalid checksum
        var badChecksumDataMessage = new List<byte>(validDataMessage) { [7] = 99 }.ToArray(); // Original checksum is 3
        yield return new object[] { new List<byte[]> { validAddressMessage, badChecksumDataMessage } };

        // Case 3: Wrong Yamaha ID
        var badIdAddressMessage = new List<byte>(validAddressMessage) { [1] = 0x99 }.ToArray();
        yield return new object[] { new List<byte[]> { badIdAddressMessage, validDataMessage } };

        // Case 4: Wrong message length
        var badLengthAddressMessage = new byte[] { 0xF0, 0x43, 0x70, 0x70, 0x02, 0x00, 0x00, 0x05, 0x00, 0x02, 0xF7 };
        yield return new object[] { new List<byte[]> { badLengthAddressMessage, validDataMessage } };
    }

    [Theory]
    [InlineData(BulkDumpType.AllRam, new byte[] { 0xF0, 0x43, 0x70, 0x70, 0x10, 0xF7 })]
    [InlineData(BulkDumpType.RegistrationMemory, new byte[] { 0xF0, 0x43, 0x70, 0x70, 0x11, 0xF7 })]
    [InlineData(BulkDumpType.CspRsp, new byte[] { 0xF0, 0x43, 0x70, 0x70, 0x12, 0xF7 })]
    [InlineData(BulkDumpType.Fmp, new byte[] { 0xF0, 0x43, 0x70, 0x70, 0x13, 0xF7 })]
    public void BuildBulkDumpRequestMessage_ShouldConstructCorrectMessage(BulkDumpType type, byte[] expectedMessage)
    {
        // Act
        var actualMessage = _sut.BuildBulkDumpRequestMessage(type);

        // Assert
        Assert.Equal(expectedMessage, actualMessage);
    }

    [Fact]
    public void TryParseBulkRegistrationDump_WithHypotheticalData_ShouldParseCorrectly()
    {
        // Arrange
        // Create a large, hypothetical bulk dump message based on our assumed structure.
        var message = new List<byte>();
        message.AddRange(new byte[] { 0xF0, 0x43, 0x70, 0x72 }); // Header

        var leadVoiceData = Enumerable.Repeat((byte)0xAA, 57).ToArray();
        var upperOrchData = Enumerable.Repeat((byte)0xBB, 77).ToArray();
        var lowerOrchData = Enumerable.Repeat((byte)0xCC, 77).ToArray();

        message.AddRange(leadVoiceData);
        message.AddRange(upperOrchData);
        message.AddRange(lowerOrchData);

        // Add dummy data to meet the minimum length requirement
        message.AddRange(Enumerable.Repeat((byte)0xDD, 500));

        message.Add(0xF7); // Footer

        // Act
        var success = _sut.TryParseBulkRegistrationDump(message.ToArray(), out var result);

        // Assert
        Assert.True(success);
        Assert.NotNull(result);
        Assert.Equal(leadVoiceData, result.Lead.Data);
        Assert.Equal(upperOrchData, result.UpperOrchestra.Data);
        Assert.Equal(lowerOrchData, result.LowerOrchestra.Data);
    }
}
