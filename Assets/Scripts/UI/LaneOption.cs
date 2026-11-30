using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public class LaneOption : MonoBehaviour
{
    [SerializeField] private Button button;
    [SerializeField] private TextMeshProUGUI labelText;
    [SerializeField] private Image iconImage;
    [SerializeField][Range(0f, 1f)] private float disabledIconAlpha = 0.35f;
    [SerializeField] private Color unselectedColor = new Color(0.2f, 0.2f, 0.2f);
    [SerializeField] private Color selectedColor = new Color(1f, 0.85f, 0.4f);
    [SerializeField] private Color unselectedLabelColor = Color.white;
    [SerializeField] private Color selectedLabelColor = new Color(0.1f, 0.1f, 0.1f);
    [SerializeField] private float iconOnlyPadding = 3f;

    public void Setup(string label, UnityAction onClick, bool clickable, Sprite icon, bool selected)
    {
        labelText.text = label;
        button.onClick.AddListener(onClick);
        button.interactable = clickable;
        button.image.color = selected
            ? selectedColor
            : unselectedColor;
        labelText.color = selected
            ? selectedLabelColor
            : unselectedLabelColor;

        iconImage.sprite = icon;
        iconImage.preserveAspect = true;
        iconImage.enabled = icon != null;

        if (string.IsNullOrEmpty(label))
        {
            iconImage.rectTransform.offsetMin = new Vector2(iconOnlyPadding, iconOnlyPadding);
            iconImage.rectTransform.offsetMax = new Vector2(-iconOnlyPadding, -iconOnlyPadding);
        }

        iconImage.color = clickable 
            ? Color.white : 
            new Color(1f, 1f, 1f, disabledIconAlpha);

        labelText.verticalAlignment = icon != null
            ? VerticalAlignmentOptions.Bottom
            : VerticalAlignmentOptions.Middle;
    }
}
