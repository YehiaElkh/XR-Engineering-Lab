using System;
using UnityEngine;

// ============================================================
// MicrophoneInput.cs
// Rôle : capturer le microphone du PC (classe Unity "Microphone")
// et envoyer l'audio par petits morceaux (PCM 16 bits, 16 kHz, mono)
// à qui s'abonne à OnAudioChunk (ici VoiceCommandRecognizer).
// Il détecte aussi le périphérique et mesure le niveau sonore.
// ============================================================
public class MicrophoneInput : MonoBehaviour
{
    [Header("Réglages")]
    public int deviceIndex = 0;           // 0 = premier micro de la liste
    public int targetSampleRate = 16000;  // fréquence attendue par Vosk

    /// <summary>Reçoit des morceaux audio prêts pour la reconnaissance.</summary>
    public event Action<short[]> OnAudioChunk;

    public string DeviceName { get; private set; } = "";
    public string StatusMessage { get; private set; } = "Micro non démarré";
    public float Level { get; private set; }          // 0 à 1 (niveau sonore)

    private AudioClip clip;
    private int lastPosition;

    private void Start()
    {
        StartMicrophone();
    }

    public void StartMicrophone()
    {
        string[] devices = Microphone.devices;
        if (devices.Length == 0)
        {
            StatusMessage = "ERREUR : aucun micro détecté";
            return;
        }

        deviceIndex = Mathf.Clamp(deviceIndex, 0, devices.Length - 1);
        DeviceName = devices[deviceIndex];

        int minFrequency, maxFrequency;
        Microphone.GetDeviceCaps(DeviceName, out minFrequency, out maxFrequency);
        int frequency = targetSampleRate;
        if (minFrequency != 0 || maxFrequency != 0)
        {
            frequency = Mathf.Clamp(targetSampleRate, minFrequency, maxFrequency);
        }

        clip = Microphone.Start(DeviceName, true, 10, frequency);   // boucle de 10 s
        lastPosition = 0;
        StatusMessage = "Micro actif : " + DeviceName;
    }

    private void Update()
    {
        if (clip == null) return;

        if (!Microphone.IsRecording(DeviceName))
        {
            StatusMessage = "ERREUR : le micro s'est arrêté";
            return;
        }

        int position = Microphone.GetPosition(DeviceName);
        if (position < 0 || position == lastPosition) return;

        if (position > lastPosition)
        {
            ReadSegment(lastPosition, position - lastPosition);
        }
        else
        {
            // La boucle de 10 s est revenue au début
            ReadSegment(lastPosition, clip.samples - lastPosition);
            ReadSegment(0, position);
        }
        lastPosition = position;
    }

    private void ReadSegment(int start, int count)
    {
        if (count <= 0) return;

        float[] samples = new float[count * clip.channels];
        clip.GetData(samples, start);

        // Niveau sonore (RMS)
        float sum = 0f;
        for (int i = 0; i < samples.Length; i++) sum += samples[i] * samples[i];
        float rms = Mathf.Sqrt(sum / samples.Length);
        Level = Mathf.Lerp(Level, Mathf.Clamp01(rms * 10f), 0.5f);

        if (OnAudioChunk != null) OnAudioChunk(ConvertToPcm16(samples, clip.frequency));
    }

    // float (-1..1) -> short (-32768..32767), avec rééchantillonnage si besoin
    private short[] ConvertToPcm16(float[] samples, int sourceRate)
    {
        if (sourceRate == targetSampleRate)
        {
            short[] direct = new short[samples.Length];
            for (int i = 0; i < samples.Length; i++)
            {
                direct[i] = (short)(Mathf.Clamp(samples[i], -1f, 1f) * 32767f);
            }
            return direct;
        }

        float ratio = (float)sourceRate / targetSampleRate;
        int outputCount = Mathf.FloorToInt(samples.Length / ratio);
        short[] result = new short[outputCount];
        for (int i = 0; i < outputCount; i++)
        {
            float sourcePosition = i * ratio;
            int index0 = (int)sourcePosition;
            int index1 = Mathf.Min(index0 + 1, samples.Length - 1);
            float value = Mathf.Lerp(samples[index0], samples[index1], sourcePosition - index0);
            result[i] = (short)(Mathf.Clamp(value, -1f, 1f) * 32767f);
        }
        return result;
    }

    private void OnDestroy()
    {
        if (!string.IsNullOrEmpty(DeviceName) && Microphone.IsRecording(DeviceName))
        {
            Microphone.End(DeviceName);
        }
    }
}
