using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using OneStrokeDemon.Config;
using OneStrokeDemon.Editor.AssetRegistry;
using UnityEditor;
using UnityEngine;

namespace OneStrokeDemon.Editor
{
    /// <summary>离线生成原创短音效并替换四个静音引用；声学合成参数属于素材作者数据，不进入运行时数值库。</summary>
    public static class T699Z1BladeAudioAuthoring
    {
        public const int SampleRate = 22050;
        private static readonly string[] Keys =
        {
            "audio_sfx_slash", "audio_sfx_hit", "audio_sfx_talisman_hit", "audio_sfx_armor_break"
        };

        [MenuItem("One Stroke Demon/Art/Build T699Z1 Blade Audio")]
        public static void Build()
        {
            var replacements = new Dictionary<string, AudioClip>(StringComparer.Ordinal);
            Directory.CreateDirectory("Assets/_Game/Art/Audio");
            foreach (string key in Keys)
            {
                string path = "Assets/_Game/Art/Audio/" + key + ".wav";
                WriteWave(path, Synthesize(key));
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                var importer = (AudioImporter)AssetImporter.GetAtPath(path);
                importer.forceToMono = true;
                AudioImporterSampleSettings settings = importer.defaultSampleSettings;
                settings.loadType = AudioClipLoadType.DecompressOnLoad;
                settings.compressionFormat = AudioCompressionFormat.PCM;
                importer.defaultSampleSettings = settings;
                importer.SaveAndReimport();
                replacements.Add(key, AssetDatabase.LoadAssetAtPath<AudioClip>(path));
            }
            var registry = AssetDatabase.LoadAssetAtPath<AssetRegistrySO>(AssetRegistryPaths.CanonicalRegistry);
            var entries = new List<AssetRegistryEntry>();
            foreach (AssetRegistryEntry entry in registry.Entries)
                entries.Add(replacements.TryGetValue(entry.AssetKey, out AudioClip clip)
                    ? new AssetRegistryEntry(entry.AssetKey, clip) : entry);
            registry.ReplaceEntriesForEditor(entries);
            EditorUtility.SetDirty(registry);
            AssetDatabase.SaveAssets();
            AssetRegistryEditorValidator.ValidateCanonical();
            Debug.Log("T699Z1_AUDIO_READY clips=4 format=PCM16 rate=22050 registryEntries=" + entries.Count);
        }

        /// <summary>固定种子、平滑包络与去直流处理，保证同输入字节可重建、首尾无点击、峰值留有混音余量。</summary>
        public static float[] Synthesize(string key)
        {
            bool slash = key == "audio_sfx_slash";
            bool hit = key == "audio_sfx_hit";
            bool weak = key == "audio_sfx_talisman_hit";
            bool armor = key == "audio_sfx_armor_break";
            if (!slash && !hit && !weak && !armor) throw new ArgumentException("Unknown blade audio asset.", nameof(key));
            double duration = slash ? 0.18d : hit ? 0.13d : weak ? 0.21d : 0.25d;
            var samples = new float[(int)(duration * SampleRate)];
            uint seed = 6991;
            double low = 0d, sum = 0d;
            for (int i = 0; i < samples.Length; i++)
            {
                double t = i / (double)SampleRate, u = i / (double)(samples.Length - 1);
                seed = unchecked(seed * 1664525u + 1013904223u);
                double noise = seed / (double)uint.MaxValue * 2d - 1d;
                low += 0.12d * (noise - low);
                double attack = Math.Min(1d, t / 0.004d);
                double tail = Math.Min(1d, (duration - t) / 0.018d);
                double value;
                if (slash)
                    value = (noise - low) * Math.Pow(Math.Sin(Math.PI * u), 2d) * (0.3d + 0.7d * u);
                else if (hit)
                    value = attack * (noise * Math.Exp(-t * 75d) * 0.7d +
                        Math.Sin(2d * Math.PI * (160d * t - 300d * t * t)) * Math.Exp(-t * 32d) * 0.55d);
                else if (weak)
                    value = attack * (noise * Math.Exp(-t * 85d) * 0.4d +
                        Math.Sin(2d * Math.PI * 1150d * t) * Math.Exp(-t * 28d) * 0.3d +
                        Math.Sin(2d * Math.PI * 1780d * t) * Math.Exp(-t * 34d) * 0.2d);
                else
                    value = attack * (noise * Math.Exp(-t * 24d) * 0.65d +
                        Math.Sin(2d * Math.PI * 230d * t) * Math.Exp(-t * 24d) * 0.3d +
                        Math.Sin(2d * Math.PI * 1570d * t) * Math.Exp(-t * 32d) * 0.22d);
                samples[i] = (float)(value * tail);
                sum += samples[i];
            }
            double mean = sum / samples.Length, peak = 0d;
            for (int i = 0; i < samples.Length; i++)
            {
                double edge = Math.Min(1d, Math.Min(i, samples.Length - 1 - i) / 48d);
                samples[i] = (float)((samples[i] - mean) * edge);
                peak = Math.Max(peak, Math.Abs(samples[i]));
            }
            for (int i = 0; i < samples.Length; i++) samples[i] = (float)(samples[i] * 0.55d / peak);
            return samples;
        }

        private static void WriteWave(string path, float[] samples)
        {
            using var writer = new BinaryWriter(File.Create(path));
            int bytes = samples.Length * sizeof(short);
            writer.Write(Encoding.ASCII.GetBytes("RIFF")); writer.Write(36 + bytes);
            writer.Write(Encoding.ASCII.GetBytes("WAVEfmt ")); writer.Write(16);
            writer.Write((short)1); writer.Write((short)1); writer.Write(SampleRate);
            writer.Write(SampleRate * 2); writer.Write((short)2); writer.Write((short)16);
            writer.Write(Encoding.ASCII.GetBytes("data")); writer.Write(bytes);
            foreach (float sample in samples) writer.Write((short)Math.Round(sample * short.MaxValue));
        }
    }
}
