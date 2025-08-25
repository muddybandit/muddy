using ElectoneHS8.Core.Interfaces;
using ElectoneHS8.Core.Models;

namespace ElectoneHS8.Core.Services;

/// <summary>
/// Handles the creation and parsing of Yamaha HS-8 SysEx messages.
/// </summary>
public class SysExManager : ISysExManager
{
    // Constants based on research from evilturtle.nl
    private const byte SysExStart = 0xF0;
    private const byte SysExEnd = 0xF7;
    private const byte YamahaId = 0x43;
    private const byte ElectoneId = 0x70;
    private const byte HsModelId = 0x72;

    // TODO: Implement message building and parsing logic.

    /// <summary>
    /// Calculates the checksum for a given set of data bytes.
    /// The checksum is the sum of all data bytes, ANDed with 0x7F.
    /// </summary>
    /// <param name="data">The data bytes.</param>
    /// <returns>The calculated checksum.</returns>
    public byte CalculateChecksum(IEnumerable<byte> data)
    {
        return (byte)(data.Sum(b => b) & 0x7F);
    }

    /// <summary>
    /// Converts an 8-bit data value into one or two 7-bit bytes, as required by the HS-8's SysEx format.
    /// Based on pseudocode from https://www.evilturtle.nl/projects/hs-expander
    /// </summary>
    /// <param name="value">The 8-bit value to convert.</param>
    /// <returns>A byte array containing the 7-bit formatted data.</returns>
    public byte[] ConvertTo7Bit(byte value)
    {
        if (value > 0b00111111) // if value > 63
        {
            var data = new byte[2];
            data[0] = (byte)((value & 0b00111111) | 0b01000000);
            data[1] = (byte)(((value & 0b11000000) >> 6) | 0b01000000); // Shift by 6, not 2 as in pseudocode. The bits need to move from positions 7,6 to 1,0. Let's assume the pseudocode had a typo and this is the logical bit shift.
            return data;
        }

        return new[] { value };
    }

    /// <summary>
    /// Builds a two-part SysEx message to change a single parameter on the HS-8.
    /// </summary>
    /// <param name="sectionId">The voice section to target.</param>
    /// <param name="parameterAddress">The address of the parameter to change.</param>
    /// <param name="value">The new 8-bit value for the parameter.</param>
    /// <returns>A list of two byte arrays, representing the two SysEx messages to be sent.</returns>
    public List<byte[]> BuildParameterChangeMessage(VoiceSectionId sectionId, byte parameterAddress, byte value)
    {
        var messages = new List<byte[]>();
        var sevenBitData = ConvertTo7Bit(value);

        // Message 1: Parameter Address Message
        var addressMessage = new List<byte>
        {
            SysExStart,
            YamahaId,
            ElectoneId,
            ElectoneId, // As per docs, this can be 0x70 or 0x72
            0x02, // Send data to organ
            (byte)sectionId,
            0x00, // ID2 is always 0x00
            parameterAddress, // SPH (high byte) is never used, this is SPL (low byte)
            0x00,
            (byte)sevenBitData.Length, // DCH (high byte) is not used for single param
            0x00,
            SysExEnd
        };
        messages.Add(addressMessage.ToArray());

        // Message 2: Data Message
        var dataPayload = new List<byte> { 0x00 }; // Starts with a 0x00
        dataPayload.AddRange(sevenBitData);
        var checksum = CalculateChecksum(dataPayload);

        var dataMessage = new List<byte>
        {
            SysExStart,
            YamahaId,
            ElectoneId,
            HsModelId,
        };
        dataMessage.AddRange(dataPayload);
        dataMessage.Add(checksum);
        dataMessage.Add(SysExEnd);
        messages.Add(dataMessage.ToArray());

        return messages;
    }

    /// <summary>
    /// Converts one or two 7-bit bytes back into a single 8-bit value.
    /// This is the reverse of the ConvertTo7Bit method.
    /// </summary>
    /// <param name="data">A byte array of one or two bytes containing 7-bit formatted data.</param>
    /// <returns>The original 8-bit value.</returns>
    public byte ConvertFrom7Bit(byte[] data)
    {
        if (data.Length == 1)
        {
            return data[0];
        }

        if (data.Length == 2)
        {
            // Reconstruct the 8-bit value from the two 7-bit bytes.
            // The lower 6 bits are in the first byte.
            // The higher 2 bits are in the lower 2 bits of the second byte.
            byte lower6bits = (byte)(data[0] & 0b00111111);
            byte higher2bits = (byte)((data[1] & 0b00000011) << 6);
            return (byte)(lower6bits | higher2bits);
        }

        throw new ArgumentException("Input data must be an array of 1 or 2 bytes.", nameof(data));
    }

