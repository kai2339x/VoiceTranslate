using System.IO;
using Whisper.net;

namespace VoiceBridge.Services;

internal sealed class WhisperTranscriptionService : IDisposable
{
    public static IReadOnlyList<string> SupportedModels { get; } = Array.AsReadOnly(new[] { "tiny", "base", "small" });

    private static readonly HashSet<string> NoiseLabels = new(StringComparer.OrdinalIgnoreCase)
    {
        "[Música]", "[Music]", "(Música)", "(Music)"
    };

    private WhisperFactory? factory;
    private string? loadedModel;

    public async Task<string> TranscribeAsync(Stream audio, string model, string language,
        CancellationToken cancellationToken)
    {
        if (!SupportedModels.Contains(model))
            throw new ArgumentException("El modelo de Whisper seleccionado no es compatible.", nameof(model));

        cancellationToken.ThrowIfCancellationRequested();
        if (loadedModel != model)
        {
            ReleaseModel();
            string path = Path.Combine(AppContext.BaseDirectory, "Models", $"ggml-{model}.bin");
            if (!File.Exists(path))
                throw new FileNotFoundException($"Falta el archivo Models/ggml-{model}.bin.", path);

            factory = WhisperFactory.FromPath(path);
            loadedModel = model;
        }

        await using var processor = factory!.CreateBuilder().WithLanguage(language).Build();
        var segments = new List<string>();

        await foreach (var segment in processor.ProcessAsync(audio, cancellationToken))
        {
            if (!string.IsNullOrWhiteSpace(segment.Text))
                segments.Add(segment.Text.Trim());
        }

        return string.Join(" ", segments).Trim();
    }

    public static bool IsNoiseLabel(string transcript) => NoiseLabels.Contains(transcript);

    public void ReleaseModel()
    {
        var previousFactory = factory;
        factory = null;
        loadedModel = null;
        previousFactory?.Dispose();
    }

    public void Dispose() => ReleaseModel();
}
