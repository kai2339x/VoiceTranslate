using System;
using System.IO;
using System.Threading.Tasks;
using System.Windows;

// para audio-texto
using NAudio.Wave;
using Whisper.net;

// para traducir
using System.Net.Http;
using System.Text.Json;

namespace VoiceBridge
{
    public partial class MainWindow : Window
    {
        private WaveInEvent waveIn;
        private WaveFileWriter writer;

        private bool isListening = false;

        private string audioFile = "recorded.wav";

        public MainWindow()
        {
            InitializeComponent();
        }

        private async void btnStartStop_Click(object sender, RoutedEventArgs e)
        {
            if (!isListening)
            {
                StartListening();
            }
            else
            {
                await StopListening();
            }
        }

        private void StartListening()
        {
            waveIn = new WaveInEvent();

            waveIn.DeviceNumber = 0;

            // formato de audio
            waveIn.WaveFormat = new WaveFormat(16000, 1);

            // guardar audio temporal
            writer = new WaveFileWriter(audioFile, waveIn.WaveFormat);

            waveIn.DataAvailable += (s, a) =>
            {
                writer.Write(a.Buffer, 0, a.BytesRecorded);
                writer.Flush();
            };

            waveIn.StartRecording();

            isListening = true;

            txtStatus.Text = "Escuchando...";
            btnStartStop.Content = "Stop Listening";

            txtDetected.Text = "";
            txtTranslated.Text = "";
        }

        private async Task StopListening()
        {
            waveIn.StopRecording();

            waveIn.Dispose();
            writer.Dispose();

            isListening = false;

            txtStatus.Text = "Procesando audio...";
            btnStartStop.Content = "Start Listening";

            // TRANSCRIPCIÓN
            string result = await TranscribeAudio();

            txtDetected.Text = result;

            // TRADUCCIÓN
            txtStatus.Text = "Traduciendo...";

            string translated = await TranslateText(result);

            txtTranslated.Text = translated;

            txtStatus.Text = "Detenido";
        }

        // =========================
        // WHISPER
        // =========================

        private async Task<string> TranscribeAudio()
        {
            try
            {
                string modelPath = "Models/ggml-tiny.bin";

                using var whisperFactory =
                    WhisperFactory.FromPath(modelPath);

                using var processor =
                    whisperFactory.CreateBuilder()
                    .WithLanguage("es")
                    .Build();

                using var fileStream =
                    File.OpenRead(audioFile);

                string fullText = "";

                await foreach (var result in processor.ProcessAsync(fileStream))
                {
                    fullText += result.Text;
                }

                return fullText;
            }
            catch (Exception ex)
            {
                return ex.Message;
            }
        }

        // =========================
        // TRADUCCIÓN
        // =========================

        private async Task<string> TranslateText(string text)
        {
            try
            {
                using HttpClient client = new HttpClient();

                string url =
                    $"https://translate.googleapis.com/translate_a/single?client=gtx&sl=es&tl=en&dt=t&q={Uri.EscapeDataString(text)}";

                string response = await client.GetStringAsync(url);

                JsonDocument json = JsonDocument.Parse(response);

                string translated =
                    json.RootElement[0][0][0].GetString();

                return translated;
            }
            catch (Exception ex)
            {
                return ex.Message;
            }
        }
    }
}