using System;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using NocturneAccess.Core;
using UnityEngine;

namespace NocturneAccess.Speech
{
    /// <summary>
    /// Sounds played through the game's own Unity audio (1.0.3, 18 Dec 2026). The game uses Unity's audio, no middleware, so an
    /// AudioSource of the mod's own mixes with the game's sound and with the earcons. Earcons go through winmm PlaySound, which
    /// plays one sound at a time: a steady cue such as the encounter heartbeat would cut them and be cut by them.
    /// Clips are made in memory from samples. If Unity's audio cannot be used (a method stripped from the game build), the
    /// caller is told (false) and can fall back to the earcon queue.
    /// </summary>
    internal static class UnityAudio
    {
        private static GameObject _host;
        private static AudioSource _source;
        private static bool _failed;

        internal static bool Failed => _failed;

        /// <summary>A mono clip from samples in -1..1, kept alive across scene loads. Null if Unity's audio is not usable.</summary>
        internal static AudioClip MakeClip(string name, float[] samples, int rate)
        {
            if (_failed)
                return null;
            try
            {
                AudioClip clip = AudioClip.Create(name, samples.Length, 1, rate, false);
                clip.SetData(new Il2CppStructArray<float>(samples), 0);
                clip.hideFlags = HideFlags.HideAndDontSave;
                return clip;
            }
            catch (Exception ex)
            {
                Fail($"the clip {name} could not be made: {ex.Message}");
                return null;
            }
        }

        /// <summary>Plays a clip once over whatever is playing. False when Unity's audio is not usable.</summary>
        internal static bool PlayOneShot(AudioClip clip, float volume)
        {
            if (_failed || clip == null)
                return false;
            try
            {
                if (_source == null || _host == null)
                {
                    _host = new GameObject("NocturneAccess audio");
                    UnityEngine.Object.DontDestroyOnLoad(_host);
                    _host.hideFlags = HideFlags.HideAndDontSave;
                    _source = _host.AddComponent<AudioSource>();
                    _source.playOnAwake = false;
                    _source.spatialBlend = 0f;   // 2D: heard the same wherever the listener is
                    Log.Info("[Sound] Unity audio output ready.");
                }
                _source.PlayOneShot(clip, volume);
                return true;
            }
            catch (Exception ex)
            {
                Fail($"a sound could not be played: {ex.Message}");
                return false;
            }
        }

        private static void Fail(string why)
        {
            _failed = true;
            Log.Warn($"[Sound] Unity audio not usable, falling back to the earcon queue: {why}");
        }
    }
}
