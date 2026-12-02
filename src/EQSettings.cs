using System.Collections.Generic;
using System.Xml.Serialization;
using UnityModManagerNet;

namespace ADOFAIEqualizer
{
    public class EQSettings : UnityModManager.ModSettings
    {
        public float[] BandGains = new float[10]
        {
            0f, 0f, 0f, 0f, 0f,
            0f, 0f, 0f, 0f, 0f
        };

        public bool Enabled = true;

        public string LastActivePreset = "";

        // Each preset uses the same index in the name list and all ten gain lists.
        public List<string> PresetNames = new List<string>();
        public List<float> PresetGains0 = new List<float>();
        public List<float> PresetGains1 = new List<float>();
        public List<float> PresetGains2 = new List<float>();
        public List<float> PresetGains3 = new List<float>();
        public List<float> PresetGains4 = new List<float>();
        public List<float> PresetGains5 = new List<float>();
        public List<float> PresetGains6 = new List<float>();
        public List<float> PresetGains7 = new List<float>();
        public List<float> PresetGains8 = new List<float>();
        public List<float> PresetGains9 = new List<float>();

        public int PresetCount => PresetNames.Count;

        public string GetPresetName(int i) => PresetNames[i];

        public float[] GetPresetGains(int i)
        {
            return new float[]
            {
                PresetGains0[i], PresetGains1[i], PresetGains2[i],
                PresetGains3[i], PresetGains4[i], PresetGains5[i],
                PresetGains6[i], PresetGains7[i], PresetGains8[i],
                PresetGains9[i]
            };
        }

        public bool HasPreset(string name) => PresetNames.Contains(name);

        public void SetPreset(string name, float[] gains)
        {
            int i = PresetNames.IndexOf(name);
            if (i >= 0)
            {
                PresetGains0[i] = gains[0]; PresetGains1[i] = gains[1];
                PresetGains2[i] = gains[2]; PresetGains3[i] = gains[3];
                PresetGains4[i] = gains[4]; PresetGains5[i] = gains[5];
                PresetGains6[i] = gains[6]; PresetGains7[i] = gains[7];
                PresetGains8[i] = gains[8]; PresetGains9[i] = gains[9];
            }
            else
            {
                PresetNames.Add(name);
                PresetGains0.Add(gains[0]); PresetGains1.Add(gains[1]);
                PresetGains2.Add(gains[2]); PresetGains3.Add(gains[3]);
                PresetGains4.Add(gains[4]); PresetGains5.Add(gains[5]);
                PresetGains6.Add(gains[6]); PresetGains7.Add(gains[7]);
                PresetGains8.Add(gains[8]); PresetGains9.Add(gains[9]);
            }
        }

        public void RemovePreset(string name)
        {
            int i = PresetNames.IndexOf(name);
            if (i < 0) return;
            PresetNames.RemoveAt(i);
            PresetGains0.RemoveAt(i); PresetGains1.RemoveAt(i);
            PresetGains2.RemoveAt(i); PresetGains3.RemoveAt(i);
            PresetGains4.RemoveAt(i); PresetGains5.RemoveAt(i);
            PresetGains6.RemoveAt(i); PresetGains7.RemoveAt(i);
            PresetGains8.RemoveAt(i); PresetGains9.RemoveAt(i);
        }

        public override void Save(UnityModManager.ModEntry modEntry)
        {
            Save(this, modEntry);
        }
    }
}
