using NAudio.CoreAudioApi;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;

namespace ZanBoost;

/// <summary>
/// Records whatever Windows sends to the virtual cable, boosts it,
/// and plays it out through the real speakers or headphones.
/// </summary>
sealed class BoostEngine : IDisposable
{
    readonly WasapiCapture _capture;
    readonly WasapiOut _output;
    readonly BufferedWaveProvider _buffer;
    readonly BoostProvider _boost;

    public string InputName { get; }
    public string OutputName { get; }

    /// <summary>1.0 = normal volume, 2.0 = 200%, and so on.</summary>
    public float Gain
    {
        get => _boost.Target;
        set => _boost.Target = value;
    }

    public BoostEngine(string? preferredOutput)
    {
        using var enumerator = new MMDeviceEnumerator();

        // 1. Find the virtual cable's recording side ("CABLE Output")
        var cable = enumerator
            .EnumerateAudioEndPoints(DataFlow.Capture, DeviceState.Active)
            .FirstOrDefault(d => d.FriendlyName.Contains("CABLE", StringComparison.OrdinalIgnoreCase))
            ?? throw new InvalidOperationException(
                "Virtual cable not found.\n\nInstall VB-CABLE (vb-audio.com/Cable), reboot, then start ZanBoost again.");

        // 2. Find the real speakers: any output device that is NOT the cable
        var speakers = enumerator
            .EnumerateAudioEndPoints(DataFlow.Render, DeviceState.Active)
            .Where(d => !d.FriendlyName.Contains("CABLE", StringComparison.OrdinalIgnoreCase))
            .ToList();

        var speaker =
            (preferredOutput != null
                ? speakers.FirstOrDefault(d => d.FriendlyName.Contains(preferredOutput, StringComparison.OrdinalIgnoreCase))
                : null)
            ?? speakers.FirstOrDefault(d =>
                    !d.FriendlyName.Contains("HDMI", StringComparison.OrdinalIgnoreCase) &&
                    !d.FriendlyName.Contains("NVIDIA", StringComparison.OrdinalIgnoreCase) &&
                    !d.FriendlyName.Contains("Display", StringComparison.OrdinalIgnoreCase))
                ?? speakers.FirstOrDefault()
            ?? throw new InvalidOperationException("No real output device found.");

        InputName = cable.FriendlyName;
        OutputName = speaker.FriendlyName;

        // 3. Recording side: captures audio from the cable
        _capture = new WasapiCapture(cable);

        // 4. A holding tank between recording and playback
        _buffer = new BufferedWaveProvider(_capture.WaveFormat)
        {
            DiscardOnBufferOverflow = true,
            BufferDuration = TimeSpan.FromMilliseconds(500)
        };

        // 5. Build the chain: buffer -> (resample if needed) -> boost
        ISampleProvider chain = _buffer.ToSampleProvider();

        int speakerRate = speaker.AudioClient.MixFormat.SampleRate;
        if (chain.WaveFormat.SampleRate != speakerRate)
            chain = new WdlResamplingSampleProvider(chain, speakerRate);

        _boost = new BoostProvider(chain);

        // 6. Playback side: plays the boosted audio to the speakers
        _output = new WasapiOut(speaker, AudioClientShareMode.Shared, true, 50);
        _output.Init(_boost.ToWaveProvider());

        // 7. Whenever the cable delivers audio, drop it into the buffer
        _capture.DataAvailable += (_, e) =>
        {
            _buffer.AddSamples(e.Buffer, 0, e.BytesRecorded);

            // If playback fell behind, throw away the backlog to keep delay low
            if (_buffer.BufferedDuration > TimeSpan.FromMilliseconds(250))
                _buffer.ClearBuffer();
        };

        _capture.StartRecording();
        _output.Play();
    }

    public void Dispose()
    {
        try { _capture.StopRecording(); } catch { }
        _capture.Dispose();
        _output.Dispose();
    }
}