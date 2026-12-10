using System;
using System.Runtime.InteropServices;
using System.Text;

// ============================================================
// VoskNative.cs
// Rôle : "pont" entre C# et la bibliothèque native Vosk (libvosk.so,
// placée dans Assets/Plugins/x86_64). Seules 7 fonctions sont utilisées.
// Les textes passés à Vosk doivent être en UTF-8 terminés par un octet 0 :
// la méthode Utf8() s'en charge.
// ============================================================
public static class VoskNative
{
    private const string Library = "vosk";   // = libvosk.so sous Linux

    [DllImport(Library)] public static extern void vosk_set_log_level(int level);
    [DllImport(Library)] public static extern IntPtr vosk_model_new(byte[] modelPath);
    [DllImport(Library)] public static extern void vosk_model_free(IntPtr model);
    [DllImport(Library)] public static extern IntPtr vosk_recognizer_new_grm(IntPtr model, float sampleRate, byte[] grammar);
    [DllImport(Library)] public static extern void vosk_recognizer_free(IntPtr recognizer);
    [DllImport(Library)] public static extern int vosk_recognizer_accept_waveform_s(IntPtr recognizer, short[] data, int length);
    [DllImport(Library)] public static extern IntPtr vosk_recognizer_result(IntPtr recognizer);

    /// <summary>Convertit un texte C# en octets UTF-8 terminés par 0.</summary>
    public static byte[] Utf8(string text)
    {
        byte[] raw = Encoding.UTF8.GetBytes(text);
        byte[] result = new byte[raw.Length + 1];
        Array.Copy(raw, result, raw.Length);
        return result;
    }

    /// <summary>Lit un texte UTF-8 renvoyé par Vosk (pointeur natif).</summary>
    public static string PtrToUtf8(IntPtr pointer)
    {
        if (pointer == IntPtr.Zero) return "";
        int length = 0;
        while (Marshal.ReadByte(pointer, length) != 0) length++;
        byte[] bytes = new byte[length];
        Marshal.Copy(pointer, bytes, 0, length);
        return Encoding.UTF8.GetString(bytes);
    }
}
