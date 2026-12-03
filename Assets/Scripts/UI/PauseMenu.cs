using TMPro;
using UnholyTrinity.Hex;
using UnholyTrinity.Managers;
using UnholyTrinity.Players;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// In-game pause screen. Builds its own overlay canvas (Resume / Settings / Main Menu)
/// and reuses the SettingsMenu prefab for settings. Toggle with Esc or gamepad Start.
public class PauseMenu : MonoBehaviour
{
    [SerializeField] private PanelSelection settingsPrefab;
    [SerializeField] private string mainMenuScene = "TitleScreenScene";
    [SerializeField] private int sortingOrder = 100;

    [SerializeField] private InputAction pauseAction = new("Pause", InputActionType.Button);

    private GameObject _root;
    private Button _resumeButton;
    private PanelSelection _settings;
    private bool _paused;
    private bool _matchOver;
    private float _savedTimeScale = 1f;

    private void Awake()
    {
        if (pauseAction.bindings.Count == 0)
        {
            pauseAction.AddBinding("<Keyboard>/escape");
            pauseAction.AddBinding("<Gamepad>/start");
        }

        BuildUI();
        GameManager.MatchEndedEvent += OnMatchEnded;
    }

    private void OnEnable()
    {
        pauseAction.performed += OnPausePressed;
        pauseAction.Enable();
    }

    private void OnDisable()
    {
        pauseAction.performed -= OnPausePressed;
        pauseAction.Disable();
    }

    private void OnDestroy()
    {
        GameManager.MatchEndedEvent -= OnMatchEnded;
        if (_paused) Time.timeScale = _savedTimeScale;
    }

    private void OnMatchEnded(Player _)
    {
        _matchOver = true;
        if (_paused) Resume();
    }

    private void OnPausePressed(InputAction.CallbackContext _)
    {
        if (_matchOver) return;

        if (!_paused) Pause();
        else if (_settings && _settings.gameObject.activeSelf) _settings.Close(); // back out of settings first
        else Resume();
    }

    public void Pause()
    {
        _paused = true;
        _savedTimeScale = Time.timeScale; // replays may run at a custom speed
        Time.timeScale = 0f;
        _root.SetActive(true);
        ShowButtons();
    }

    public void Resume()
    {
        _paused = false;
        Time.timeScale = _savedTimeScale;
        if (_settings) _settings.gameObject.SetActive(false);
        _root.SetActive(false);
        if (EventSystem.current) EventSystem.current.SetSelectedGameObject(null);
    }

    private void OpenSettings()
    {
        _buttons.SetActive(false);
        _settings.Open();
    }

    private void ShowButtons()
    {
        _buttons.SetActive(true);
        _resumeButton.Select();
    }

    private void ReturnToMainMenu()
    {
        Time.timeScale = 1f;
        _paused = false;
        SelectedMap.Clear();
        SceneManager.LoadScene(mainMenuScene);
    }

    #region UI construction

    private GameObject _buttons;

    private void BuildUI()
    {
        _root = new GameObject("PauseCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        _root.transform.SetParent(transform, false);
        var canvas = _root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = sortingOrder;
        var scaler = _root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        // Dim background; also blocks clicks to the game UI underneath.
        var dim = NewRect("Dim", _root.transform);
        Stretch(dim);
        dim.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.75f);

        TMP_FontAsset font = null;
        if (settingsPrefab)
        {
            _settings = Instantiate(settingsPrefab, _root.transform);
            _settings.gameObject.SetActive(false);
            _settings.OnClosed.AddListener(ShowButtons);
            font = _settings.GetComponentInChildren<TMP_Text>(true)?.font;
        }
        else
        {
            Debug.LogWarning("PauseMenu: no settings prefab assigned; Settings button will be hidden.", this);
        }

        var column = NewRect("Buttons", _root.transform);
        column.anchorMin = column.anchorMax = new Vector2(0.5f, 0.5f);
        column.sizeDelta = new Vector2(500, 500);
        var layout = column.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.spacing = 24;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;
        _buttons = column.gameObject;

        var title = NewText("Title", column, "PAUSED", 96, font);
        title.gameObject.AddComponent<LayoutElement>().preferredHeight = 140;

        _resumeButton = NewButton(column, "RESUME", font, Resume);
        var settingsButton = NewButton(column, "SETTINGS", font, OpenSettings);
        settingsButton.gameObject.SetActive(_settings != null);
        NewButton(column, "MAIN MENU", font, ReturnToMainMenu);

        _root.SetActive(false);
    }

    private static RectTransform NewRect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    private static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    private static TMP_Text NewText(string name, Transform parent, string text, float size, TMP_FontAsset font)
    {
        var rt = NewRect(name, parent);
        var tmp = rt.gameObject.AddComponent<TextMeshProUGUI>();
        if (font) tmp.font = font;
        tmp.text = text;
        tmp.fontSize = size;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = Color.white;
        tmp.raycastTarget = false;
        return tmp;
    }

    private static Button NewButton(Transform parent, string label, TMP_FontAsset font, UnityEngine.Events.UnityAction onClick)
    {
        var rt = NewRect(label + "Button", parent);
        rt.gameObject.AddComponent<LayoutElement>().preferredHeight = 80;
        var image = rt.gameObject.AddComponent<Image>();
        image.color = Color.white;
        var button = rt.gameObject.AddComponent<Button>();
        var colors = button.colors;
        colors.normalColor = new Color(0.12f, 0.12f, 0.12f, 0.9f);
        colors.highlightedColor = new Color(0.55f, 0.08f, 0.08f, 1f);
        colors.selectedColor = colors.highlightedColor;
        colors.pressedColor = new Color(0.8f, 0.15f, 0.15f, 1f);
        button.colors = colors;
        button.onClick.AddListener(onClick);

        var text = NewText("Label", rt, label, 44, font);
        Stretch((RectTransform)text.transform);
        return button;
    }

    #endregion
}
