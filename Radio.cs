using System.IO;
using System.Net.Http;
using System.Text;
using NAudio.Dsp;
using NAudio.Wave;

namespace _0xVOID;

internal sealed record AudioFrame(double[] Bands, float[] Samples, byte[] Frequencies);

internal sealed class Radio
{
    private static readonly HttpClient Client = new() { Timeout = TimeSpan.FromSeconds(12) };
    public volatile float Volume;
    public volatile int BassBoost;
    public volatile bool Visualize = true;
    public volatile AudioFrame? Frame;
    public required Action<string,string?> Status;
    public required Action<string> Track;

    public async Task Run(string url, CancellationToken token)
    {
        int failures = 0;
        while (!token.IsCancellationRequested)
        {
            long started = 0;
            try
            {
                Status("CONNECTING", null);
                await Listen(url, token, () => started = Environment.TickCount64);
            }
            catch (Exception ex)
            {
                Frame = null;
                if (token.IsCancellationRequested) return;
                if (started != 0 && Environment.TickCount64 - started > 30000) failures = 0;
                string reason = ex switch
                {
                    HttpRequestException h when h.StatusCode != null => $"HTTP {(int)h.StatusCode}",
                    HttpRequestException => "Network error",
                    OperationCanceledException => "Stream timed out",
                    EndOfStreamException => "Stream ended",
                    InvalidDataException => "Invalid MP3 stream",
                    NAudio.MmException => "Audio device or codec error",
                    _ => "Playback interrupted"
                };
                if (++failures > 5)
                {
                    Status("ERROR · PRESS PLAY", reason + " — " + ex.Message);
                    return;
                }
                int seconds = 1 << failures;
                Status($"RETRY IN {seconds}s", reason + " — " + ex.Message);
                await Task.Delay(seconds * 1000, token);
            }
        }
    }

    private async Task Listen(string url, CancellationToken token, Action started)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.Add("Icy-MetaData", "1");
        request.Headers.UserAgent.ParseAdd("0xVOID/0.2");
        using var response = await Client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, token);
        response.EnsureSuccessStatusCode();
        int interval = 0;
        if (response.Headers.TryGetValues("icy-metaint", out var values))
            int.TryParse(values.FirstOrDefault(), out interval);
        using var source = new IcyStream(await response.Content.ReadAsStreamAsync(token), interval, Track, token);
        Status("BUFFERING", null);
        Mp3Frame Next() => Mp3Frame.LoadFromStream(source) ?? throw new EndOfStreamException();
        var frame = Next(); source.FoundFrame = true;
        var format = new Mp3WaveFormat(frame.SampleRate, frame.ChannelMode == ChannelMode.Mono ? 1 : 2,
                                      frame.FrameLength, frame.BitRate);
        using var decoder = new AcmMp3FrameDecompressor(format);
        var queue = new BufferedWaveProvider(decoder.OutputFormat);
        using var output = new WaveOutEvent { DesiredLatency = 150 };
        Exception? stopped = null;
        output.PlaybackStopped += (_, e) => Volatile.Write(ref stopped, e.Exception ?? new IOException("Output stopped"));
        output.Init(new Analyzer(queue.ToSampleProvider(), this));
        var pcm = new byte[32768];
        bool live = false;
        while (true)
        {
            token.ThrowIfCancellationRequested();
            if (Volatile.Read(ref stopped) is Exception error) throw error;
            int count = decoder.DecompressFrame(frame, pcm, 0);
            queue.AddSamples(pcm, 0, count);
            if (!live && queue.BufferedDuration.TotalSeconds >= .6)
            {
                output.Play();
                live = true;
                started();
                Status("PLAYING", null);
            }
            while (queue.BufferedDuration.TotalSeconds > 1.2 && Volatile.Read(ref stopped) == null)
                await Task.Delay(40, token);
            frame = Next();
        }
    }

    // Tap the output clock so the display follows playback even with bursty HTTP delivery.
    internal sealed class Analyzer(ISampleProvider input, Radio radio) : ISampleProvider
    {
        public WaveFormat WaveFormat => input.WaveFormat;
        private readonly Complex[] bins = new Complex[2048];
        private float[] samples = new float[2048];
        private int index;
        // Keep one warm low shelf per channel and smoothly mix in the boosted signal.
        private readonly BiQuadFilter[] shelf = Enumerable.Range(0, input.WaveFormat.Channels)
            .Select(_ => BiQuadFilter.LowShelf(input.WaveFormat.SampleRate, 130, 1, 12)).ToArray();
        private float mix;
        public int Read(float[] buffer, int offset, int count)
        {
            int read = input.Read(buffer, offset, count);
            int channels = WaveFormat.Channels;
            float gain = radio.Volume;
            bool visualize = radio.Visualize;
            if (!visualize) { index = 0; radio.Frame = null; }
            float target = (MathF.Pow(10, radio.BassBoost / 20f) - 1) / (MathF.Pow(10, .6f) - 1);
            for (int i = offset; i < offset + read; i += channels)
            {
                mix += (target - mix) * .002f;
                float sum = 0;
                for (int c = 0; c < channels; c++)
                {
                    float dry = buffer[i+c];
                    float sample = dry + mix * (shelf[c].Transform(dry) - dry);
                    sum += sample;
                    float output = sample * gain;
                    if (mix > .0001f && Math.Abs(output) > .9f)
                        output = MathF.CopySign(.9f + .1f * MathF.Tanh((Math.Abs(output) - .9f) * 10), output);
                    buffer[i+c] = output;
                }
                if (!visualize) continue;
                samples[index] = sum / channels;
                bins[index] = new Complex { X = sum / channels * (float)FastFourierTransform.HannWindow(index, bins.Length) };
                if (++index != bins.Length) continue;
                index = 0;
                FastFourierTransform.FFT(true, 11, bins);
                var levels = new double[32];
                for (int k = 1; k < 1024; k++)
                {
                    double hz = k * WaveFormat.SampleRate / 2048.0;
                    int band = Math.Clamp((int)(Math.Log(1 + hz / 150) * 32 / Math.Log(1 + 20000.0 / 150)), 0, 31);
                    var b = bins[k];
                    levels[band] += b.X*b.X + b.Y*b.Y;
                }
                for (int j = 0; j < levels.Length; j++)
                    levels[j] = Math.Clamp((10 * Math.Log10(levels[j] + 1e-12) + 78) * 1.4, 0, 100);
                // Map logarithmically spaced frequency ranges to a row of the spectrogram.
                var row = new byte[256];
                int first = 1;
                for (int x = 0; x < row.Length; x++)
                {
                    double hz = 250 * (Math.Pow(1 + Math.Min(20000, WaveFormat.SampleRate / 2) / 250.0,
                                                (x + 1.0) / row.Length) - 1);
                    int end = Math.Clamp((int)Math.Round(hz * bins.Length / WaveFormat.SampleRate), 1, 1024);
                    double power = 0;
                    for (int k = first; k < Math.Max(first + 1, end); k++)
                        power = Math.Max(power, bins[k].X * bins[k].X + bins[k].Y * bins[k].Y);
                    row[x] = (byte)Math.Clamp((10 * Math.Log10(power + 1e-12) + 85) * 3.6, 0, 255);
                    first = Math.Min(end, 1023);
                }
                radio.Frame = new AudioFrame(levels, samples, row);
                samples = new float[2048];
            }
            return read;
        }
    }
}

