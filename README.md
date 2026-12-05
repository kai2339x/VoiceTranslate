# VoiceTranslate

Aplicación de escritorio para Windows que graba voz, la transcribe localmente con Whisper y traduce el texto con Azure AI Translator.

## Requisitos

- Windows, el SDK de .NET 10 o compatible y un micrófono.
- Los modelos multilingües `ggml-tiny.bin`, `ggml-base.bin` y `ggml-small.bin` en `Traslate/Models/`. La compilación copia los archivos disponibles a la carpeta `Models/` junto al ejecutable. `tiny`, `base` y `small` se pueden seleccionar desde la ventana.
- Una conexión a Internet y una clave de un recurso de Azure Translator en la región `westus2` para traducir.

## Compilar y ejecutar

Desde la raíz del repositorio, configura la clave en la sesión de PowerShell y ejecuta la aplicación desde esa misma sesión.

```powershell
$env:AZURE_TRANSLATOR_KEY = '<clave de Azure Translator>'
dotnet build Traslate/Traslate.csproj
dotnet run --project Traslate/Traslate.csproj
```

Sin la clave, la aplicación puede transcribir y muestra cómo habilitar la traducción.

## Uso

1. Selecciona un micrófono, un modelo de Whisper y los idiomas de origen y destino.
2. Pulsa **Iniciar grabación** o **Ctrl+R**. Habla y pulsa **Detener grabación** o **Ctrl+R** de nuevo.
3. Usa **Copiar** junto al texto que necesites o **Limpiar ambos textos** para borrar los resultados.

## Capturas de la versión anterior


<img width="1169" height="924" alt="image" src="https://github.com/user-attachments/assets/0e3b5d27-9b9f-4403-9404-87f643683543" />

<img width="1176" height="931" alt="image" src="https://github.com/user-attachments/assets/d081ef20-f9c5-4bf3-960c-a7cb5cf89ed3" />

<img width="1166" height="923" alt="image" src="https://github.com/user-attachments/assets/4e010cf8-21b0-477a-860c-38af036dd9ec" />
