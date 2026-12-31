using UnityEngine;
using UnityEngine.UI;
using TMPro;

// First-visit hint on the existing Tutorial object. Never blocks raycasts: clicking a character selects
// and dismisses it, while clicking anywhere else or pressing Escape also dismisses it.
public class TutorialTooltip : MonoBehaviour
{
    public const string TutorialCompletedKey = "CharacterSelectionTutorialComplete";
    private const string DefaultMessage = "Hover over a character and select your favourite!";

    [SerializeField] private CharacterManager characterManager;
    [SerializeField] private GameObject backgroundObject;
    [SerializeField] private TextMeshProUGUI tutorialText;
    [SerializeField] private bool showOnFirstVisitOnly = true;

    private bool isVisible;
    private int framesShown;

    public bool IsTooltipVisible
    {
        get { return isVisible && gameObject.activeSelf; }
    }

    private void Awake()
    {
        if (tutorialText == null)
            tutorialText = GetComponent<TextMeshProUGUI>();
        EnsureNonBlocking();
    }

    private void OnEnable()
    {
        Subscribe();
    }

    private void Start()
    {
        EnsureNonBlocking();

        if (characterManager == null)
        {
            characterManager = FindObjectOfType<CharacterManager>();
            Subscribe();
        }

        bool completed = PlayerPrefs.GetInt(TutorialCompletedKey, 0) == 1;
        if (completed || !showOnFirstVisitOnly)
        {
            SetVisible(false);
        }
        else
        {
            if (tutorialText != null && string.IsNullOrEmpty(tutorialText.text))
                tutorialText.text = DefaultMessage;
            SetVisible(true);
        }
    }

    private void Update()
    {
        if (!isVisible) return;
        framesShown++;
        if (framesShown <= 2) return;

        if (Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.Escape))
            DismissTutorial();
    }

    public void DismissTutorial()
    {
        PlayerPrefs.SetInt(TutorialCompletedKey, 1);
        PlayerPrefs.Save();
        SetVisible(false);
    }

    public void SetVisible(bool visible)
    {
        isVisible = visible;
        if (visible)
            framesShown = 0;

        if (backgroundObject != null)
            backgroundObject.SetActive(visible);

        gameObject.SetActive(visible);
    }

    private void Subscribe()
    {
        if (characterManager != null)
        {
            characterManager.SelectionChanged -= HandleSelectionChanged;
            characterManager.SelectionChanged += HandleSelectionChanged;
        }
    }

    private void HandleSelectionChanged()
    {
        if (!isVisible) return;
        DismissTutorial();
    }

    private void EnsureNonBlocking()
    {
        Graphic[] ownGraphics = GetComponentsInChildren<Graphic>(true);
        foreach (Graphic g in ownGraphics)
        {
            if (g != null) g.raycastTarget = false;
        }

        if (backgroundObject != null)
        {
            Graphic[] bgGraphics = backgroundObject.GetComponentsInChildren<Graphic>(true);
            foreach (Graphic g in bgGraphics)
            {
                if (g != null) g.raycastTarget = false;
            }
        }
    }

    private void OnDisable()
    {
        if (characterManager != null)
            characterManager.SelectionChanged -= HandleSelectionChanged;
        isVisible = false;
    }
}