// Strip ICY blocks before the synchronous MP3 frame reader sees them.
internal sealed class IcyStream(Stream raw, int interval, Action<string> track, CancellationToken token) : Stream
{
    private readonly BufferedStream input = new(raw, 16384);
    private readonly int blockSize = interval;
    private int remaining = interval;
    private long position;
    public override int Read(byte[] buffer, int offset, int count)
    {
        int total = 0;
        while (total < count)
        {
            int n = ReadBlock(buffer, offset + total, count - total);
            if (n == 0) break;
            total += n;
        }
        return total;
    }

    private int ReadBlock(byte[] buffer, int offset, int count)
    {
        token.ThrowIfCancellationRequested();
        if (position > 262144 && !FoundFrame) throw new InvalidDataException("No MP3 frames found");
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
        timeout.CancelAfter(12000);
        if (blockSize > 0 && remaining == 0)
        {
            var size = new byte[1];
            input.ReadExactlyAsync(size, timeout.Token).AsTask().GetAwaiter().GetResult();
            if (size[0] > 0)
            {
                var bytes = new byte[size[0]*16];
                input.ReadExactlyAsync(bytes, timeout.Token).AsTask().GetAwaiter().GetResult();
                string data = Encoding.UTF8.GetString(bytes);
                if (data.Contains('\uFFFD')) data = Encoding.Latin1.GetString(bytes);
                int start = data.IndexOf("StreamTitle='", StringComparison.OrdinalIgnoreCase);
                if (start >= 0)
                {
                    start += 13;
                    int end = data.IndexOf("';", start, StringComparison.Ordinal);
                    if (end >= start) track(System.Net.WebUtility.HtmlDecode(data[start..end]).Trim());
                }
            }
            remaining = blockSize;
        }
        if (blockSize > 0) count = Math.Min(count, remaining);
        int n = input.ReadAsync(buffer.AsMemory(offset,count), timeout.Token).AsTask().GetAwaiter().GetResult();
        if (blockSize > 0) remaining -= n;
        position += n;
        return n;
    }
    public bool FoundFrame;
    protected override void Dispose(bool disposing) { if (disposing) input.Dispose(); base.Dispose(disposing); }
    public override long Position { get => position; set => throw new NotSupportedException(); }
    public override bool CanSeek => false;
    public override bool CanRead => true;
    public override bool CanWrite => false;
    public override long Length => throw new NotSupportedException();
    public override void Flush() {}
    public override void SetLength(long value) => throw new NotSupportedException();
    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
    public override void Write(byte[] b, int o, int n) => throw new NotSupportedException();
}






