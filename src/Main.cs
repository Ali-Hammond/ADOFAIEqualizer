using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;
using UnityModManagerNet;

namespace ADOFAIEqualizer
{
    internal static class Main
    {
        public static UnityModManager.ModEntry ModEntry { get; private set; }
        public static EQSettings Settings { get; private set; }

        private static Harmony _harmony;

        private static readonly float SliderWidth = 260f;
        private static readonly float LabelWidth = 90f;
        private static readonly float FreqWidth = 52f;
        private static readonly float ValueWidth = 54f;

        private static string _activePresetName = null;
        private static string _customPresetNameInput = "";
        private static Vector2 _customPresetScroll = Vector2.zero;

        private static readonly Dictionary<string, float[]> BuiltinPresets = new Dictionary<string, float[]>
        {
            ["Bass Boost"]      = new float[] {  4f,  6f,  3f,  0f,  0f,  0f,  0f,  0f,  0f,  0f },
            ["Extra Bass"]      = new float[] {  7f,  9f,  5f,  1f,  0f,  0f, -1f, -1f,  0f,  0f },
            ["Bass-aholic"]     = new float[] { 12f, 12f,  8f,  3f,  0f, -1f, -2f, -2f, -1f, -1f },
            ["Flat"]            = new float[] {  0f,  0f,  0f,  0f,  0f,  0f,  0f,  0f,  0f,  0f },
            ["Warm"]            = new float[] {  3f,  4f,  2f,  1f,  0f, -1f, -2f, -2f, -1f,  0f },
            ["V-Shape"]         = new float[] {  5f,  4f,  1f, -2f, -3f, -1f,  2f,  4f,  4f,  3f },
            ["Presence Boost"]  = new float[] {  0f,  0f,  0f,  1f,  2f,  5f,  4f,  2f,  1f,  0f },
            ["Air"]             = new float[] {  0f,  0f,  0f,  0f,  0f,  1f,  3f,  6f,  8f,  7f },
            ["Crisp"]           = new float[] { -1f,  0f,  0f,  0f,  2f,  4f,  6f,  5f,  4f,  3f },
            ["Loudness"]        = new float[] {  6f,  5f,  2f,  0f,  0f,  1f,  2f,  3f,  4f,  3f },
            ["Sub Rumble"]      = new float[] { 12f,  7f,  2f, -1f, -2f, -2f, -2f, -2f, -2f, -2f },
            ["Telephone"]       = new float[] { -8f, -6f,  0f,  5f,  6f,  5f,  0f, -6f, -8f, -8f },
        };

        private static readonly (string category, string[] presets)[] PresetCategories =
        {
            ("Bass Boosts",     new[] { "Bass Boost", "Extra Bass", "Bass-aholic" }),
            ("Balanced",        new[] { "Flat", "Warm", "V-Shape" }),
            ("Treble / Bright", new[] { "Presence Boost", "Air", "Crisp" }),
            ("Fun / Extreme",   new[] { "Loudness", "Sub Rumble", "Telephone" }),
        };

        internal static bool Load(UnityModManager.ModEntry modEntry)
        {
            ModEntry = modEntry;
            Settings = UnityModManager.ModSettings.Load<EQSettings>(modEntry);

            _activePresetName = string.IsNullOrEmpty(Settings.LastActivePreset)
                ? null
                : Settings.LastActivePreset;

            EQController.SetGains(Settings.BandGains);

            _harmony = new Harmony(modEntry.Info.Id);
            _harmony.PatchAll();

            modEntry.OnToggle  = OnToggle;
            modEntry.OnGUI     = OnGUI;
            modEntry.OnSaveGUI = OnSaveGUI;

            modEntry.Logger.Log("ADOFAI Equalizer loaded.");
            return true;
        }

        private static bool OnToggle(UnityModManager.ModEntry modEntry, bool value)
        {
            Settings.Enabled = value;
            EQController.ApplyEnabledState();
            return true;
        }

        private static void OnSaveGUI(UnityModManager.ModEntry modEntry)
        {
            Settings.LastActivePreset = _activePresetName ?? "";
            Settings.Save(modEntry);
        }

        private static void OnGUI(UnityModManager.ModEntry modEntry)
        {
            GUILayout.BeginVertical();
            GUILayout.Space(6f);

            DrawBuiltinPresets();
            GUILayout.Space(8f);

            DrawCustomPresets();
            GUILayout.Space(8f);

            DrawBandSliders();

            GUILayout.Space(4f);
            GUILayout.EndVertical();
        }

        private static void DrawBuiltinPresets()
        {
            GUILayout.Label("<b>--- Built-in Presets ---</b>", RichLabel());
            GUILayout.Space(4f);

            foreach (var (category, presets) in PresetCategories)
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label(category + ":", GUILayout.Width(110f));

                foreach (string name in presets)
                {
                    bool isActive = _activePresetName == name;
                    if (GUILayout.Button(name, isActive ? ActiveButtonStyle() : GUI.skin.button, GUILayout.Width(110f)))
                        ApplyPreset(name, BuiltinPresets[name]);
                }

                GUILayout.EndHorizontal();
                GUILayout.Space(2f);
            }
        }

