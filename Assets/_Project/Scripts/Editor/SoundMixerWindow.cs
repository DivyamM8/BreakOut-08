using System;
using BreakOut08.Audio;
using UnityEditor;
using UnityEngine;

namespace BreakOut08.Editor
{
    /// <summary>
    /// BreakOut08 > Sound Mixer: one slider for every sound level in Config/AudioConfig, grouped. Changes are saved to
    /// the asset straight away and heard live while playing (loops, ambience and the alarm follow at once; one-shot
    /// sounds on their next play). During Play Mode each sound has a ▶ button to hear it.
    /// </summary>
    public class SoundMixerWindow : EditorWindow
    {
        private const string ConfigPath = "Assets/_Project/Config/AudioConfig.asset";

        private AudioConfig config;
        private SerializedObject serialized;
        private Vector2 scroll;

        private static readonly (string group, (string field, string label, Func<AudioConfig, AudioClip[]> test)[] rows)[] Groups =
        {
            ("Master and groups", new (string, string, Func<AudioConfig, AudioClip[]>)[]
            {
                ("masterVolume", "Master (everything)", null),
                ("effectsVolume", "Effects group", null),
                ("footstepVolume", "Footsteps group", null),
                ("ambienceVolume", "Ambience group", null),
                ("alarmVolume", "Alarms group", null),
            }),
            ("Player", new (string, string, Func<AudioConfig, AudioClip[]>)[]
            {
                ("walkStepVolume", "Footstep: walking", c => c.ConcreteSteps),
                ("sprintStepVolume", "Footstep: sprinting", c => c.ConcreteSteps),
                ("crouchStepVolume", "Footstep: crouching", c => c.ConcreteSteps),
                ("landingLevel", "Landing after a jump or fall", c => c.Landings),
                ("footstepPitch", "Footstep pitch (lower = heavier)", null),
            }),
            ("Doors and explosions", new (string, string, Func<AudioConfig, AudioClip[]>)[]
            {
                ("doorOpenLevel", "Door opening", c => c.DoorOpen),
                ("doorCloseLevel", "Door closing", c => c.DoorClose),
                ("doorPitch", "Door pitch (lower = heavier)", null),
                ("explosionLevel", "Escape explosions", c => c.Explosions),
                ("bigExplosionLevel", "Big detonation (escape, Game Over)", c => c.BigExplosions),
                ("gunshotLevel", "Weapons (shots, reloads, clicks)", null),
                ("hurtLevel", "Getting hurt", c => c.Hurt),
                ("heartbeatLevel", "Heartbeat (low health)", c => One(c.Heartbeat)),
                ("pickupLevel", "Pickups and medkit use", c => One(c.PickupAmmo)),
                ("respawnLevel", "Respawn sting", c => One(c.RespawnSting)),
                ("keyLevel", "Key ring (taking it, trying a key)", c => One(c.KeyPickup)),
                ("gateLevel", "Stair gates (locked rattle, wrong key, unlock)", c => One(c.GateUnlock)),
                ("ringingLevel", "Drone after the Game Over blast", c => One(c.Ringing)),
            }),
            ("Ambience", new (string, string, Func<AudioConfig, AudioClip[]>)[]
            {
                ("seaLevel", "Sea (outside)", c => One(c.Sea)),
                ("windLevel", "Wind (outside, more up high)", c => One(c.Wind)),
                ("seaThroughWalls", "Sea heard inside near outer walls", null),
                ("humLevel", "Building hum (above ground)", c => One(c.BuildingHum)),
                ("undergroundLevel", "Underground hum (B2, B1)", c => One(c.UndergroundHum)),
                ("dripLevel", "Drips (underground)", c => c.Drips),
            }),
            ("Machines", new (string, string, Func<AudioConfig, AudioClip[]>)[]
            {
                ("computerLevel", "Computers and server racks", c => One(c.LoopClip(AudioConfig.Loop.Computer))),
                ("generatorLevel", "Generators", c => One(c.LoopClip(AudioConfig.Loop.Generator))),
                ("helicopterLevel", "Helicopter", c => One(c.LoopClip(AudioConfig.Loop.Helicopter))),
                ("fireLevel", "Fires (escape)", c => One(c.LoopClip(AudioConfig.Loop.Fire))),
            }),
            ("Alarms and countdown", new (string, string, Func<AudioConfig, AudioClip[]>)[]
            {
                ("klaxonLevel", "Klaxon (leaving the spawn room)", c => One(c.Klaxon)),
                ("klaxonPitch", "Klaxon pitch (lower = deeper)", c => One(c.Klaxon)),
                ("alarmWailLevel", "Building alarm wail", c => One(c.Siren)),
                ("alarmWailPitch", "Alarm wail pitch (lower = deeper)", c => One(c.Siren)),
                ("alarmOnSeconds", "Alarm wave: seconds on", null),
                ("alarmOffSeconds", "Alarm wave: seconds off", null),
                ("clockBeepLevel", "Clock beep (nearest clock)", c => One(c.ClockBeep)),
                ("clockBeepEverywhereLevel", "Clock beep (quiet, everywhere)", c => One(c.ClockBeep)),
                ("clockBeepPitch", "Clock beep pitch", c => One(c.ClockBeep)),
                ("beepFromSeconds", "Clocks beep for the last ... seconds", null),
            }),
        };

