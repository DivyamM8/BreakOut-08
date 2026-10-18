using BreakOut08.Weapons;
using TMPro;
using UnityEngine;

namespace BreakOut08.UI
{
    /// <summary>
    /// Weapon HUD: the weapon's name and its ammunition (magazine / spare, red when empty) at the bottom right, and a
    /// crosshair whose arms move apart with the weapon's spread; while aiming it becomes a small X. Hidden when the player's
    /// weapons are switched off (Game Over, escape). Built by BreakOut08 > Phase 14 > Set Up Weapons.
    /// </summary>
    public class WeaponHud : MonoBehaviour
    {
        [SerializeField] private PlayerWeapons weapons;
        [SerializeField] private CanvasGroup group;
        [SerializeField] private TMP_Text weaponName;
        [SerializeField] private TMP_Text ammo;
        [Tooltip("Up, down, left and right arms of the crosshair.")]
        [SerializeField] private RectTransform[] arms = new RectTransform[4];
        [SerializeField] private RectTransform dot;
        [Tooltip("The four diagonal strokes of the X shown while aiming.")]
        [SerializeField] private RectTransform[] aimCross = new RectTransform[4];
        [Tooltip("Distance (pixels at 1080p) of the X strokes from the centre.")]
        [SerializeField, Min(0f)] private float aimCrossGap = 9f;
        [Tooltip("Pixels (at 1080p) per degree of spread.")]
        [SerializeField, Min(0f)] private float pixelsPerDegree = 9f;

        private string shownAmmo;

        private void LateUpdate()
        {
            bool visible = weapons != null && weapons.isActiveAndEnabled && weapons.Current != null;
            group.alpha = visible ? 1f : 0f;
            if (!visible)
                return;

            string text = weapons.IsReloading ? "RELOADING" : $"{weapons.Magazine} <size=60%>/ {weapons.Reserve}</size>";
            if (text != shownAmmo)
            {
                shownAmmo = text;
                ammo.text = text;
                ammo.color = weapons.Magazine == 0 && !weapons.IsReloading ? new Color(0.95f, 0.3f, 0.25f) : new Color(0.92f, 0.92f, 0.88f);
                weaponName.text = weapons.Current.DisplayName.ToUpperInvariant();
            }

            float gap = 10f + weapons.Spread * pixelsPerDegree;
            Vector2[] directions = { Vector2.up, Vector2.down, Vector2.left, Vector2.right };
            for (int i = 0; i < arms.Length && i < directions.Length; i++)
            {
                if (arms[i] == null)
                    continue;
                arms[i].anchoredPosition = directions[i] * (gap + 8f);
                arms[i].gameObject.SetActive(!weapons.IsAiming);
            }
            for (int i = 0; i < aimCross.Length; i++)
            {
                if (aimCross[i] == null)
                    continue;
                // Each stroke points outward along its diagonal (45, 135, 225, 315 degrees).
                float angle = (45f + 90f * i) * Mathf.Deg2Rad;
                aimCross[i].anchoredPosition = new Vector2(-Mathf.Sin(angle), Mathf.Cos(angle)) * aimCrossGap;
                aimCross[i].gameObject.SetActive(weapons.IsAiming);
            }
            if (dot != null)
                dot.gameObject.SetActive(!weapons.IsAiming);
        }
    }
}
