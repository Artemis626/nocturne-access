using System;
using System.IO;
using System.Runtime.InteropServices;
using MelonLoader.Utils;
using NocturneAccess.Core;

namespace NocturneAccess.Speech
{
    /// <summary>
    /// Optional backend through Prism (https://github.com/ethindp/prism, MPL-2.0): other screen readers
    /// (JAWS, Narrator, ZDSR...) and, when none runs, Windows voices. Used only when prism.dll (64-bit, from the
    /// release zip's dynamic/release/bin) sits beside smt3hd.exe or in UserLibs. Not shipped; untested with
    /// readers other than NVDA (0.0.224).
    ///
    /// Function names and signatures follow prism.h (v0.18.4): __cdecl, C bool is one byte, strings UTF-8.
    /// prism_registry_create_best gives a ready backend (no prism_backend_initialize, as in Prism's own example).
    /// Speech may stop when a backend is freed, so it is freed only at shutdown.
    /// </summary>
    internal sealed class PrismBackend : ISpeechBackend
    {
        private const string DllName = "prism.dll";
        private const int PrismOk = 0;
        private const ulong IsScreenReaderFeature = 1UL << 56; // PRISM_BACKEND_IS_SCREEN_READER

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate IntPtr InitFn(IntPtr config);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void PtrFn(IntPtr ptr);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate IntPtr PtrToPtrFn(IntPtr ptr);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate ulong FeaturesFn(IntPtr backend);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int ErrorFn(IntPtr backend);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int SpeakFn(IntPtr backend, [MarshalAs(UnmanagedType.LPUTF8Str)] string text, [MarshalAs(UnmanagedType.I1)] bool interrupt);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int BrailleFn(IntPtr backend, [MarshalAs(UnmanagedType.LPUTF8Str)] string text);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate IntPtr ErrorStringFn(int error);

        private readonly PtrFn _shutdown;
        private readonly PtrFn _free;
        private readonly SpeakFn _speak;
        private readonly BrailleFn _braille;
        private readonly ErrorFn _stop;
        private readonly ErrorStringFn _errorString;
        private readonly IntPtr _context;
        private readonly IntPtr _backend;
        private bool _brailleRefused;
        private int _lastError = PrismOk;

        public string Name { get; }

        /// <summary>The backend Prism chose, as Prism names it (for example "JAWS", "SAPI").</summary>
        internal string Voice { get; }

        /// <summary>True when Prism chose a screen reader, false for a Windows voice.</summary>
        internal bool IsScreenReader { get; }

        internal string DllPath { get; }

        // Prism keeps the chosen backend; there is no cheap "is it running" test for every backend.
        public bool IsAvailable => true;

        private PrismBackend(string path, IntPtr library)
        {
            DllPath = path;
            InitFn init = GetExport<InitFn>(library, "prism_init");
            _shutdown = GetExport<PtrFn>(library, "prism_shutdown");
            PtrToPtrFn createBest = GetExport<PtrToPtrFn>(library, "prism_registry_create_best");
            PtrToPtrFn backendName = GetExport<PtrToPtrFn>(library, "prism_backend_name");
            FeaturesFn features = GetExport<FeaturesFn>(library, "prism_backend_get_features");
            _free = GetExport<PtrFn>(library, "prism_backend_free");
            _speak = GetExport<SpeakFn>(library, "prism_backend_speak");
            _braille = GetExport<BrailleFn>(library, "prism_backend_braille");
            _stop = GetExport<ErrorFn>(library, "prism_backend_stop");
            _errorString = GetExport<ErrorStringFn>(library, "prism_error_string");

            _context = init(IntPtr.Zero);
            if (_context == IntPtr.Zero)
                throw new InvalidOperationException("prism_init returned no context");

            _backend = createBest(_context);
            if (_backend == IntPtr.Zero)
            {
                _shutdown(_context);
                throw new InvalidOperationException("Prism found no speech backend");
            }

            IntPtr namePtr = backendName(_backend);
            Voice = namePtr == IntPtr.Zero ? "unknown" : Marshal.PtrToStringUTF8(namePtr);
            IsScreenReader = (features(_backend) & IsScreenReaderFeature) != 0;
            Name = "Prism (" + Voice + ")";
        }

        /// <summary>Loads Prism and picks its best backend. Returns null if prism.dll is missing or unusable.</summary>
        internal static PrismBackend TryCreate()
        {
            foreach (string dir in new[] { MelonEnvironment.GameRootDirectory, MelonEnvironment.UserLibsDirectory })
            {
                string path = Path.Combine(dir, DllName);
                if (!File.Exists(path))
                    continue;

                if (!NativeLibrary.TryLoad(path, out IntPtr library))
                {
                    Log.Warn($"Could not load {path}. It must be the 64-bit prism.dll (dynamic/release/bin in Prism's release zip).");
                    continue;
                }

                try
                {
                    PrismBackend prism = new PrismBackend(path, library);
                    Log.Info($"Prism chose {prism.Voice} ({(prism.IsScreenReader ? "screen reader" : "Windows voice")}).");
                    return prism;
                }
                catch (EntryPointNotFoundException ex)
                {
                    Log.Warn($"{path} is missing an expected function: {ex.Message}");
                }
                catch (InvalidOperationException ex)
                {
                    Log.Warn($"Prism: {ex.Message}.");
                }
            }

            return null;
        }

        public bool Speak(string text, bool interrupt)
        {
            int err = _speak(_backend, text, interrupt);
            if (err != PrismOk && err != _lastError)
                Log.Warn($"Prism speak failed: {ErrorText(err)}");
            _lastError = err;
            return err == PrismOk;
        }

        public void Stop() => _stop(_backend);

        public void Braille(string text)
        {
            if (_brailleRefused)
                return;
            int err = _braille(_backend, text);
            if (err != PrismOk)
            {
                // Windows voices have no braille: stop asking after the first refusal.
                _brailleRefused = true;
                Log.Info($"Prism braille not used: {ErrorText(err)}");
            }
        }

        public void Shutdown()
        {
            _free(_backend);
            _shutdown(_context);
        }

        private string ErrorText(int err)
        {
            IntPtr p = _errorString(err);
            return p == IntPtr.Zero ? "error " + err : Marshal.PtrToStringUTF8(p);
        }

        private static T GetExport<T>(IntPtr library, string name) where T : Delegate
            => Marshal.GetDelegateForFunctionPointer<T>(NativeLibrary.GetExport(library, name));
    }
}