        private static void DrawCustomPresets()
        {
            GUILayout.Label("<b>--- Custom Presets ---</b>", RichLabel());
            GUILayout.Space(4f);

            if (Settings.PresetCount == 0)
            {
                GUILayout.Label("<color=#888888>No custom presets saved yet.</color>", RichLabel());
            }
            else
            {
                _customPresetScroll = GUILayout.BeginScrollView(
                    _customPresetScroll, GUILayout.MaxHeight(90f));

                string toDelete = null;
                int perRow = 0;
                GUILayout.BeginHorizontal();

                for (int i = 0; i < Settings.PresetCount; i++)
                {
                    string name = Settings.GetPresetName(i);
                    bool isActive = _activePresetName == name;

                    if (GUILayout.Button(name, isActive ? ActiveButtonStyle() : GUI.skin.button, GUILayout.Width(110f)))
                        ApplyPreset(name, Settings.GetPresetGains(i));

                    GUIStyle delStyle = new GUIStyle(GUI.skin.button);
                    delStyle.normal.textColor = new Color(1f, 0.4f, 0.4f);
                    if (GUILayout.Button("x", delStyle, GUILayout.Width(26f)))
                        toDelete = name;

                    GUILayout.Space(8f);
                    perRow++;

                    if (perRow % 3 == 0)
                    {
                        GUILayout.EndHorizontal();
                        GUILayout.Space(2f);
                        GUILayout.BeginHorizontal();
                    }
                }

                GUILayout.EndHorizontal();
                GUILayout.EndScrollView();

                if (toDelete != null)
                {
                    Settings.RemovePreset(toDelete);
                    if (_activePresetName == toDelete)
                        _activePresetName = null;
                    Settings.LastActivePreset = _activePresetName ?? "";
                    Settings.Save(ModEntry);
                }
            }

            GUILayout.Space(4f);
            GUILayout.BeginHorizontal();
            GUILayout.Label("Name:", GUILayout.Width(42f));
            _customPresetNameInput = GUILayout.TextField(_customPresetNameInput, GUILayout.Width(180f));

            GUI.enabled = !string.IsNullOrWhiteSpace(_customPresetNameInput);
            if (GUILayout.Button("Save Current", GUILayout.Width(100f)))
            {
                string trimmed = _customPresetNameInput.Trim();
                Settings.SetPreset(trimmed, Settings.BandGains);
                _activePresetName = trimmed;
                Settings.LastActivePreset = trimmed;
                _customPresetNameInput = "";
                Settings.Save(ModEntry);
            }
            GUI.enabled = true;
            GUILayout.EndHorizontal();
        }

        private static void DrawBandSliders()
        {
            GUILayout.Label("<b>--- EQ Bands ---</b>", RichLabel());
            GUILayout.Space(4f);

            for (int i = 0; i < 10; i++)
            {
                GUILayout.BeginHorizontal();

                GUILayout.Label(EQController.BandLabels[i], GUILayout.Width(LabelWidth));

                float freq = EQController.BandFrequencies[i];
                string freqLabel = freq >= 1000f ? $"{freq / 1000f:0.#}kHz" : $"{freq:0}Hz";
                GUILayout.Label($"<color=#888888>{freqLabel}</color>", RichLabel(), GUILayout.Width(FreqWidth));

                float newVal = GUILayout.HorizontalSlider(
                    Settings.BandGains[i], -12f, 12f,
                    GUILayout.Width(SliderWidth));

                if (Mathf.Abs(newVal) < 0.15f) newVal = 0f;

                if (!Mathf.Approximately(newVal, Settings.BandGains[i]))
                {
                    Settings.BandGains[i] = newVal;
                    EQController.SetGains(Settings.BandGains);
                    _activePresetName = null;
                    Settings.LastActivePreset = "";
                }

                string sign   = newVal > 0f    ? "+" : "";
                string colour = newVal > 0.1f  ? "#66ff66"
                              : newVal < -0.1f ? "#ff6666"
                              : "#888888";
                GUILayout.Label(
                    $"<color={colour}><b>{sign}{newVal:0.0} dB</b></color>",
                    RichLabel(), GUILayout.Width(ValueWidth));

                GUILayout.EndHorizontal();
                GUILayout.Space(2f);
            }

            GUILayout.Space(8f);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Reset All Bands", GUILayout.Width(140f)))
                ApplyPreset("Flat", BuiltinPresets["Flat"]);
            GUILayout.EndHorizontal();
        }

        private static void ApplyPreset(string name, float[] gains)
        {
            for (int i = 0; i < 10; i++)
            {
                Settings.BandGains[i] = gains[i];
            }
            EQController.SetGains(Settings.BandGains);
            _activePresetName = name;
            Settings.LastActivePreset = name;
            Settings.Save(ModEntry);
        }

        private static GUIStyle RichLabel()
        {
            var s = new GUIStyle(GUI.skin.label);
            s.richText = true;
            return s;
        }

        private static GUIStyle ActiveButtonStyle()
        {
            var s = new GUIStyle(GUI.skin.button);
            s.normal.textColor = new Color(1f, 0.85f, 0.3f);
            s.hover.textColor  = new Color(1f, 0.85f, 0.3f);
            s.fontStyle = FontStyle.Bold;
            return s;
        }
    }
}
