using System;
using System.Globalization;

namespace WildJacks.Core.Diagnostics;

/// <summary>What the frame rate readout shows: frames per second, and the slowest frame of the window in milliseconds.</summary>
public readonly record struct FrameSample(double Fps, double SlowestMs)
{
    /// <summary>The readout line, for example <c>60 fps · slowest 21 ms</c>.</summary>
    public string Text => string.Create(CultureInfo.InvariantCulture, $"{Fps:0} fps · slowest {SlowestMs:0} ms");
}

/// <summary>
/// Frame times for the frame rate readout (graphics plan step 0a): a rolling window of the last few seconds of frames,
/// kept in a buffer allocated once, so adding a frame never allocates. <see cref="Sample"/> gives the frames per
/// second since the previous sample and the slowest frame still in the window.
/// </summary>
public sealed class FrameStats
{
    /// <summary>The default window for the slowest frame, in seconds.</summary>
    public const double DefaultWindowSeconds = 5;

    /// <summary>
    /// Frames the buffer holds: 5 seconds at 400 frames per second. At faster rates the oldest frames drop out early,
    /// so the window gets shorter than <see cref="WindowSeconds"/> but never wrong about the frames it holds.
    /// </summary>
    public const int DefaultCapacity = 2000;

    private readonly double[] _frames;
    private int _start; // index of the oldest frame in the window
    private int _count;
    private double _windowTotal; // seconds covered by the frames in the window
    private int _sampleFrames; // frames since the last sample
    private double _sampleSeconds;

    public FrameStats(double windowSeconds = DefaultWindowSeconds, int capacity = DefaultCapacity)
    {
        if (windowSeconds <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(windowSeconds), windowSeconds, "The window must be longer than zero.");
        }

        if (capacity < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(capacity), capacity, "The buffer must hold at least one frame.");
        }

        WindowSeconds = windowSeconds;
        _frames = new double[capacity];
    }

    /// <summary>How far back the slowest frame looks, in seconds.</summary>
    public double WindowSeconds { get; }

    /// <summary>Frames now in the window.</summary>
    public int Count => _count;

    /// <summary>Seconds the frames in the window cover.</summary>
    public double WindowTotal => _windowTotal;

    /// <summary>
    /// Adds one frame of <paramref name="seconds"/>. Negative or non-finite times (a clock hiccup) are ignored. Frames
    /// older than the window drop out, but the newest frame always stays, however long it took.
    /// </summary>
    public void Add(double seconds)
    {
        if (!double.IsFinite(seconds) || seconds < 0)
        {
            return;
        }

        if (_count == _frames.Length)
        {
            DropOldest();
        }

        _frames[(_start + _count) % _frames.Length] = seconds;
        _count++;
        _windowTotal += seconds;
        while (_count > 1 && _windowTotal - _frames[_start] >= WindowSeconds)
        {
            DropOldest();
        }

        _sampleFrames++;
        _sampleSeconds += seconds;
    }

    /// <summary>The longest frame in the window, in seconds; 0 when there are no frames.</summary>
    public double Slowest
    {
        get
        {
            var slowest = 0.0;
            for (var i = 0; i < _count; i++)
            {
                slowest = Math.Max(slowest, _frames[(_start + i) % _frames.Length]);
            }

            return slowest;
        }
    }

    /// <summary>Average frames per second over the whole window; 0 when there are no frames or no time.</summary>
    public double AverageFps => _windowTotal > 0 ? _count / _windowTotal : 0;

    /// <summary>
    /// The readout's numbers: frames per second since the previous sample (or since the start), and the slowest frame
    /// of the window in milliseconds. Starts the next sample period. Fps is 0 when no time has passed.
    /// </summary>
    public FrameSample Sample()
    {
        var fps = _sampleSeconds > 0 ? _sampleFrames / _sampleSeconds : 0;
        _sampleFrames = 0;
        _sampleSeconds = 0;
        return new FrameSample(fps, Slowest * 1000);
    }

    /// <summary>Forgets every frame, for a fresh start (the readout turned on again).</summary>
    public void Clear()
    {
        _start = 0;
        _count = 0;
        _windowTotal = 0;
        _sampleFrames = 0;
        _sampleSeconds = 0;
    }

    private void DropOldest()
    {
        _windowTotal -= _frames[_start];
        _start = (_start + 1) % _frames.Length;
        _count--;
        if (_count == 0)
        {
            _windowTotal = 0; // no rounding drift left behind
        }
    }
}