        /// <summary>Plays a sound as the game would: the klaxon and the alarm with their pitch, the rest plainly.</summary>
        private void Test(string field, Func<AudioConfig, AudioClip[]> test)
        {
            if (field.StartsWith("klaxon"))
                SoundSystem.Instance.PlayKlaxon();
            else if (field.StartsWith("alarmWail"))
                SoundSystem.Instance.TestAlarm();
            else if (field.StartsWith("clockBeep"))
                SoundSystem.PlayFlat(test(config), 1f, 0f, config.ClockBeepPitch);
            else
                SoundSystem.PlayFlat(test(config), 1f);
        }

        [MenuItem("BreakOut08/Sound Mixer")]
        private static void Open()
        {
            GetWindow<SoundMixerWindow>("Sound Mixer");
        }

        private static AudioClip[] One(AudioClip clip) => clip != null ? new[] { clip } : new AudioClip[0];

        private void OnGUI()
        {
            if (config == null)
            {
                config = AssetDatabase.LoadAssetAtPath<AudioConfig>(ConfigPath);
                serialized = config != null ? new SerializedObject(config) : null;
            }
            if (serialized == null)
            {
                EditorGUILayout.HelpBox($"No {ConfigPath} yet. Run BreakOut08 > Phase 13 > Set Up Sound first.", MessageType.Info);
                return;
            }

            serialized.Update();
            EditorGUILayout.HelpBox(Application.isPlaying
                    ? "Playing: changes are heard live and kept after Play Mode. Press ▶ to hear a sound."
                    : "Changes are saved straight away. Enter Play Mode to hear them (and to use the ▶ buttons).",
                MessageType.None);

            scroll = EditorGUILayout.BeginScrollView(scroll);
            foreach ((string group, (string field, string label, Func<AudioConfig, AudioClip[]> test)[] rows) in Groups)
            {
                EditorGUILayout.Space(6f);
                EditorGUILayout.LabelField(group, EditorStyles.boldLabel);
                foreach ((string field, string label, Func<AudioConfig, AudioClip[]> test) in rows)
                {
                    SerializedProperty property = serialized.FindProperty(field);
                    if (property == null)
                        continue;
                    EditorGUILayout.BeginHorizontal();
                    EditorGUILayout.PropertyField(property, new GUIContent(label));
                    using (new EditorGUI.DisabledScope(!Application.isPlaying || test == null || SoundSystem.Instance == null))
                    {
                        if (GUILayout.Button("▶", GUILayout.Width(28f)) && test != null)
                            Test(field, test);
                    }
                    EditorGUILayout.EndHorizontal();
                }
            }
            EditorGUILayout.EndScrollView();

            if (serialized.ApplyModifiedProperties())
            {
                EditorUtility.SetDirty(config);
                AssetDatabase.SaveAssetIfDirty(config);
            }
        }
    }
}
