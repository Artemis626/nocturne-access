using System;
using System.Diagnostics;
using HarmonyLib;
using Il2Cpp;
using Il2Cppdds3GlobalWork_H;
using NocturneAccess.Core;
using NocturneAccess.Speech;
using UnityEngine;

namespace NocturneAccess.Systems.Navigation
{
    /// <summary>
    /// The panic meter as a heartbeat (1.0.3; players' request, Artemis626 18 Dec 2026: a setting, off by default).
    ///
    /// The game's meter, read offline and confirmed by the probe on 18 Dec 2026 (three battles in Shibuya, NG+): walking raises
    /// `dds3GlobalWork.DDS3_GBWK.encountcnt` by 2 to 4 for each stretch walked (`encountkyori` holds the distance), and
    /// `nbEncount.nbEncountCalc` starts a battle when the count reaches `nbEncount.nbGetEncountMax(id)`, a random maximum the
    /// game draws after each battle and keeps (104, 247, 330, 172, 62 in that run). The compass alert (`fld_Npc.fldEADraw`) shows
    /// count x 100 / max as level 0 (up to 33), 1 (up to 66), 2 (above), 4 when the maximum is 0 (no encounters).
    ///
    /// The maximum is taken from the game's own calls (postfix): the mod never calls nbGetEncountMax, which may draw a random
    /// number and change the game's random sequence. The heartbeat plays only while the compass alert is drawn (free movement on a
    /// field with encounters; it stops in battles, menus and scenes) and the player is walking (the count or the distance changed
    /// lately): silent below the alert's first level, then quickening with every step of the count, from one beat in
    /// 1000 ms at a third of the maximum to one in 300 ms at the maximum, and a little louder (Artemis626, 18 Dec 2026: two fixed
    /// speeds, 1100 and 550 ms, were hard to tell apart; each level lasts only 4 to 7 seconds of walking). Fast beats use a
    /// shorter lub-dub so they never overlap.
    /// </summary>
    internal static class EncounterMeter
    {
        private const string Tag = "[Encounter]";
        private const long DrawFreshMs = 500;      // the alert draw runs every frame while the compass shows
        private const long WalkingMs = 900;        // the count or the distance changed this recently: walking
        private const double SlowBeatMs = 1000;        // at the alert's first level (a third of the maximum)
        private const double FastBeatMs = 300;         // at the maximum
        private const double ShortClipBelowMs = 480;   // faster than this: the short lub-dub
        private const float QuietVolume = 0.5f, LoudVolume = 0.7f;
        private const int Rate = 22050;

        private static readonly Stopwatch Clock = Stopwatch.StartNew();
        private static int _max = -1;
        private static long _drawMs = long.MinValue / 2;
        private static int _count = -1;
        private static float _distance = float.NaN;
        private static long _movedMs = long.MinValue / 2;
        private static long _beatMs = long.MinValue / 2;
        private static int _loggedLevel = -1;
        private static bool _failed;
        private static AudioClip _clip, _shortClip;
        private static bool _clipTried;

        internal static void Install()
        {
            Patcher.Postfix("Encounter meter", typeof(nbEncount), nameof(nbEncount.nbGetEncountMax), new[] { typeof(int) },
                AccessTools.Method(typeof(EncounterMeter), nameof(AfterGetMax)));
            Patcher.Postfix("Encounter meter", typeof(fld_Npc), nameof(fld_Npc.fldEADraw), Type.EmptyTypes,
                AccessTools.Method(typeof(EncounterMeter), nameof(AfterAlertDraw)));
        }

        private static void AfterGetMax(int __result) => _max = __result;

        private static void AfterAlertDraw() => _drawMs = Clock.ElapsedMilliseconds;

        /// <summary>The compass alert's level as fld_Npc.fldEADraw computes it: 4 when there is no maximum.</summary>
        internal static int LevelOf(int count, int max)
        {
            if (max <= 0)
                return 4;
            int pct = Math.Min(count, max) * 100 / max;
            return pct > 66 ? 2 : pct > 33 ? 1 : 0;
        }

        internal static void Tick()
        {
            if (_failed)
                return;
            try
            {
                long now = Clock.ElapsedMilliseconds;
                if (!WhereAmI.GameLoaded || now - _drawMs > DrawFreshMs)
                    return;
                var gb = dds3GlobalWork.DDS3_GBWK;
                if (gb == null)
                    return;
                int count = gb.encountcnt;
                float distance = gb.encountkyori;
                if (count != _count || distance != _distance)
                {
                    if (_count >= 0)
                        _movedMs = now;
                    _count = count;
                    _distance = distance;
                }
                int level = LevelOf(count, _max);
                if (level != _loggedLevel)
                {
                    _loggedLevel = level;
                    Log.Detail($"{Tag} Level {level}: count {count} of {_max}.");
                }
                if (!Config.EncounterHeartbeat.Value || (level != 1 && level != 2) || now - _movedMs > WalkingMs
                    || !FieldState.IsExploring)
                    return;
                double danger = Math.Clamp((Math.Min(count, _max) / (double)_max - 1.0 / 3) / (2.0 / 3), 0, 1);
                double interval = SlowBeatMs - (SlowBeatMs - FastBeatMs) * danger;
                if (now - _beatMs < interval)
                    return;
                _beatMs = now;
                Beat(interval < ShortClipBelowMs, QuietVolume + (LoudVolume - QuietVolume) * (float)danger);
            }
            catch (Exception ex)
            {
                _failed = true;
                Log.Warn($"{Tag} heartbeat stopped: {ex.Message}");
            }
        }

        /// <summary>One heartbeat: through Unity's audio when it works, else the earcon queue.</summary>
        internal static void Beat() => Beat(false, QuietVolume);

        private static void Beat(bool fast, float volume)
        {
            if (!_clipTried)
            {
                _clipTried = true;
                _clip = UnityAudio.MakeClip("NocturneAccess heartbeat", BeatSamples(Rate), Rate);
                _shortClip = UnityAudio.MakeClip("NocturneAccess heartbeat fast", BeatSamples(Rate, 250, 110), Rate);
            }
            if (!UnityAudio.PlayOneShot(fast && _shortClip != null ? _shortClip : _clip, volume))
                Earcons.Heartbeat();
        }

        /// <summary>
        /// A soft, low double beat ("lub-dub"), 380 ms: two thumps, the second softer, each a falling low tone with a harmonic an
        /// octave up so small speakers carry it.
        /// </summary>
        internal static float[] BeatSamples(int rate) => BeatSamples(rate, 380, 170);

        /// <summary>The lub-dub in lengthMs, the second thump gapMs after the first (the fast one: 250 and 110).</summary>
        internal static float[] BeatSamples(int rate, int lengthMs, int gapMs)
        {
            int n = rate * lengthMs / 1000;
            var s = new float[n];
            AddThump(s, rate, 0, 1.0);
            AddThump(s, rate, rate * gapMs / 1000, 0.7);
            return s;
        }

        private static void AddThump(float[] s, int rate, int start, double gain)
        {
            int len = rate * 160 / 1000;
            double phase = 0;
            for (int i = 0; i < len && start + i < s.Length; i++)
            {
                double t = (double)i / rate;
                double freq = 52 + 28 * Math.Exp(-t * 25);
                phase += 2 * Math.PI * freq / rate;
                double attack = Math.Min(1.0, t / 0.006);
                double decay = Math.Exp(-t * 22);
                double wave = 0.75 * Math.Sin(phase) + 0.25 * Math.Sin(2 * phase);
                s[start + i] += (float)(0.8 * gain * attack * decay * wave);
            }
        }
    }
}
