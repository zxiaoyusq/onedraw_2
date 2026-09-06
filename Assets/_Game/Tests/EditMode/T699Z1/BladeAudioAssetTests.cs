using System;
using NUnit.Framework;
using OneStrokeDemon.Config;
using OneStrokeDemon.Editor;
using OneStrokeDemon.Editor.AssetRegistry;
using UnityEditor;
using UnityEngine;

namespace OneStrokeDemon.Tests.EditMode.T699Z1
{
    /// <summary>不能以“播放次数增加”冒充有声音；实际PCM必须非静音、无裁切并绑定到正确资源。</summary>
    public sealed class BladeAudioAssetTests
    {
        [TestCase("audio_sfx_slash")]
        [TestCase("audio_sfx_hit")]
        [TestCase("audio_sfx_talisman_hit")]
        [TestCase("audio_sfx_armor_break")]
        public void AuthoredClipIsAudibleBoundAndDeterministic(string key)
        {
            var config = AssetRegistryEditorValidator.LoadCanonicalConfig();
            var registry = AssetDatabase.LoadAssetAtPath<AssetRegistrySO>(AssetRegistryPaths.CanonicalRegistry);
            var serialized = new SerializedObject(registry);
            SerializedProperty entries = serialized.FindProperty("entries");
            AudioClip clip = null;
            for (int i = 0; i < entries.arraySize; i++)
            {
                SerializedProperty entry = entries.GetArrayElementAtIndex(i);
                if (entry.FindPropertyRelative("assetKey").stringValue == key)
                    clip = entry.FindPropertyRelative("asset").objectReferenceValue as AudioClip;
            }
            Assert.That(clip, Is.Not.Null);
            Assert.That(AssetDatabase.GetAssetPath(clip), Is.EqualTo(config.GetAsset(key).AddressOrPath));
            Assert.That(clip.channels, Is.EqualTo(1));
            Assert.That(clip.frequency, Is.EqualTo(T699Z1BladeAudioAuthoring.SampleRate));
            var samples = new float[clip.samples];
            Assert.That(clip.GetData(samples, 0), Is.True);
            float[] authored = T699Z1BladeAudioAuthoring.Synthesize(key);
            Assert.That(samples.Length, Is.EqualTo(authored.Length));
            double energy = 0d;
            for (int i = 0; i < samples.Length; i++)
            {
                Assert.That(Math.Abs(samples[i]), Is.LessThan(0.56f));
                Assert.That(samples[i], Is.EqualTo(authored[i]).Within(0.0001f));
                energy += samples[i] * samples[i];
            }
            Assert.That(Math.Sqrt(energy / samples.Length), Is.GreaterThan(0.01d), "必须是实际非静音音频。");
            Assert.That(samples[0], Is.Zero);
            Assert.That(samples[samples.Length - 1], Is.Zero);
            Assert.That(T699Z1BladeAudioAuthoring.Synthesize(key), Is.EqualTo(authored));
        }
    }
}
