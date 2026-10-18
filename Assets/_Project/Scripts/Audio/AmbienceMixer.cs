using BreakOut08.Environment;
using UnityEngine;

namespace BreakOut08.Audio
{
    /// <summary>
    /// Background sound by where the listener is: outside, the sea and the wind (stronger higher up); inside an
    /// above-ground floor, the building hum with the sea faintly heard near the outer walls; on underground floors a
    /// deeper hum and occasional drips. The beds fade smoothly when moving between them. On the SoundSystem object.
    /// "Inside" means within the building's grid on a floor that is not outdoor (G6, the roof, is outside).
    /// </summary>
    public class AmbienceMixer : MonoBehaviour
    {
        [SerializeField] private BuildingConfig building;
        [Tooltip("Metres from the outer walls within which the sea is heard inside.")]
        [SerializeField, Min(1f)] private float seaReach = 12f;
        [Tooltip("How fast the beds fade to their new level (volume per second).")]
        [SerializeField, Min(0.05f)] private float fadeSpeed = 0.6f;

        private AudioSource sea;
        private AudioSource wind;
        private AudioSource hum;
        private AudioSource underground;
        private AudioListener listener;
        private float nextDrip;

        private void Start()
        {
            AudioConfig config = SoundSystem.Instance != null ? SoundSystem.Instance.Config : null;
            if (config == null || building == null)
            {
                enabled = false;
                return;
            }
            sea = Bed("Sea", config.Sea);
            wind = Bed("Wind", config.Wind);
            hum = Bed("Hum", config.BuildingHum);
            underground = Bed("Underground", config.UndergroundHum);
            nextDrip = Time.time + Random.Range(config.DripInterval.x, config.DripInterval.y);
        }

        private AudioSource Bed(string bedName, AudioClip clip)
        {
            var holder = new GameObject($"Ambience_{bedName}");
            holder.transform.SetParent(transform, false);
            AudioSource source = holder.AddComponent<AudioSource>();
            source.spatialBlend = 0f;
            source.loop = true;
            source.volume = 0f;
            source.playOnAwake = false;
            source.clip = clip;
            if (clip != null)
            {
                source.time = Random.Range(0f, clip.length * 0.9f);
                source.Play();
            }
            return source;
        }

        private void Update()
        {
            if (SoundSystem.Instance == null)
                return;
            AudioConfig config = SoundSystem.Instance.Config;
            if (listener == null)
                listener = FindAnyObjectByType<AudioListener>();
            Vector3 position = listener != null ? listener.transform.position : transform.position;

            Vector3 local = position - building.BuildingOrigin;
            int floors = building.Floors.Count;
            int level = Mathf.Clamp(Mathf.FloorToInt(local.y / building.FloorHeight), 0, Mathf.Max(0, floors - 1));
            FloorLayout layout = floors > 0 ? building.Floors[level] : null;
            float width = BuildingWidth();
            float depth = BuildingDepth();
            bool inRect = local.x >= 0f && local.z >= 0f && local.x <= width && local.z <= depth;
            bool inside = inRect && local.y >= -1f && local.y < floors * building.FloorHeight && layout != null && !layout.Outdoor;
            bool belowGround = inside && layout.Underground;

            float edge = Mathf.Min(Mathf.Min(local.x, width - local.x), Mathf.Min(local.z, depth - local.z));
            float outside = !inside ? 1f : belowGround ? 0f : config.SeaThroughWalls * Mathf.Clamp01(1f - edge / seaReach);
            float height = floors > 1 ? Mathf.Clamp01((float)level / (floors - 1)) : 0f;
            float master = config.AmbienceVolume;

            Fade(sea, config.SeaLevel * outside * master);
            Fade(wind, config.WindLevel * outside * (0.55f + 0.45f * height) * master);
            Fade(hum, inside && !belowGround ? config.HumLevel * master : 0f);
            Fade(underground, belowGround ? config.UndergroundLevel * master : 0f);

            if (Time.time >= nextDrip)
            {
                nextDrip = Time.time + Random.Range(config.DripInterval.x, config.DripInterval.y);
                if (belowGround)
                {
                    Vector2 around = Random.insideUnitCircle.normalized * Random.Range(3f, 8f);
                    SoundSystem.PlayAt(config.Drips, position + new Vector3(around.x, 1.5f, around.y), config.DripLevel * master, 15f, 0.12f);
                }
            }
        }

        private void Fade(AudioSource source, float target)
        {
            source.volume = Mathf.MoveTowards(source.volume, target, fadeSpeed * Time.unscaledDeltaTime);
        }

        // The floor grid is the same on every floor (decision 27); its size comes from the first layout's lines.
        private float width = -1f;
        private float depth = -1f;

        private float BuildingWidth()
        {
            if (width < 0f)
                MeasureGrid();
            return width;
        }

        private float BuildingDepth()
        {
            if (depth < 0f)
                MeasureGrid();
            return depth;
        }

        private void MeasureGrid()
        {
            int columns = 0;
            int rows = 0;
            if (building.Floors.Count > 0 && building.Floors[0].LayoutText != null)
            {
                foreach (string line in building.Floors[0].LayoutText.text.Replace("\r", "").Split('\n'))
                {
                    string trimmed = line.TrimStart();
                    if (trimmed.StartsWith("//") || trimmed.StartsWith("@") || line.Trim().Length == 0)
                        continue;
                    rows++;
                    columns = Mathf.Max(columns, line.TrimEnd().Length);
                }
            }
            width = (columns - 1) / 2 * building.CellSize;
            depth = (rows - 1) / 2 * building.CellSize;
        }
    }
}
