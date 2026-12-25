using System.Runtime.InteropServices;
using NAudio.Wave;

namespace _0xVOID;

internal sealed class AudioException(string message) : Exception(message);

// SDL copies interleaved floats into a short device queue, independent of network reads.
internal sealed class AudioOutput : IDisposable
{
    private const uint Audio = 0x10;
    private const string Library = "SDL2-2.0";
    [StructLayout(LayoutKind.Sequential)]
    private struct Spec
    {
        public int Frequency;
        public ushort Format;
        public byte Channels, Silence;
        public ushort Samples, Padding;
        public uint Size;
        public IntPtr Callback, User;
    }

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)] private static extern int SDL_InitSubSystem(uint flags);
    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)] private static extern void SDL_QuitSubSystem(uint flags);
    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)] private static extern uint SDL_OpenAudioDevice(IntPtr name, int recording, ref Spec wanted, out Spec obtained, int changes);
    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)] private static extern void SDL_CloseAudioDevice(uint device);
    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)] private static extern int SDL_QueueAudio(uint device, float[] data, uint size);
    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)] private static extern uint SDL_GetQueuedAudioSize(uint device);
    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)] private static extern void SDL_PauseAudioDevice(uint device, int pause);
    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)] private static extern IntPtr SDL_GetError();

    static AudioOutput()
    {
        if (OperatingSystem.IsWindows())
            NativeLibrary.SetDllImportResolver(typeof(AudioOutput).Assembly, (name, assembly, path) =>
                name == Library ? NativeLibrary.Load("SDL2.dll", assembly, path) : IntPtr.Zero);
    }

    private static readonly object Gate = new();
    private readonly ISampleProvider input;
    private readonly uint device;
    private readonly CancellationTokenSource cancel = new();
    private Task? pump;
    private static AudioException Error() => new(Marshal.PtrToStringUTF8(SDL_GetError()) ?? "SDL audio unavailable");

    public AudioOutput(ISampleProvider samples)
    {
        input = samples;
        var desired = new Spec
        {
            Frequency = input.WaveFormat.SampleRate,
            Channels = (byte)input.WaveFormat.Channels,
            Format = 0x8120,
            Samples = 1024
        };
        lock (Gate)
        {
            if (SDL_InitSubSystem(Audio) != 0) throw Error();
            device = SDL_OpenAudioDevice(IntPtr.Zero, 0, ref desired, out _, 0);
            if (device == 0)
            {
                var error = Error();
                SDL_QuitSubSystem(Audio);
                throw error;
            }
        }
    }

    public void Play() => pump = Task.Run(async () =>
    {
        var data = new float[1024 * input.WaveFormat.Channels];
        SDL_PauseAudioDevice(device, 0);
        while (!cancel.IsCancellationRequested)
        {
            if (SDL_GetQueuedAudioSize(device) >= data.Length * sizeof(float) * 3)
            {
                await Task.Delay(8, cancel.Token);
                continue;
            }
            int read = input.Read(data, 0, data.Length);
            if (SDL_QueueAudio(device, data, (uint)read * sizeof(float)) != 0) throw Error();
        }
    });

    public void Check()
    {
        if (pump?.IsFaulted == true) pump.GetAwaiter().GetResult();
    }

    public void Dispose()
    {
        cancel.Cancel();
        try { pump?.GetAwaiter().GetResult(); }
        catch (OperationCanceledException) { }
        finally
        {
            lock (Gate)
            {
                SDL_CloseAudioDevice(device);
                SDL_QuitSubSystem(Audio);
            }
            cancel.Dispose();
        }
    }
}
