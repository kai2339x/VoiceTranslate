using System.IO;
using NAudio.Utils;
using NAudio.Wave;

namespace VoiceBridge.Services;

internal sealed class AudioRecorderService
{
    internal sealed record Microphone(int Number, string Name);

    private TaskCompletionSource? stopRequested;

    public static Microphone[] GetMicrophones() =>
        Enumerable.Range(0, WaveInEvent.DeviceCount)
            .Select(number => new Microphone(number, WaveInEvent.GetCapabilities(number).ProductName))
            .ToArray();

    public void RequestStop() => stopRequested?.TrySetResult();

    // The caller owns the returned stream and deletes the temporary file by disposing it.
    public async Task<Stream?> RecordAsync(int deviceNumber)
    {
        if (stopRequested is not null)
            throw new InvalidOperationException("Ya hay una grabación en curso.");

        var stop = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        stopRequested = stop;
        FileStream? file = null;

        try
        {
            string path = Path.Combine(Path.GetTempPath(), $"VoiceTranslate-{Guid.NewGuid():N}.wav");
            file = new FileStream(path, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None,
                4096, FileOptions.DeleteOnClose);

            if (!await CaptureAsync(deviceNumber, file, stop.Task))
                return null;

            file.Position = 0;
            var recording = file;
            file = null;
            return recording;
        }
        finally
        {
            stopRequested = null;
            file?.Dispose();
        }
    }

    private static async Task<bool> CaptureAsync(int deviceNumber, Stream file, Task stopRequested)
    {
        using var input = new WaveInEvent
        {
            DeviceNumber = deviceNumber,
            WaveFormat = new WaveFormat(16000, 1)
        };
        using var writer = new WaveFileWriter(new IgnoreDisposeStream(file), input.WaveFormat);
        var firstBuffer = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var stopped = new TaskCompletionSource<StoppedEventArgs>(TaskCreationOptions.RunContinuationsAsynchronously);
        var writeLock = new object();
        bool acceptingAudio = true;
        bool hasSignal = false;

        input.DataAvailable += (_, args) =>
        {
            lock (writeLock)
            {
                if (!acceptingAudio)
                    return;

                firstBuffer.TrySetResult();
                writer.Write(args.Buffer, 0, args.BytesRecorded);
                hasSignal |= args.Buffer.AsSpan(0, args.BytesRecorded).ContainsAnyExcept((byte)0);
            }
        };
        input.RecordingStopped += (_, args) => stopped.TrySetResult(args);

        try
        {
            input.StartRecording();

            if (await Task.WhenAny(stopRequested, stopped.Task) == stopRequested)
            {
                // NAudio's capture thread can overwrite a stop issued before it starts.
                if (await Task.WhenAny(firstBuffer.Task, stopped.Task) == firstBuffer.Task)
                    input.StopRecording();
            }

            var result = await stopped.Task;
            if (result.Exception is not null)
                throw new IOException("La captura de audio se interrumpió.", result.Exception);

            lock (writeLock)
                return hasSignal;
        }
        finally
        {
            lock (writeLock)
                acceptingAudio = false;
        }
    }
}
