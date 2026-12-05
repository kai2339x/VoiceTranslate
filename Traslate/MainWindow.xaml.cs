using System.ComponentModel;
using System.IO;
using System.Net.Http;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using VoiceBridge.Services;

namespace VoiceBridge;

public partial class MainWindow : Window
{
    private sealed record LanguageOption(string Code, string Name);

    private static readonly LanguageOption[] Languages =
    [
        new("es", "Español"),
        new("en", "Inglés"),
        new("fr", "Francés"),
        new("de", "Alemán"),
        new("pt", "Portugués")
    ];

    private readonly AudioRecorderService recorder = new();
    private readonly WhisperTranscriptionService transcription = new();
    private readonly TranslationService translation = new();
    private CancellationTokenSource? session;
    private bool processing;
    private bool closing;

    public MainWindow()
    {
        InitializeComponent();
        modelSelector.ItemsSource = WhisperTranscriptionService.SupportedModels;
        modelSelector.SelectedIndex = 0;
        sourceSelector.ItemsSource = Languages;
        sourceSelector.SelectedIndex = 0;
        targetSelector.ItemsSource = Languages;
        targetSelector.SelectedIndex = 1;

        try
        {
            microphoneSelector.ItemsSource = AudioRecorderService.GetMicrophones();
            microphoneSelector.SelectedIndex = 0;
            if (microphoneSelector.SelectedItem is null)
                txtStatus.Text = "No hay micrófonos disponibles.";
        }
        catch (NAudio.MmException)
        {
            txtStatus.Text = "No se pudieron consultar los micrófonos.";
        }

        UpdateControls();
    }

    private void ModelChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e) =>
        transcription.ReleaseModel();

    private async void StartStopClick(object sender, RoutedEventArgs e) => await ToggleRecordingAsync();

    private async void WindowPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.R || Keyboard.Modifiers != ModifierKeys.Control)
            return;

        e.Handled = true;
        if (!e.IsRepeat)
            await ToggleRecordingAsync();
    }

    private async Task ToggleRecordingAsync()
    {
        if (processing || closing)
            return;

        if (session is not null)
        {
            processing = true;
            txtStatus.Text = "Procesando audio...";
            UpdateControls();
            recorder.RequestStop();
            return;
        }

        if (microphoneSelector.SelectedItem is not AudioRecorderService.Microphone microphone ||
            modelSelector.SelectedItem is not string model ||
            sourceSelector.SelectedItem is not LanguageOption source ||
            targetSelector.SelectedItem is not LanguageOption target)
            return;

        using var cancellation = new CancellationTokenSource();
        session = cancellation;
        var token = cancellation.Token;
        txtDetected.Clear();
        txtTranslated.Clear();
        txtStatus.Text = "Escuchando...";
        UpdateControls();

        string errorMessage = "No se pudo grabar audio. Revisa el micrófono seleccionado.";
        try
        {
            string original = string.Empty;
            using (var audio = await recorder.RecordAsync(microphone.Number))
            {
                token.ThrowIfCancellationRequested();
                if (audio is not null)
                {
                    errorMessage = "No se pudo transcribir el audio con el modelo seleccionado.";
                    original = await Task.Run(() => transcription.TranscribeAsync(audio, model, source.Code, token), token);
                }
            }

            if (original.Length == 0 || WhisperTranscriptionService.IsNoiseLabel(original))
            {
                txtStatus.Text = "No se detectó voz";
                return;
            }

            token.ThrowIfCancellationRequested();
            txtDetected.Text = original;
            txtStatus.Text = "Traduciendo...";
            errorMessage = "No se pudo traducir el texto con Azure Translator.";
            txtTranslated.Text = await translation.TranslateAsync(original, source.Code, target.Code, token);
            txtStatus.Text = "Traducción completada.";
        }
        catch (OperationCanceledException) when (closing)
        {
        }
        catch (FileNotFoundException exception) when (exception.FileName?.EndsWith($"ggml-{model}.bin") == true)
        {
            txtStatus.Text = exception.Message;
        }
        catch (InvalidOperationException exception) when (
            exception.Message == TranslationService.MissingKeyMessage)
        {
            txtStatus.Text = exception.Message;
        }
        catch (HttpRequestException exception) when (exception.StatusCode is not null)
        {
            txtStatus.Text = $"Azure Translator respondió con HTTP {(int)exception.StatusCode.Value}.";
        }
        catch (Exception exception)
        {
            System.Diagnostics.Debug.WriteLine(exception.GetType().FullName);
            txtStatus.Text = errorMessage;
        }
        finally
        {
            session = null;
            processing = false;
            UpdateControls();
            if (closing)
                _ = Dispatcher.BeginInvoke(new Action(Close));
        }
    }

    private void UpdateControls()
    {
        bool idle = session is null && !closing;
        settingsPanel.IsEnabled = idle;
        btnStartStop.IsEnabled = !processing && !closing && microphoneSelector.SelectedItem is not null;
        btnStartStop.Content = session is not null && !processing ? "Detener grabación" : "Iniciar grabación";
        progressIndicator.Visibility = processing ? Visibility.Visible : Visibility.Collapsed;
        copyOriginal.IsEnabled = idle && !string.IsNullOrWhiteSpace(txtDetected.Text);
        copyTranslation.IsEnabled = idle && !string.IsNullOrWhiteSpace(txtTranslated.Text);
        clearTexts.IsEnabled = copyOriginal.IsEnabled || copyTranslation.IsEnabled;
    }

    private void CopyOriginalClick(object sender, RoutedEventArgs e) => CopyText(txtDetected.Text);

    private void CopyTranslationClick(object sender, RoutedEventArgs e) => CopyText(txtTranslated.Text);

    private void CopyText(string text)
    {
        try
        {
            Clipboard.SetText(text);
            txtStatus.Text = "Texto copiado al portapapeles.";
        }
        catch (ExternalException)
        {
            txtStatus.Text = "No se pudo copiar el texto al portapapeles.";
        }
    }

    private void ClearTextsClick(object sender, RoutedEventArgs e)
    {
        txtDetected.Clear();
        txtTranslated.Clear();
        txtStatus.Text = "Textos borrados.";
        UpdateControls();
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        base.OnClosing(e);

        if (session is null)
            return;

        e.Cancel = true;
        if (closing)
            return;

        closing = true;
        session.Cancel();
        recorder.RequestStop();
        UpdateControls();
    }

    protected override void OnClosed(EventArgs e)
    {
        transcription.Dispose();
        base.OnClosed(e);
    }
}
