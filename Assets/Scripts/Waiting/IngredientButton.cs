using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

[RequireComponent(typeof(Button))]
public class IngredientButton : MonoBehaviour
{
    public Ingredient Ingredient { get; private set; }

    [SerializeField] private TextMeshProUGUI nameText;
    [SerializeField] private Image iconImage;
    [SerializeField] private Image highlightFrame;
    [SerializeField] private GameObject selectedBadge;

    [SerializeField] private Color normalFrameColor = new Color(0.92f, 0.84f, 0.66f);
    [SerializeField] private Color selectedFrameColor = new Color(1.00f, 0.82f, 0.22f);

    private Button button;
    private Action<Ingredient> onClick;

    private void Awake()
    {
        button = GetComponent<Button>();
        button.onClick.AddListener(() => onClick?.Invoke(Ingredient));
    }

    public void Init(Ingredient ingredient, Sprite icon, Action<Ingredient> clickCallback)
    {
        Ingredient = ingredient;
        onClick = clickCallback;

        if (nameText != null)
            nameText.text = ingredient.ToKorean();

        if (iconImage != null)
        {
            iconImage.sprite = icon;
            iconImage.enabled = icon != null;
        }

        SetSelected(false);
    }

    public void SetSelected(bool selected)
    {
        if (highlightFrame != null)
            highlightFrame.color = selected ? selectedFrameColor : normalFrameColor;

        if (selectedBadge != null)
            selectedBadge.SetActive(selected);

        transform.localScale = selected ? Vector3.one * 1.10f : Vector3.one;
    }
}