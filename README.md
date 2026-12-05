# VoiceTranslate

VoiceTranslate is a Windows desktop app built with C# and WPF. It records audio from your microphone, transcribes speech locally with Whisper, and translates the resulting text with Azure AI Translator.

## Requirements

- Windows and the .NET 10 SDK to build and run the project from source.
- A microphone.
- At least one supported multilingual Whisper model in `Traslate/Models/`.
- An internet connection and an Azure Translator resource if you want to translate text. Local transcription works without Azure.

## Whisper Models

Place your model files in `Traslate/Models/` before building the project. The build copies the available models to the `Models/` folder next to the executable. You can select a model from the app window.

| Model | File | When to use it |
| --- | --- | --- |
| Tiny | [`ggml-tiny.bin`](https://huggingface.co/ggerganov/whisper.cpp/resolve/main/ggml-tiny.bin) | Fastest option for quick tests. |
| Base | [`ggml-base.bin`](https://huggingface.co/ggerganov/whisper.cpp/resolve/main/ggml-base.bin) | A balance between speed and transcription accuracy. |
| Small | [`ggml-small.bin`](https://huggingface.co/ggerganov/whisper.cpp/resolve/main/ggml-small.bin) | Typically more accurate, with higher memory usage and longer loading times. |

The larger `ggml-base.bin` and `ggml-small.bin` files are excluded from Git to keep the repository lightweight. Download them separately if you want to use those models. If `ggml-tiny.bin` is missing from your checkout, download it using the same table.

Keep the filenames shown above and use the multilingual models for speech in multiple languages.

## Configure Azure Translator

To enable translation, use the key and region from your Azure Translator resource.

| Environment variable | Purpose |
| --- | --- |
| `AZURE_TRANSLATOR_KEY` | Your Azure Translator resource key. If it is missing, the app can still transcribe speech and shows how to enable translation. |
| `AZURE_TRANSLATOR_REGION` | The region of the resource associated with your key. If unset, empty, or whitespace-only, the app defaults to `westus2`. |

For the current PowerShell session, replace the key placeholder and set the region to match your Azure resource. Run the app from the same session.

```powershell
$env:AZURE_TRANSLATOR_KEY = '<your Azure Translator key>'
$env:AZURE_TRANSLATOR_REGION = 'westus2'
```

To save the variables for future sessions under your Windows user account, use `setx`.

```powershell
setx AZURE_TRANSLATOR_KEY "<your Azure Translator key>"
setx AZURE_TRANSLATOR_REGION "westus2"
```

After running `setx`, close and reopen Visual Studio or your terminal so it picks up the new values. Keep your Azure key private and out of version control.

## Build and Run

Run these commands from the repository root.

```powershell
dotnet build Traslate.slnx
dotnet run --project Traslate/Traslate.csproj
```

## Usage

1. Select a microphone, a Whisper model, and your source and target languages.
2. Click **Iniciar grabación** (Start recording) or press **Ctrl+R**. Speak, then click **Detener grabación** (Stop recording) or press **Ctrl+R** again.
3. Use **Copiar** (Copy) next to the text you want to copy, or **Limpiar ambos textos** (Clear both texts) to clear the results.

## Screenshots

<img width="934" height="684" alt="Captura de pantalla 2026-12-05 044428" src="https://github.com/user-attachments/assets/952db491-6e37-49b5-b522-60e0c6c2bec9" />
<img width="970" height="768" alt="Captura de pantalla 2026-12-05 060751" src="https://github.com/user-attachments/assets/d53c5748-f41b-4341-aa08-b5b9524a9577" />
<img width="929" height="679" alt="Captura de pantalla 2026-12-05 064739" src="https://github.com/user-attachments/assets/e42738bd-7bfb-40b4-9465-d7b46b948d44" />