    public bool TryParseParameterChange(List<byte[]> messages, out ParameterChange? result)
    {
        result = null;

        // 1. Validate basic message structure
        if (messages.Count != 2) return false;

        var addressMessage = messages[0];
        var dataMessage = messages[1];

        // 2. Validate Address Message
        if (addressMessage.Length != 12 || addressMessage[0] != SysExStart || addressMessage[11] != SysExEnd) return false;
        if (addressMessage[1] != YamahaId || addressMessage[2] != ElectoneId || addressMessage[3] != ElectoneId) return false;
        if (addressMessage[4] != 0x02) return false; // Must be a "send" message

        // 3. Validate Data Message
        if (dataMessage.Length < 7 || dataMessage[0] != SysExStart || dataMessage[^1] != SysExEnd) return false;
        if (dataMessage[1] != YamahaId || dataMessage[2] != ElectoneId || dataMessage[3] != HsModelId) return false;
        if (dataMessage[4] != 0x00) return false; // Data payload must start with 0x00

        // 4. Validate Checksum
        var dataPayload = dataMessage.Skip(4).Take(dataMessage.Length - 6).ToArray(); // a bit complex to get the range
        var receivedChecksum = dataMessage[^2];
        var calculatedChecksum = CalculateChecksum(dataPayload);
        if (receivedChecksum != calculatedChecksum) return false;

        // 5. Extract data
        var sevenBitDataLength = addressMessage[9];
        var sevenBitData = dataPayload.Skip(1).ToArray();
        if (sevenBitData.Length != sevenBitDataLength) return false; // Ensure data length matches what address msg specified

        var value = ConvertFrom7Bit(sevenBitData);
        var sectionId = (VoiceSectionId)addressMessage[5];
        var parameterAddress = addressMessage[7];

        result = new ParameterChange
        {
            Section = sectionId,
            ParameterAddress = parameterAddress,
            Value = value
        };

        return true;
    }

    /// <summary>
    /// Builds the SysEx message to request a bulk data dump from the HS-8.
    /// </summary>
    /// <param name="type">The type of bulk data to request.</param>
    /// <returns>A byte array representing the SysEx request message.</returns>
    public byte[] BuildBulkDumpRequestMessage(BulkDumpType type)
    {
        return new[]
        {
            SysExStart,
            YamahaId,
            ElectoneId,
            ElectoneId, // This is the "common" ID used for this request
            (byte)type,
            SysExEnd
        };
    }

    /// <summary>
    /// Attempts to parse a raw SysEx message containing a bulk registration dump.
    /// NOTE: The exact structure, offsets, and lengths of the data blocks are HYPOTHESIZED
    /// based on research, as a definitive specification is not available.
    /// </summary>
    /// <param name="message">The raw SysEx byte array.</param>
    /// <param name="registration">The resulting Registration object if parsing is successful.</param>
    /// <returns>True if parsing is successful, otherwise false.</returns>
    public bool TryParseBulkRegistrationDump(byte[] message, out Registration? registration)
    {
        registration = null;

        // Basic validation: Check header, footer, and minimum length.
        // The exact length is unknown, so we'll just check for a reasonable minimum.
        if (message.Length < 500 || message[0] != SysExStart || message[^1] != SysExEnd) return false;
        if (message[1] != YamahaId || message[2] != ElectoneId) return false;
        // The bulk dump response format is not fully known, so we can't be too strict on IDs here.

        // TODO: A real implementation would validate the checksum. The checksum calculation
        // for a bulk dump is not documented in the resources found.

        try
        {
            var newRegistration = new Registration();

            // --- HYPOTHESIZED DATA LAYOUT ---
            // These offsets and lengths are educated guesses and would need to be verified with a real device.
            // We assume a simple concatenation of the voice blocks in the order of their VoiceSectionId.
            const int headerSize = 4; // Assuming F0, ID1, ID2, ID3
            int currentOffset = headerSize;

            // This is a simplified example. A real dump would have other data mixed in.
            // For now, we'll just parse the known voice blocks.
            newRegistration.Lead = new FmVoice(message.Skip(currentOffset).Take(57).ToArray());
            currentOffset += 57;
            newRegistration.UpperOrchestra = new FmVoice(message.Skip(currentOffset).Take(77).ToArray());
            currentOffset += 77;
            newRegistration.LowerOrchestra = new FmVoice(message.Skip(currentOffset).Take(77).ToArray());
            currentOffset += 77;

            // ... and so on for the other voice sections.
            // This is a placeholder implementation to demonstrate the structure.

            registration = newRegistration;
            return true;
        }
        catch (Exception)
        {
            // If any array slicing or other operation fails, parsing fails.
            return false;
        }
    }

    public byte[] BuildBulkRegistrationDump(Registration registration)
    {
        var dataPayload = new List<byte>();

        // --- HYPOTHESIZED DATA LAYOUT ---
        // Concatenate all voice data blocks in a defined order.
        dataPayload.AddRange(registration.Lead.Data);
        dataPayload.AddRange(registration.UpperOrchestra.Data);
        dataPayload.AddRange(registration.LowerOrchestra.Data);
        dataPayload.AddRange(registration.UpperCombi.Data);
        dataPayload.AddRange(registration.LowerCombi.Data);
        dataPayload.AddRange(registration.Bass.Data);
        dataPayload.AddRange(registration.Arpeggio.Data);
        dataPayload.AddRange(registration.Percussive.Data);

        // A real implementation would also add global parameters here.

        var message = new List<byte>();
        message.AddRange(new byte[] { SysExStart, YamahaId, ElectoneId, HsModelId }); // Header
        message.AddRange(dataPayload);

        // The checksum for bulk dumps is not documented. For file saving, we can omit it
        // or use a simple one. Here we'll just use the same logic as single param changes for consistency.
        var checksum = CalculateChecksum(dataPayload);
        message.Add(checksum);

        message.Add(SysExEnd); // Footer

        return message.ToArray();
    }
}
