using NAudio.Wave;

namespace ZanBoost;

/// <summary>
/// Sits in the audio chain. Multiplies every sample by a gain value,
/// then soft-limits so loud peaks never hard-clip.
/// </summary>
sealed class BoostProvider : ISampleProvider
{
    readonly ISampleProvider _source;
    float _current = 1f;                 // gain actually being applied right now
    public volatile float Target = 1f;   // gain the slider wants (set from the UI thread)

    public WaveFormat WaveFormat => _source.WaveFormat;

    public BoostProvider(ISampleProvider source)
    {
        _source = source;
    }

    public int Read(float[] buffer, int offset, int count)
    {
        int samplesRead = _source.Read(buffer, offset, count);
        int channels = WaveFormat.Channels;

        for (int i = 0; i < samplesRead; i += channels)
        {
            // Move gradually toward the target so slider drags don't cause clicks
            _current += (Target - _current) * 0.001f;

            for (int c = 0; c < channels && i + c < samplesRead; c++)
            {
                int index = offset + i + c;
                buffer[index] = SoftLimit(buffer[index] * _current);
            }
        }

        return samplesRead;
    }

    // Below 0.8 the sound is untouched. Above it, the curve bends smoothly
    // toward 1.0 and never exceeds it, instead of chopping the wave flat.
    static float SoftLimit(float x)
    {
        const float knee = 0.8f;
        float abs = MathF.Abs(x);

        if (abs <= knee) return x;

        float limited = knee + (1f - knee) * MathF.Tanh((abs - knee) / (1f - knee));
        return x < 0 ? -limited : limited;
    }
}