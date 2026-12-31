using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(RectTransform))]
public class CharacterHover : MonoBehaviour,
    IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
{
    [SerializeField] private GameObject hoverImage;
    [SerializeField] private CharacterManager characterManager;
    [SerializeField] private int characterIndex = 0;

    [SerializeField] private bool createHitAreaIfMissing = true;

    private static readonly List<CharacterHover> ActiveHandlers = new List<CharacterHover>();

    public int CharacterIndex
    {
        get { return characterIndex; }
    }

    public bool IsHoverVisible
    {
        get { return hoverImage != null && hoverImage.activeSelf; }
    }

    private void Awake()
    {
        EnsureHitArea();
        DisableHoverRaycasts();

        if (characterManager == null)
            characterManager = FindObjectOfType<CharacterManager>();
    }

    private void OnEnable()
    {
        if (!ActiveHandlers.Contains(this))
            ActiveHandlers.Add(this);
    }

    private void Start()
    {
        if (characterManager == null)
            characterManager = FindObjectOfType<CharacterManager>();
        SetHoverVisible(false);
    }

    private void EnsureHitArea()
    {
        if (!createHitAreaIfMissing)
            return;

        Graphic hitGraphic = GetComponent<Graphic>();

        if (hitGraphic == null)
        {
            Image hitArea = gameObject.AddComponent<Image>();
            hitArea.color = new Color(1f, 1f, 1f, 0f);
            hitArea.raycastTarget = true;
            hitArea.maskable = false;
        }
        else
        {
            hitGraphic.raycastTarget = true;
            Image existingImage = hitGraphic as Image;
            if (existingImage != null)
            {
                existingImage.color = new Color(1f, 1f, 1f, 0f);
                existingImage.maskable = false;
            }
        }
    }

    private void DisableHoverRaycasts()
    {
        if (hoverImage == null)
            return;

        Graphic[] graphics =
            hoverImage.GetComponentsInChildren<Graphic>(true);

        foreach (Graphic graphic in graphics)
        {
            graphic.raycastTarget = false;
        }

        CanvasGroup canvasGroup =
            hoverImage.GetComponent<CanvasGroup>();

        if (canvasGroup == null)
            canvasGroup = hoverImage.AddComponent<CanvasGroup>();

        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        // Hide any other hover visuals first so only this character's hover image is enabled.
        for (int i = 0; i < ActiveHandlers.Count; i++)
        {
            CharacterHover other = ActiveHandlers[i];
            if (other != null && other != this)
                other.SetHoverVisible(false);
        }

        DisableHoverRaycasts();
        SetHoverVisible(true);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        SetHoverVisible(false);
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData != null && eventData.button != PointerEventData.InputButton.Left)
            return;

        if (characterManager == null)
            characterManager = FindObjectOfType<CharacterManager>();

        if (characterManager != null)
            characterManager.SelectOption(characterIndex);
    }

    private void SetHoverVisible(bool visible)
    {
        if (hoverImage != null)
            hoverImage.SetActive(visible);
    }

    private void OnDisable()
    {
        ActiveHandlers.Remove(this);
        SetHoverVisible(false);
    }
}
