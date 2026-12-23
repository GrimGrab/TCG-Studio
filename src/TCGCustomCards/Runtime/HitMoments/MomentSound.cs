using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace TCGCustomCards.Runtime.HitMoments
{
    /// <summary>
    /// The hit moments' sounds: the recordings TCG Studio's Hit moments page plays too (assets/moments, made by
    /// tools/moment-sounds). Each has its build-up and the hit where <see cref="MomentInfo"/> says.
    /// </summary>
    internal static class MomentSound
    {
        private const int WavHeader = 44; // render.html writes them: 16-bit mono
        private const int Rate = 44100;

        private static readonly Dictionary<MomentKind, AudioClip> Clips = new Dictionary<MomentKind, AudioClip>(); // null = couldn't be read
        private static AudioSource _source;

        /// <summary>Reads the recording before it's needed.</summary>
        public static void Prepare(MomentKind kind)
        {
            if (Clips.ContainsKey(kind)) return;
            Clips[kind] = null;
            string file = MomentInfo.Of(kind).Id;
            try
            {
                using (var s = typeof(MomentSound).Assembly.GetManifestResourceStream($"TCGCustomCards.moment.{file}.wav"))
                using (var m = new MemoryStream())
                {
                    s.CopyTo(m);
                    var wav = m.ToArray();
                    int samples = (wav.Length - WavHeader) / 2;
                    var data = new float[samples * 2]; // both ears in full: one channel may be played softer
                    for (int i = 0; i < samples; i++) data[i * 2] = data[i * 2 + 1] = BitConverter.ToInt16(wav, WavHeader + i * 2) / 32768f;
                    var clip = AudioClip.Create("TCGCC moment " + file, samples, 2, Rate, false);
                    clip.hideFlags = HideFlags.DontUnloadUnusedAsset;
                    clip.SetData(data, 0);
                    Clips[kind] = clip;
                }
            }
            catch (Exception e)
            {
                Plugin.Log.LogError($"Hit moments: the sound of {kind} could not be read, it stays silent: {e.Message}");
            }
        }

        public static void Play(MomentKind kind, float speed)
        {
            Prepare(kind);
            if (Clips[kind] == null) return;
            if (_source == null)
            {
                var go = new GameObject("TCGCC moment sound") { hideFlags = HideFlags.HideAndDontSave };
                UnityEngine.Object.DontDestroyOnLoad(go);
                _source = go.AddComponent<AudioSource>();
                _source.playOnAwake = false;
                _source.spatialBlend = 0f;
                _source.bypassEffects = _source.bypassListenerEffects = _source.bypassReverbZones = true;
            }
            _source.clip = Clips[kind];
            _source.time = 0f;
            _source.pitch = speed; // stays in step with the picture
            // As loud as on Studio's page: with the game's slider in it (squared) the moment came out at a third of that.
            _source.volume = SoundManager.SFXVolume > 0f ? Plugin.HitVolume.Value : 0f;
            QuietGameChime();
            _source.Play();
        }

        /// <summary>The game's own "new card" / "valuable card" sound starts together with the build-up and would give the card away.</summary>
        private static void QuietGameChime()
        {
            var game = Core.GameScene.Existing<SoundManager>();
            if (game == null) return;
            foreach (var s in game.m_AudioSrcList)
                if (s != null && s.isPlaying && s.clip != null && s.time < 0.1f && (s.clip.name == "SFX_FinalizeCard" || s.clip.name == "SFX_CardReveal0")) s.Stop();
        }

        /// <summary>To this moment of the recording.</summary>
        public static void SkipTo(float seconds)
        {
            if (_source != null && _source.isPlaying && seconds < _source.clip.length) _source.time = seconds;
        }

        public static void Stop() { if (_source != null) _source.Stop(); }
    }
}
