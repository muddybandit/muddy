using System.Collections.Generic;
using ElectoneHS8.Core.Models;

namespace ElectoneHS8.Core.Interfaces;

public interface ISysExManager
{
    byte CalculateChecksum(IEnumerable<byte> data);
    byte[] ConvertTo7Bit(byte value);
    byte ConvertFrom7Bit(byte[] data);
    List<byte[]> BuildParameterChangeMessage(VoiceSectionId sectionId, byte parameterAddress, byte value);
    bool TryParseParameterChange(List<byte[]> messages, out ParameterChange? result);
    byte[] BuildBulkDumpRequestMessage(BulkDumpType type);
    bool TryParseBulkRegistrationDump(byte[] message, out Registration? registration);
    byte[] BuildBulkRegistrationDump(Registration registration);
}
