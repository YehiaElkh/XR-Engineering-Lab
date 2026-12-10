using System;
using System.Collections.Concurrent;
using System.IO;
using System.Text;
using System.Threading;
using UnityEngine;

// ============================================================
// VoiceCommandRecognizer.cs
// Rôle : reconnaître les mots-clés "Démarrer", "Arrêter", "Urgence"
// avec Vosk (hors ligne, compatible Linux) et envoyer la commande
// correspondante au CommandDispatcher.
//
// Fonctionnement :
//  1. MicrophoneInput envoie des morceaux d'audio (thread principal).
//  2. Un thread de travail (VoskWorker) les donne à Vosk, pour ne pas
//     ralentir le jeu. Vosk est limité à une grammaire de 3 mots.
//  3. Les résultats reviennent au thread principal (Update), qui
//     transforme le mot reconnu en commande.
//
// Prérequis : Assets/Plugins/x86_64/libvosk.so et le modèle français
// dans Assets/StreamingAssets/vosk-model-small-fr-0.22
// ============================================================
public class VoiceCommandRecognizer : MonoBehaviour
{
    [Serializable]
    private class VoskResult
    {
        public string text;
    }

    [Header("Références")]
    public CommandDispatcher dispatcher;
    public MicrophoneInput microphone;

    [Header("Réglages")]
    public string modelFolderName = "vosk-model-small-fr-0.22";
    public float cooldownSeconds = 1.0f;   // évite les doubles déclenchements

    // Lus par le HUD
    public string StatusMessage { get { return status; } }
    public string LastHeardText { get; private set; } = "-";
    public string LastCommandText { get; private set; } = "-";

    private volatile string status = "Initialisation...";
    private volatile bool recognizerReady;
    private volatile bool stopRequested;
    private Thread workerThread;
    private readonly ConcurrentQueue<short[]> audioQueue = new ConcurrentQueue<short[]>();
    private readonly ConcurrentQueue<string> resultQueue = new ConcurrentQueue<string>();
    private float lastCommandTime = -10f;

    private void Start()
    {
        if (microphone != null) microphone.OnAudioChunk += OnAudioChunk;

        string modelPath = Path.Combine(Application.streamingAssetsPath, modelFolderName);
        workerThread = new Thread(() => WorkerLoop(modelPath));
        workerThread.IsBackground = true;
        workerThread.Name = "VoskWorker";
        workerThread.Start();
    }

    private void OnAudioChunk(short[] chunk)
    {
        if (!recognizerReady) return;
        if (audioQueue.Count > 100) return;   // sécurité : on évite un retard qui grossit
        audioQueue.Enqueue(chunk);
    }

    // ---------------- Thread de travail ----------------
    private void WorkerLoop(string modelPath)
    {
        IntPtr model = IntPtr.Zero;
        IntPtr recognizer = IntPtr.Zero;
        try
        {
            if (!Directory.Exists(modelPath))
            {
                status = "ERREUR : modèle introuvable (" + modelPath + ")";
                return;
            }

            VoskNative.vosk_set_log_level(-1);
            status = "Chargement du modèle Vosk...";
            model = VoskNative.vosk_model_new(VoskNative.Utf8(modelPath));
            if (model == IntPtr.Zero)
            {
                status = "ERREUR : modèle Vosk invalide";
                return;
            }

            string grammar = "[\"démarrer\", \"arrêter\", \"urgence\", \"[unk]\"]";
            recognizer = VoskNative.vosk_recognizer_new_grm(model, 16000f, VoskNative.Utf8(grammar));
            if (recognizer == IntPtr.Zero)
            {
                status = "ERREUR : création du recognizer impossible";
                return;
            }

            recognizerReady = true;
            status = "Prêt : dites Démarrer / Arrêter / Urgence";

            while (!stopRequested)
            {
                short[] chunk;
                if (audioQueue.TryDequeue(out chunk))
                {
                    int phraseEnded = VoskNative.vosk_recognizer_accept_waveform_s(recognizer, chunk, chunk.Length);
                    if (phraseEnded != 0)
                    {
                        resultQueue.Enqueue(VoskNative.PtrToUtf8(VoskNative.vosk_recognizer_result(recognizer)));
                    }
                }
                else
                {
                    Thread.Sleep(5);
                }
            }
        }
        catch (DllNotFoundException)
        {
            status = "ERREUR : libvosk.so introuvable (Assets/Plugins/x86_64)";
        }
        catch (EntryPointNotFoundException exception)
        {
            status = "ERREUR : fonction Vosk absente (" + exception.Message + ")";
        }
        catch (Exception exception)
        {
            status = "ERREUR : " + exception.Message;
        }
        finally
        {
            recognizerReady = false;
            try
            {
                if (recognizer != IntPtr.Zero) VoskNative.vosk_recognizer_free(recognizer);
                if (model != IntPtr.Zero) VoskNative.vosk_model_free(model);
            }
            catch (Exception) { }
        }
    }

    // ---------------- Thread principal ----------------
    private void Update()
    {
        string json;
        while (resultQueue.TryDequeue(out json))
        {
            HandleResult(json);
        }
    }

    private void HandleResult(string json)
    {
        string text = "";
        try
        {
            VoskResult result = JsonUtility.FromJson<VoskResult>(json);
            if (result != null && result.text != null) text = result.text;
        }
        catch (Exception)
        {
            return;
        }

        if (text.Length == 0) return;
        LastHeardText = text;

        string normalized = RemoveAccents(text.ToLowerInvariant());

        CommandType command;
        if (normalized.Contains("urgence")) command = CommandType.Emergency;   // prioritaire
        else if (normalized.Contains("demarr")) command = CommandType.Start;
        else if (normalized.Contains("arret")) command = CommandType.Stop;
        else return;   // "[unk]" ou autre : ignoré

        // Anti-doublon (sauf urgence : toujours prise en compte)
        if (command != CommandType.Emergency && Time.time - lastCommandTime < cooldownSeconds) return;
        lastCommandTime = Time.time;

        LastCommandText = CommandDispatcher.CommandLabel(command);
        if (dispatcher != null) dispatcher.SendCommand(command, "Voix");
    }

    private static string RemoveAccents(string input)
    {
        StringBuilder builder = new StringBuilder(input.Length);
        foreach (char c in input)
        {
            switch (c)
            {
                case 'é': case 'è': case 'ê': case 'ë': builder.Append('e'); break;
                case 'à': case 'â': case 'ä': builder.Append('a'); break;
                case 'î': case 'ï': builder.Append('i'); break;
                case 'ô': case 'ö': builder.Append('o'); break;
                case 'ù': case 'û': case 'ü': builder.Append('u'); break;
                case 'ç': builder.Append('c'); break;
                default: builder.Append(c); break;
            }
        }
        return builder.ToString();
    }

    private void OnDestroy()
    {
        if (microphone != null) microphone.OnAudioChunk -= OnAudioChunk;
        stopRequested = true;
        if (workerThread != null) workerThread.Join(2000);
    }
}
