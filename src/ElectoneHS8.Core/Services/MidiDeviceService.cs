using Commons.Music.Midi;

namespace ElectoneHS8.Core.Services;

/// <summary>
/// A service to manage interactions with MIDI devices using the managed-midi library.
/// </summary>
public class MidiDeviceService
{
#pragma warning disable CS0618 // Type or member is obsolete
    // The managed-midi library recommends using IMidiAccess2, but its instantiation
    // is not clearly documented. We use the obsolete IMidiAccess for now and suppress
    // the warning until the new API can be properly implemented.
    private readonly IMidiAccess _midiAccess;
#pragma warning restore CS0618 // Type or member is obsolete

    public MidiDeviceService()
    {
        _midiAccess = MidiAccessManager.Default;
    }

    /// <summary>
    /// Gets a list of available MIDI input devices.
    /// </summary>
    /// <returns>A collection of MIDI input port details.</returns>
    public IEnumerable<IMidiPortDetails> GetInputDevices()
    {
        return _midiAccess.Inputs;
    }

    /// <summary>
    /// Gets a list of available MIDI output devices.
    /// </summary>
    /// <returns>A collection of MIDI output port details.</returns>
    public IEnumerable<IMidiPortDetails> GetOutputDevices()
    {
        return _midiAccess.Outputs;
    }

    private IMidiInput? _currentInput;
    private IMidiOutput? _currentOutput;

    /// <summary>
    /// Raised when a MIDI message is received from the currently open input port.
    /// The byte array contains the raw MIDI message.
    /// </summary>
    public event EventHandler<byte[]>? MessageReceived;

    /// <summary>
    /// Opens a connection to the specified MIDI output port.
    /// </summary>
    /// <param name="deviceId">The ID of the output device to open.</param>
    public async Task OpenOutputPortAsync(string deviceId)
    {
        if (_currentOutput != null)
        {
            await _currentOutput.CloseAsync();
        }
        _currentOutput = await _midiAccess.OpenOutputAsync(deviceId);
    }

    /// <summary>
    /// Opens a connection to the specified MIDI input port and starts listening for messages.
    /// </summary>
    /// <param name="deviceId">The ID of the input device to open.</param>
    public async Task OpenInputPortAsync(string deviceId)
    {
        if (_currentInput != null)
        {
            _currentInput.MessageReceived -= OnMidiMessageReceived;
            await _currentInput.CloseAsync();
        }
        _currentInput = await _midiAccess.OpenInputAsync(deviceId);
        _currentInput.MessageReceived += OnMidiMessageReceived;
    }

    /// <summary>
    /// Sends a raw MIDI message (byte array) to the currently open output port.
    /// </summary>
    /// <param name="data">The byte array containing the MIDI message to send.</param>
    public void SendData(byte[] data)
    {
        if (_currentOutput == null)
        {
            throw new InvalidOperationException("Output port is not open.");
        }
        _currentOutput.Send(data, 0, data.Length, 0);
    }

    /// <summary>
    /// Closes any open MIDI ports.
    /// </summary>
    public async Task ClosePortsAsync()
    {
        if (_currentInput != null)
        {
            _currentInput.MessageReceived -= OnMidiMessageReceived;
            await _currentInput.CloseAsync();
            _currentInput = null;
        }
        if (_currentOutput != null)
        {
            await _currentOutput.CloseAsync();
            _currentOutput = null;
        }
    }

    private void OnMidiMessageReceived(object? sender, MidiReceivedEventArgs e)
    {
        // Copy the data to a new array to pass to the event handler.
        var data = new byte[e.Length];
        Array.Copy(e.Data, e.Start, data, 0, e.Length);
        MessageReceived?.Invoke(this, data);
    }
}
