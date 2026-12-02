using System;
using System.Collections.Generic;
using UnityEngine;

namespace ADOFAIEqualizer
{
    public class EQController : MonoBehaviour
    {
        // Band center frequencies in Hz
        public static readonly float[] BandFrequencies = new float[]
        {
            60f,    // Sub Bass
            170f,   // Bass
            310f,   // Low Mid
            600f,   // Mid
            1000f,  // High Mid
            3000f,  // Presence
            6000f,  // Treble
            10000f, // Brilliance
            14000f, // Air
            16000f  // Hiss
        };

        public static readonly string[] BandLabels = new string[]
        {
            "Sub Bass", "Bass", "Low Mid", "Mid", "High Mid",
            "Presence", "Treble", "Brilliance", "Air", "Hiss"
        };

        private const int BandCount = 10;
        private const float Q = 1.4f;
        private const float MinGainDb = -12f;
        private const float MaxGainDb = 12f;

        private static readonly HashSet<EQController> Controllers = new HashSet<EQController>();
        private static volatile float[] _gains = new float[BandCount];

        private readonly HashSet<AudioSource> _sources = new HashSet<AudioSource>();
        private readonly HashSet<AudioSource> _bypassedSources = new HashSet<AudioSource>();
        private readonly BiquadState[,] _states = new BiquadState[BandCount, 2];
        private readonly float[,] _coeffs = new float[BandCount, 5];

        private volatile bool _isEnabled;
        private volatile int _sampleRate;
        private int _appliedSampleRate;
        private float[] _appliedGains;
        private bool _hasActiveBands;

        private struct BiquadState
        {
            public float x1, x2, y1, y2;
        }

        internal static void Attach(params AudioSource[] sources)
        {
            foreach (AudioSource source in sources)
            {
                if (source == null)
                    continue;

                var controller = source.GetComponent<EQController>();
                if (controller == null)
                    controller = source.gameObject.AddComponent<EQController>();

                controller.SyncSource(source);
            }
        }

        internal static void SetGains(float[] gains)
        {
            var snapshot = new float[BandCount];
            for (int band = 0; band < BandCount; band++)
                snapshot[band] = Mathf.Clamp(gains[band], MinGainDb, MaxGainDb);

            _gains = snapshot;
        }

        internal static void ApplyEnabledState()
        {
            foreach (EQController controller in Controllers)
                controller.SyncEnabledState();
        }

        private void Awake()
        {
            _sampleRate = AudioSettings.outputSampleRate;
            AudioSettings.OnAudioConfigurationChanged += RefreshSampleRate;
            Controllers.Add(this);
        }

        private void OnDestroy()
        {
            AudioSettings.OnAudioConfigurationChanged -= RefreshSampleRate;
            Controllers.Remove(this);
            RestoreBypass();
        }

        private void RefreshSampleRate(bool deviceWasChanged)
        {
            _sampleRate = AudioSettings.outputSampleRate;
        }

        private void SyncSource(AudioSource source)
        {
            if (_sources.Add(source))
                SyncEnabledState();
        }

        private void SyncEnabledState()
        {
            _isEnabled = Main.Settings.Enabled;
            if (!_isEnabled)
            {
                RestoreBypass();
                return;
            }

            // Several levels ship with their song source set to bypass source effects.
            foreach (AudioSource source in _sources)
            {
                if (source != null && source.bypassEffects)
                {
                    _bypassedSources.Add(source);
                    source.bypassEffects = false;
                }
            }
        }

        private void RestoreBypass()
        {
            foreach (AudioSource source in _bypassedSources)
            {
                if (source != null)
                    source.bypassEffects = true;
            }
            _bypassedSources.Clear();
        }

        // Audio EQ Cookbook peaking filter.
        private void RecalculateCoefficients(float[] gains, int sampleRate)
        {
            _hasActiveBands = false;
            for (int b = 0; b < BandCount; b++)
            {
                float freq = BandFrequencies[b];
                float gainDb = gains[b];
                if (Mathf.Abs(gainDb) <= 0.01f || freq >= sampleRate / 2f)
                    continue;

                _hasActiveBands = true;

                float A = Mathf.Pow(10f, gainDb / 40f);
                float w0 = 2f * Mathf.PI * freq / sampleRate;
                float cosW0 = Mathf.Cos(w0);
                float sinW0 = Mathf.Sin(w0);
                float alpha = sinW0 / (2f * Q);

                float b0 = 1f + alpha * A;
                float b1 = -2f * cosW0;
                float b2 = 1f - alpha * A;
                float a0 = 1f + alpha / A;
                float a1 = -2f * cosW0;
                float a2 = 1f - alpha / A;

                // Normalize by a0
                _coeffs[b, 0] = b0 / a0;
                _coeffs[b, 1] = b1 / a0;
                _coeffs[b, 2] = b2 / a0;
                _coeffs[b, 3] = a1 / a0;
                _coeffs[b, 4] = a2 / a0;
            }

            Array.Clear(_states, 0, _states.Length);
            _appliedGains = gains;
            _appliedSampleRate = sampleRate;
        }

        // Unity calls this on the audio thread with interleaved samples.
        private void OnAudioFilterRead(float[] data, int channels)
        {
            int sampleRate = _sampleRate;
            if (!_isEnabled || channels <= 0 || sampleRate <= 0)
            {
                _appliedGains = null;
                return;
            }

            float[] gains = _gains;
            if (_appliedGains != gains || _appliedSampleRate != sampleRate)
                RecalculateCoefficients(gains, sampleRate);
            if (!_hasActiveBands)
                return;

            int clampedChannels = Mathf.Min(channels, 2);
            for (int b = 0; b < BandCount; b++)
            {
                if (Mathf.Abs(gains[b]) <= 0.01f || BandFrequencies[b] >= sampleRate / 2f)
                    continue;

                float cb0 = _coeffs[b, 0];
                float cb1 = _coeffs[b, 1];
                float cb2 = _coeffs[b, 2];
                float ca1 = _coeffs[b, 3];
                float ca2 = _coeffs[b, 4];

                for (int c = 0; c < clampedChannels; c++)
                {
                    float x1 = _states[b, c].x1;
                    float x2 = _states[b, c].x2;
                    float y1 = _states[b, c].y1;
                    float y2 = _states[b, c].y2;

                    for (int i = c; i < data.Length; i += channels)
                    {
                        float x0 = data[i];
                        float y0 = cb0 * x0 + cb1 * x1 + cb2 * x2
                                             - ca1 * y1 - ca2 * y2;
                        data[i] = y0;
                        x2 = x1;
                        x1 = x0;
                        y2 = y1;
                        y1 = y0;
                    }

                    _states[b, c].x1 = x1;
                    _states[b, c].x2 = x2;
                    _states[b, c].y1 = y1;
                    _states[b, c].y2 = y2;
                }
            }
        }
    }
}
