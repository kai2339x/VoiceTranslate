using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;

namespace VoiceBridge.Services;

internal sealed class TranslationService
{
    internal const string MissingKeyMessage = "Configura AZURE_TRANSLATOR_KEY para traducir con Azure.";

    private static readonly HttpClient Client = new();
    private const string Endpoint = "https://api.cognitive.microsofttranslator.com/translate?api-version=3.0";

    public async Task<string> TranslateAsync(string text, string from, string to, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(text))
            return string.Empty;

        string? key = Environment.GetEnvironmentVariable("AZURE_TRANSLATOR_KEY");
        if (string.IsNullOrWhiteSpace(key))
            throw new InvalidOperationException(MissingKeyMessage);

        string? configuredRegion = Environment.GetEnvironmentVariable("AZURE_TRANSLATOR_REGION");
        string region = string.IsNullOrWhiteSpace(configuredRegion) ? "westus2" : configuredRegion.Trim();

        string url = $"{Endpoint}&from={Uri.EscapeDataString(from)}&to={Uri.EscapeDataString(to)}";
        using var request = new HttpRequestMessage(HttpMethod.Post, url)
        {
            Content = JsonContent.Create(new[] { new { text } })
        };
        request.Headers.Add("Ocp-Apim-Subscription-Key", key.Trim());
        request.Headers.Add("Ocp-Apim-Subscription-Region", region);

        using var response = await Client.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
            throw new HttpRequestException($"Azure Translator respondió con HTTP {(int)response.StatusCode}.",
                null, response.StatusCode);

        await using var body = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var json = await JsonDocument.ParseAsync(body, cancellationToken: cancellationToken);
        return json.RootElement[0].GetProperty("translations")[0].GetProperty("text").GetString()
            ?? throw new JsonException("Azure Translator devolvió una traducción vacía.");
    }
}
