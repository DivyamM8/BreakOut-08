using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BreakOut08.Audio;
using BreakOut08.Core;
using BreakOut08.Timer;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BreakOut08.Editor
{
    /// <summary>
    /// Phase 13 one-click setup (BreakOut08 > Phase 13 > Set Up Sound), run with Main open:
    /// - synthesises the sounds no CC0 library had (klaxon, alarm wail, clock chime, helicopter rotor, drips, building,
    ///   underground, computer and generator hums, after-blast drone; Phase 15: heartbeat, respawn sting) into Audio/Generated as WAV files (rewritten
    ///   every run);
    /// - sets import settings for everything in Audio/ (mono; short sounds decompressed, loops compressed);
    /// - creates Config/AudioConfig.asset and fills empty fields from the files in Audio/ (chosen clips are kept);
    /// - adds FootstepAudio to the player prefab and Level/Systems/SoundSystem (with AmbienceMixer) to the scene;
    /// - rebuilds the kit, the props and the building so the machines carry their LoopingSound.
    /// The recorded sounds come from CC0 packs; see Audio/CREDITS.md.
    /// </summary>
    public static class SoundSetupMenu
    {
        private const string AudioFolder = "Assets/_Project/Audio";
        private const string GeneratedFolder = AudioFolder + "/Generated";
        private const string ConfigPath = "Assets/_Project/Config/AudioConfig.asset";
        private const string PlayerPrefabPath = "Assets/_Project/Prefabs/Player/Player.prefab";
        private const int Rate = 44100;

        [MenuItem("BreakOut08/Phase 13/Set Up Sound")]
        private static void SetUp()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (string.IsNullOrEmpty(scene.path))
            {
                Debug.LogError("[SoundSetup] Open and save Main first.");
                return;
            }

            GenerateSounds();
            AssetDatabase.Refresh();
            ApplyImportSettings();
            AudioConfig config = GetOrCreateConfig();
            FillConfig(config);
            AddFootstepsToPlayer();
            EnsureSoundSystem(scene, config);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("[SoundSetup] Sounds generated and imported, AudioConfig filled, footsteps on the player, SoundSystem in the scene.");

            ArchitectureKitBuilder.BuildKit();
            PropKitBuilder.BuildProps();
            BuildingBuilder.BuildBuilding();
        }

        // ---------------------------------------------------------------- Generated sounds

        // All generated sounds are kept low and smooth (no distortion, nothing piercing) and finished with a gentle
        // low-pass filter: the first versions were harsh on the ears (Phase 13 play-test).
        internal static void GenerateSounds()
        {
            BlockoutGeometry.EnsureFolder(GeneratedFolder);
            var random = new System.Random(13);
            Write("Klaxon", Soften(Klaxon(), 3000f));
            Write("Siren_Loop", Soften(Siren(), 3200f));
            Write("Clock_Beep", Soften(Beep(), 2500f));
            Write("Helicopter_Loop", Loopable(Rotor(random, 3f), 0.5f));
            for (int i = 0; i < 3; i++)
                Write($"Drip_{i + 1}", Soften(Drip(1050f - i * 150f), 3000f));
            Write("Building_Hum_Loop", Loopable(Soften(Hum(random, 5f), 600f), 1f));
            Write("Underground_Hum_Loop", Loopable(Rumble(random, 9f), 1f));
            Write("Computer_Hum_Loop", Loopable(Soften(Fan(random, 5f, 0.04f, 60f), 900f), 1f));
            Write("Generator_Loop", Loopable(Soften(Engine(random, 5f), 700f), 1f));
            Write("Ringing", Soften(Aftershock(), 900f));
            Write("Heartbeat_Loop", Soften(Heartbeat(), 400f));
            Write("Respawn_Sting", Soften(RespawnSting(), 1800f));
        }

        /// <summary>
        /// A slow heartbeat (72 beats a minute), each beat a low "lub" and a softer "dub": deep thumps with a quick
        /// pitch drop, no high frequencies. Four beats, exactly one loop long. Plays while health is low (Phase 15).
        /// </summary>
        private static float[] Heartbeat()
        {
            const float beat = 60f / 72f;
            var samples = new float[(int)(beat * 4f * Rate)];
            void Thump(float start, float strength, float pitch)
            {
                int from = (int)(start * Rate);
                double phase = 0;
                for (int i = 0; i < (int)(0.22f * Rate) && from + i < samples.Length; i++)
                {
                    float t = (float)i / Rate;
                    phase += (pitch + 40f * Mathf.Exp(-t / 0.02f)) / Rate;
                    float envelope = Mathf.Clamp01(t / 0.006f) * Mathf.Exp(-t / 0.05f);
                    samples[from + i] += Mathf.Sin((float)(phase * 2.0 * Math.PI)) * envelope * strength;
                }
            }
            for (int b = 0; b < 4; b++)
            {
                Thump(b * beat, 1f, 52f);
                Thump(b * beat + 0.26f, 0.65f, 46f);
            }
            return samples;
        }

        /// <summary>
        /// The respawn sting: a deep thud, then a dark minor chord (A2, C3, E3 with a low A1) swelling in and fading
        /// over about 3 s, slightly detuned so it shimmers.
        /// </summary>
        private static float[] RespawnSting()
        {
            var samples = new float[(int)(3.2f * Rate)];
            float[] notes = { 55f, 110f, 130.81f, 164.81f };
            for (int i = 0; i < samples.Length; i++)
            {
                float t = (float)i / Rate;
                float w = 2f * Mathf.PI * t;
                float chord = 0f;
                foreach (float note in notes)
                    chord += Mathf.Sin(w * note) + 0.5f * Mathf.Sin(w * note * 1.004f) + 0.15f * Mathf.Sin(w * note * 2f);
                float swell = Mathf.Clamp01(t / 0.6f) * Mathf.Exp(-Mathf.Max(0f, t - 0.6f) / 1.1f);
                float thud = Mathf.Sin(w * (45f + 30f * Mathf.Exp(-t / 0.04f))) * Mathf.Exp(-t / 0.18f) * 2.5f;
                samples[i] = chord * 0.25f * swell + thud;
            }
            return samples;
        }

        /// <summary>
        /// Three blasts of a two-tone horn at the original pitch (330 and 392 Hz over 165 Hz), with only mild
        /// saturation so it is loud but not harsh.
        /// </summary>
        private static float[] Klaxon()
        {
            var samples = new float[(int)(2.6f * Rate)];
            for (int i = 0; i < samples.Length; i++)
            {
                float t = (float)i / Rate;
                float cycle = t % 0.85f;
                if (cycle > 0.65f)
                    continue;
                float envelope = Mathf.Clamp01(cycle / 0.03f) * Mathf.Clamp01((0.65f - cycle) / 0.08f);
                float tone = Harmonics(t, 330f, 5) + 0.8f * Harmonics(t, 392f, 5) + 0.5f * Harmonics(t, 165f, 4);
                samples[i] = (float)Math.Tanh(tone * 0.7f) * envelope;
            }
            return samples;
        }

        /// <summary>
        /// The building alarm wail at the original pitch: rising from 550 to 1000 Hz and back every 6 s, smoother than
        /// the first version (gentle harmonics, light saturation). The frequency curve integrates to a whole number of
        /// cycles over the loop, so it loops without a click.
        /// </summary>
        private static float[] Siren()
        {
            const float length = 6f;
            var samples = new float[(int)(length * Rate)];
            double phase = 0;
            for (int i = 0; i < samples.Length; i++)
            {
                float t = (float)i / Rate;
                float frequency = 550f + 450f * (0.5f - 0.5f * Mathf.Cos(2f * Mathf.PI * t / length));
                phase += frequency / Rate;
                float p = (float)(phase % 1.0) * 2f * Mathf.PI;
                float tone = Mathf.Sin(p) + 0.3f * Mathf.Sin(2f * p) + 0.12f * Mathf.Sin(3f * p);
                samples[i] = (float)Math.Tanh(tone * 0.9f);
            }
            return samples;
        }

        /// <summary>A soft two-note chime (880 Hz, then a fifth lower), like a public-address clock.</summary>
        private static float[] Beep()
        {
            var samples = new float[(int)(0.35f * Rate)];
            for (int i = 0; i < samples.Length; i++)
            {
                float t = (float)i / Rate;
                float envelope = Mathf.Clamp01(t / 0.01f) * Mathf.Exp(-t / 0.12f);
                samples[i] = (Mathf.Sin(2f * Mathf.PI * 880f * t) + 0.25f * Mathf.Sin(2f * Mathf.PI * 1760f * t)) * envelope;
            }
            return samples;
        }

        /// <summary>Rotor blades thumping 10 times a second over a low engine whine.</summary>
        private static float[] Rotor(System.Random random, float length)
        {
            var samples = new float[(int)(length * Rate)];
            float low = 0f;
            for (int i = 0; i < samples.Length; i++)
            {
                float t = (float)i / Rate;
                float sinceBlade = t % 0.1f;
                float thump = Mathf.Exp(-sinceBlade / 0.025f);
                low += (Noise(random) - low) * 0.06f;
                float whine = 0.08f * Mathf.Sin(2f * Mathf.PI * 230f * t) + 0.04f * Mathf.Sin(2f * Mathf.PI * 460f * t);
                samples[i] = low * 3f * thump + 0.5f * Mathf.Sin(2f * Mathf.PI * 55f * t) * thump + whine;
            }
            return samples;
        }

        /// <summary>A water drop with two short echoes.</summary>
        private static float[] Drip(float pitch)
        {
            var samples = new float[(int)(0.6f * Rate)];
            foreach ((float delay, float gain) in new[] { (0f, 1f), (0.11f, 0.3f), (0.24f, 0.12f) })
            {
                int start = (int)(delay * Rate);
                double phase = 0;
                for (int i = 0; start + i < samples.Length && i < 0.25f * Rate; i++)
                {
                    float t = (float)i / Rate;
                    float frequency = pitch * (0.6f + 0.4f * Mathf.Exp(-t / 0.02f));
                    phase += frequency / Rate;
                    samples[start + i] += gain * Mathf.Sin((float)(phase % 1.0) * 2f * Mathf.PI) * Mathf.Exp(-t / 0.04f) * Mathf.Clamp01(t / 0.003f);
                }
            }
            return samples;
        }

        /// <summary>A smooth, low electrical hum (50 Hz and two soft harmonics) with a little air.</summary>
        private static float[] Hum(System.Random random, float length)
        {
            var samples = new float[(int)(length * Rate)];
            float air = 0f;
            for (int i = 0; i < samples.Length; i++)
            {
                float t = (float)i / Rate;
                float w = 2f * Mathf.PI * t;
                air += (Noise(random) - air) * 0.02f;
                samples[i] = 0.6f * Mathf.Sin(w * 50f) + 0.25f * Mathf.Sin(w * 100f) + 0.08f * Mathf.Sin(w * 150f) + air * 0.8f;
            }
            return samples;
        }

        /// <summary>A deep rumble with slowly swelling low noise.</summary>
        private static float[] Rumble(System.Random random, float length)
        {
            var samples = new float[(int)(length * Rate)];
            float low = 0f;
            float lower = 0f;
            for (int i = 0; i < samples.Length; i++)
            {
                float t = (float)i / Rate;
                float w = 2f * Mathf.PI * t;
                low += (Noise(random) - low) * 0.01f;
                lower += (low - lower) * 0.01f;
                float swell = 0.75f + 0.25f * Mathf.Sin(w * 0.125f);
                samples[i] = (0.45f * Mathf.Sin(w * 35f) + 0.25f * Mathf.Sin(w * 70f) + lower * 12f) * swell;
            }
            return samples;
        }

        /// <summary>Computer fans and electronics: soft rushing air over a quiet mains tone.</summary>
        private static float[] Fan(System.Random random, float length, float smoothing, float tone)
        {
            var samples = new float[(int)(length * Rate)];
            float air = 0f;
            for (int i = 0; i < samples.Length; i++)
            {
                float t = (float)i / Rate;
                air += (Noise(random) - air) * smoothing;
                samples[i] = air * 2.5f + 0.15f * Mathf.Sin(2f * Mathf.PI * tone * t) + 0.06f * Mathf.Sin(2f * Mathf.PI * tone * 2f * t);
            }
            return samples;
        }

        /// <summary>A diesel generator: a low chugging (25 firings a second) over a rumble.</summary>
        private static float[] Engine(System.Random random, float length)
        {
            var samples = new float[(int)(length * Rate)];
            float low = 0f;
            for (int i = 0; i < samples.Length; i++)
            {
                float t = (float)i / Rate;
                float firing = 0.55f + 0.45f * Mathf.Exp(-(t % 0.04f) / 0.012f);
                low += (Noise(random) - low) * 0.03f;
                samples[i] = (0.5f * Mathf.Sin(2f * Mathf.PI * 50f * t) + 0.3f * Mathf.Sin(2f * Mathf.PI * 25f * t) + low * 4f) * firing;
            }
            return samples;
        }

        /// <summary>Muffled, low after-blast drone that fades away under the Game Over screen (replaces a piercing ring).</summary>
        private static float[] Aftershock()
        {
            var samples = new float[(int)(4f * Rate)];
            for (int i = 0; i < samples.Length; i++)
            {
                float t = (float)i / Rate;
                float w = 2f * Mathf.PI * t;
                samples[i] = (Mathf.Sin(w * 196f) + 0.7f * Mathf.Sin(w * 203f)) * Mathf.Clamp01(t / 0.3f) * Mathf.Exp(-t / 1.4f);
            }
            return samples;
        }

        /// <summary>A tone made of the first few odd and even harmonics with falling strength (no harsh edges).</summary>
        private static float Harmonics(float t, float frequency, int count)
        {
            float sum = 0f;
            for (int h = 1; h <= count; h++)
                sum += Mathf.Sin(2f * Mathf.PI * frequency * h * t) / (h * h * 0.6f + 0.4f);
            return sum;
        }

        /// <summary>Two passes of a one-pole low-pass filter at <paramref name="cutoff"/> Hz, to take the edge off.</summary>
        private static float[] Soften(float[] samples, float cutoff)
        {
            float alpha = 1f - Mathf.Exp(-2f * Mathf.PI * cutoff / Rate);
            for (int pass = 0; pass < 2; pass++)
            {
                float state = 0f;
                for (int i = 0; i < samples.Length; i++)
                {
                    state += (samples[i] - state) * alpha;
                    samples[i] = state;
                }
            }
            return samples;
        }

        /// <summary>Crossfades the last <paramref name="fade"/> seconds into the start, so noisy sounds loop smoothly.</summary>
        private static float[] Loopable(float[] samples, float fade)
        {
            int n = (int)(fade * Rate);
            var result = new float[samples.Length - n];
            Array.Copy(samples, result, result.Length);
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / n;
                result[i] = samples[i] * Mathf.Sqrt(t) + samples[result.Length + i] * Mathf.Sqrt(1f - t);
            }
            return result;
        }

        private static float Square(float cycles) => cycles % 1f < 0.5f ? 1f : -1f;

        private static float Noise(System.Random random) => (float)(random.NextDouble() * 2.0 - 1.0);

        /// <summary>Writes a 16-bit mono WAV, normalised to 90 % of full scale.</summary>
        private static void Write(string soundName, float[] samples)
        {
            float peak = Mathf.Max(1e-6f, samples.Max(sample => Mathf.Abs(sample)));
            float gain = 0.9f / peak;
            string path = Path.Combine(Directory.GetCurrentDirectory(), $"{GeneratedFolder}/{soundName}.wav");
            using (var writer = new BinaryWriter(File.Create(path)))
            {
                int bytes = samples.Length * 2;
                writer.Write("RIFF".ToCharArray());
                writer.Write(36 + bytes);
                writer.Write("WAVEfmt ".ToCharArray());
                writer.Write(16);
                writer.Write((short)1);
                writer.Write((short)1);
                writer.Write(Rate);
                writer.Write(Rate * 2);
                writer.Write((short)2);
                writer.Write((short)16);
                writer.Write("data".ToCharArray());
                writer.Write(bytes);
                foreach (float sample in samples)
                    writer.Write((short)Mathf.Clamp(Mathf.RoundToInt(sample * gain * 32767f), -32768, 32767));
            }
        }

        // ---------------------------------------------------------------- Import and config

        internal static void ApplyImportSettings()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] { AudioFolder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var importer = (AudioImporter)AssetImporter.GetAtPath(path);
                bool loop = path.Contains("/Loops/") || path.Contains("_Loop");
                AudioImporterSampleSettings settings = importer.defaultSampleSettings;
                settings.loadType = loop ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
                settings.compressionFormat = AudioCompressionFormat.Vorbis;
                settings.quality = loop ? 0.6f : 0.8f;
                importer.defaultSampleSettings = settings;
                importer.forceToMono = true;
                importer.loadInBackground = loop;
                importer.SaveAndReimport();
            }
        }

        internal static AudioConfig GetOrCreateConfig()
        {
            var config = AssetDatabase.LoadAssetAtPath<AudioConfig>(ConfigPath);
            if (config != null)
                return config;
            config = ScriptableObject.CreateInstance<AudioConfig>();
            AssetDatabase.CreateAsset(config, ConfigPath);
            Debug.Log($"[SoundSetup] Created {ConfigPath}");
            return config;
        }

        /// <summary>Fills every empty clip field from the files in Audio/; fields that already have clips are kept.</summary>
        internal static void FillConfig(AudioConfig config)
        {
            var serialized = new SerializedObject(config);
            void List(string field, string folder, string prefix = "")
            {
                SerializedProperty list = serialized.FindProperty(field);
                if (list.arraySize > 0)
                    return;
                AudioClip[] clips = Clips(folder, prefix);
                list.arraySize = clips.Length;
                for (int i = 0; i < clips.Length; i++)
                    list.GetArrayElementAtIndex(i).objectReferenceValue = clips[i];
            }
            // Recorded clips fill empty fields only; generated clips belong to this tool and are always assigned.
            void One(string field, string path)
            {
                SerializedProperty property = serialized.FindProperty(field);
                if (property.objectReferenceValue == null || path.StartsWith("Generated/"))
                    property.objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>($"{AudioFolder}/{path}");
            }

            List("concreteSteps", "Footsteps/Concrete");
            List("grassSteps", "Footsteps/Grass");
            List("metalSteps", "Footsteps/Metal");
            List("landings", "Footsteps/Landing");
            List("doorOpen", "Doors/Open");
            List("doorClose", "Doors/Close");
            List("explosions", "Explosions", "explosionCrunch");
            List("bigExplosions", "Explosions", "lowFrequency");
            List("drips", "Generated", "Drip");
            One("sea", "Loops/Sea_Loop.ogg");
            One("wind", "Loops/Wind_Loop.ogg");
            One("buildingHum", "Generated/Building_Hum_Loop.wav");
            One("undergroundHum", "Generated/Underground_Hum_Loop.wav");
            One("computer", "Generated/Computer_Hum_Loop.wav");
            One("generator", "Generated/Generator_Loop.wav");
            One("fire", "Loops/Fire_Loop.ogg");
            One("helicopter", "Generated/Helicopter_Loop.wav");
            One("klaxon", "Generated/Klaxon.wav");
            One("siren", "Generated/Siren_Loop.wav");
            One("clockBeep", "Generated/Clock_Beep.wav");
            One("ringing", "Generated/Ringing.wav");
            List("hurt", "Items", "Hurt");
            One("heartbeat", "Generated/Heartbeat_Loop.wav");
            One("pickupAmmo", "Items/Pickup_Ammo.ogg");
            One("pickupMedkit", "Items/Pickup_Medkit.ogg");
            One("medkitUse", "Items/Medkit_Use.ogg");
            One("respawnSting", "Generated/Respawn_Sting.wav");
            One("keyPickup", "Items/Key_Pickup.ogg");
            One("gateLocked", "Items/Gate_Locked.ogg");
            One("gateUnlock", "Items/Gate_Unlock.ogg");
            One("wrongKey", "Items/Wrong_Key.ogg");
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(config);
        }

        private static AudioClip[] Clips(string folder, string prefix)
        {
            var clips = new List<AudioClip>();
            foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] { $"{AudioFolder}/{folder}" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (Path.GetFileName(path).StartsWith(prefix))
                    clips.Add(AssetDatabase.LoadAssetAtPath<AudioClip>(path));
            }
            return clips.OrderBy(clip => clip.name).ToArray();
        }

        // ---------------------------------------------------------------- Player and scene

        private static void AddFootstepsToPlayer()
        {
            GameObject root = PrefabUtility.LoadPrefabContents(PlayerPrefabPath);
            try
            {
                if (root.GetComponent<FootstepAudio>() == null)
                    root.AddComponent<FootstepAudio>();
                PrefabUtility.SaveAsPrefabAsset(root, PlayerPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void EnsureSoundSystem(Scene scene, AudioConfig config)
        {
            var system = GameOverSetupMenu.FindInScene<SoundSystem>(scene);
            if (system == null)
            {
                Transform level = BuildingBuilder.GetOrCreateRoot(scene, "Level");
                Transform systems = GameOverSetupMenu.GetOrCreateChild(level, "Systems");
                var systemObject = new GameObject(nameof(SoundSystem));
                systemObject.transform.SetParent(systems, false);
                system = systemObject.AddComponent<SoundSystem>();
                systemObject.AddComponent<AmbienceMixer>();
                Debug.Log("[SoundSetup] Added Level/Systems/SoundSystem.");
            }
            var serialized = new SerializedObject(system);
            serialized.FindProperty("config").objectReferenceValue = config;
            serialized.FindProperty("timer").objectReferenceValue = GameOverSetupMenu.FindInScene<CountdownTimer>(scene);
            serialized.FindProperty("gameState").objectReferenceValue = GameOverSetupMenu.FindInScene<GameStateController>(scene);
            serialized.ApplyModifiedPropertiesWithoutUndo();

            AmbienceMixer ambience = system.GetComponent<AmbienceMixer>();
            if (ambience == null)
                ambience = system.gameObject.AddComponent<AmbienceMixer>();
            var ambienceSettings = new SerializedObject(ambience);
            ambienceSettings.FindProperty("building").objectReferenceValue = ArchitectureKitBuilder.GetOrCreateConfig();
            ambienceSettings.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
