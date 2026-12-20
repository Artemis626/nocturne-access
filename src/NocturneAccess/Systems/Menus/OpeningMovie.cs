using System;
using System.Diagnostics;
using Il2Cpp;
using NocturneAccess.Core;
using NocturneAccess.Speech;
using NocturneAccess.Systems.Navigation;

namespace NocturneAccess.Systems.Menus
{
    /// <summary>
    /// The opening movie before the title menu (0.0.237; Artemis626, 5 Dec 2026: the screens before the main menu were silent; an early
    /// attempt at the splash screen failed because the game draws it behind the movie). The game plays its movies through Unity's
    /// VideoPlayer, kept in mviManager.video (proxy; the title's own titleMovePlayCheck is protected code, not readable offline).
    /// When a movie starts playing while no save is loaded (WhereAmI.GameLoaded: field 0 on the title and load screens; story movies
    /// play only in a loaded game), Artemis626's line is said once for that playback: the title replays the movie when left idle.
    /// </summary>
    internal static class OpeningMovie
    {
        private const string Tag = "[Movie]";
        private const long PollMs = 250;
        internal const string Line = "Opening movie, followed by title screen: press Enter to skip the movie, then press Enter again to access the main menu.";

        private static readonly Stopwatch Clock = Stopwatch.StartNew();
        private static long _nextPoll;
        private static bool _playing;
        private static bool _said;
        private static int _errors;

        internal static void Tick()
        {
            long now = Clock.ElapsedMilliseconds;
            if (now < _nextPoll || _errors > 3)
                return;
            _nextPoll = now + PollMs;
            try
            {
                UnityEngine.Video.VideoPlayer video = mviManager.video;
                bool playing = video != null && video.isPlaying;
                if (playing == _playing)
                    return;
                _playing = playing;
                if (!playing)
                {
                    Log.Detail($"{Tag} Stopped.");
                    return;
                }
                bool title = !WhereAmI.GameLoaded;
                Log.Detail($"{Tag} Playing (movie {mviManager.PlayingNo}, {(title ? "no save loaded: the opening" : "in a game: not said")}).");
                if (title && !_said)
                {
                    _said = true;   // 0.0.241: once per run (Artemis626: said four times; logo videos 23, 18 and movie 13 twice each count as a start)
                    // 1.0.3 (Artemis626, 18 Dec 2026): a setting silences it, off by default.
                    if (Config.OpeningMovieLineOff.Value)
                    {
                        Log.Detail($"{Tag} Line not said (OpeningMovieLineOff).");
                        return;
                    }
                    SpeechManager.Say(Line, interrupt: true, force: true);
                    RepeatBuffer.Record(Line);
                }
            }
            catch (Exception ex)
            {
                if (++_errors <= 3)
                    Log.Error($"{Tag} {ex.Message}");
            }
        }
    }
}
