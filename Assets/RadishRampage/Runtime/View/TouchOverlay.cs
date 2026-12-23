using Unity.Mathematics;
using UnityEngine;
using UnityEngine.UI;

namespace RadishRampage
{
    /// <summary>Draws the floating stick and the button where <see cref="TouchZones"/> says they are.</summary>
    public sealed class TouchOverlay : MonoBehaviour
    {
        [SerializeField] private PlayerInput _input;
        [SerializeField] private Image _stickBase;
        [SerializeField] private Image _stickKnob;
        [SerializeField] private Image _button;
        [Tooltip("Only in scenes with a Thump.")] [SerializeField] private Image _thump;
        [Tooltip("Fills up as the Thump charges.")] [SerializeField] private Image _thumpFill;

        /// <summary>From 0 to 1.</summary>
        public float ThumpCharge { get; set; }

        private void LateUpdate()
        {
            TouchZones zones = _input.Zones;
            _stickBase.enabled = _stickKnob.enabled = zones.StickActive;
            _button.gameObject.SetActive(_input.Listening);
            if (zones.StickActive)
            {
                Place(_stickBase, zones.StickBase, zones.StickRadius);
                Place(_stickKnob, zones.StickBase + zones.Stick * zones.StickRadius, zones.StickRadius * 0.45f);
            }

            Place(_button, zones.ButtonCentre, zones.ButtonRadius * (zones.ButtonHeld ? 0.9f : 1f));
            if (_thump == null) return;
            _thump.gameObject.SetActive(_input.Listening);
            _thumpFill.gameObject.SetActive(_input.Listening);
            bool ready = ThumpCharge >= 1f;
            float radius = zones.ThumpRadius * (ready ? 1f + 0.05f * math.sin(Time.time * 6f) : 0.85f);
            Place(_thump, zones.ThumpCentre, radius);
            Place(_thumpFill, zones.ThumpCentre, radius);
            _thumpFill.fillAmount = ThumpCharge;
        }

        // The canvas is a plain overlay, so its units are pixels.
        private static void Place(Image image, float2 centre, float radius)
        {
            RectTransform rect = image.rectTransform;
            rect.anchoredPosition = centre;
            rect.sizeDelta = Vector2.one * (radius * 2f);
        }
    }
}
