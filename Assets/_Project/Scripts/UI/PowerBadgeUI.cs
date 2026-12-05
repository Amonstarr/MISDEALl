using UnityEngine;
using UnityEngine.UI;

namespace ThePerfectLoser.UI
{
    /// <summary>
    /// Protruding crimson Power Badge attached to each seat tray facing the center of the table.
    /// </summary>
    public class PowerBadgeUI : MonoBehaviour
    {
        [SerializeField] private Image backgroundImage;
        [SerializeField] private Text powerValueText;
        [SerializeField] private Color normalBadgeColor = new Color(0.36f, 0.06f, 0.08f, 1f);
        [SerializeField] private Color winnerBadgeColor = new Color(0.79f, 0.64f, 0.16f, 1f);
        [SerializeField] private Color hiddenTextColor = new Color(0.85f, 0.75f, 0.65f, 0.75f);
        [SerializeField] private Color activeTextColor = Color.white;

        public void SetReferences(Image bg, Text valueText)
        {
            backgroundImage = bg;
            powerValueText = valueText;
        }

        public void SetPower(int power, bool highlightWinner = false)
        {
            if (powerValueText != null)
            {
                powerValueText.text = power.ToString();
                powerValueText.color = highlightWinner ? Color.black : activeTextColor;
            }

            if (backgroundImage != null)
            {
                backgroundImage.color = highlightWinner ? winnerBadgeColor : normalBadgeColor;
            }
        }

        public void SetHidden(string placeholder = "?")
        {
            if (powerValueText != null)
            {
                powerValueText.text = placeholder;
                powerValueText.color = hiddenTextColor;
            }

            if (backgroundImage != null)
            {
                backgroundImage.color = normalBadgeColor;
            }
        }
    }
}
