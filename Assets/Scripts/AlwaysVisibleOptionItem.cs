using TMPro;
using UnityEngine;

public class AlwaysVisibleOptionItem : MonoBehaviour
{
    [SerializeField] private TMP_Text optionLabel;
    [SerializeField] private Color visibleColor = Color.white;

    private void Awake()
    {
        if (optionLabel == null)
        {
            optionLabel = GetComponentInChildren<TMP_Text>(true);
        }
    }

    private void OnEnable()
    {
        ApplyVisibleColor();
    }

    private void LateUpdate()
    {
        ApplyVisibleColor();
    }

    private void ApplyVisibleColor()
    {
        if (optionLabel != null && optionLabel.color != visibleColor)
        {
            optionLabel.color = visibleColor;
        }
    }
}