using System.IO;
using UnityEngine;

namespace StardewStyleFishing;

internal sealed class PerfectCatch
{
    private readonly FishingSettings settings;
    private AudioSource source;
    private AudioClip chime;
    private float outside;
    internal float Indicator { get; private set; }
    internal bool Eligible => settings.PerfectEnabled && outside <= settings.GracePeriod + 0.000001f;

    internal PerfectCatch(GameObject host, FishingSettings options, BepInEx.Logging.ManualLogSource log)
    {
        settings = options;
        if (!settings.PerfectEnabled || !settings.PerfectSound || settings.SoundVolume <= 0f)
            return;

        try
        {
            // The embedded chime is mono PCM16 at 44.1 kHz with a standard WAV header.
            using var stream = typeof(PerfectCatch).Assembly.GetManifestResourceStream("Audio.Perfect.wav");
            using var reader = new BinaryReader(stream);
            stream.Position = 44;
            var samples = new float[(stream.Length - 44) / 2];
            for (int i = 0; i < samples.Length; i++)
                samples[i] = reader.ReadInt16() / 32768f;
            chime = AudioClip.Create("Perfect Catch", samples.Length, 1, 44100, false);
            chime.SetData(samples, 0);
            source = host.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
        }
        catch (System.Exception e)
        {
            log.LogWarning($"Could not load the perfect catch chime: {e.Message}");
        }
    }

    internal void Reset()
    {
        outside = 0;
        Indicator = Eligible && settings.ShowIndicator ? 1f : 0f;
    }

    internal void Track(bool aligned, float dt)
    {
        if (!aligned) outside += dt;
        if (!Eligible) Indicator = Mathf.MoveTowards(Indicator, 0f, dt / 0.18f);
    }

    internal void Celebrate(bool practice)
    {
        if (!source || !chime) return;
        source.ignoreListenerPause = practice;
        source.PlayOneShot(chime, settings.SoundVolume);
    }

    internal void Destroy()
    {
        if (source) Object.Destroy(source);
        if (chime) Object.Destroy(chime);
    }
}
