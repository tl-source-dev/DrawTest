using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Zenject;

public class SkinSelectionView : View<SkinSelectionView>
{
    [Header("Navigation")]
    public Button m_BackButton;

    [Header("Preview")]
    public GameObject m_BrushGroundLight;
    public GameObject m_BrushesPrefab;
    public int m_IdSkin = 0;
    public Transform m_PreviewRoot;

    [Header("Skin List")]
    public RectTransform m_SkinListContent;
    public Button m_SkinItemTemplate;

    private const int c_SkinCount = 12;
    private static readonly Color c_SelectedCellColor = new Color(0.45f, 0.32f, 1f, 1f);
    private static readonly Color c_NormalCellColor = new Color(0.16f, 0.14f, 0.28f, 1f);

    private readonly List<Button> m_SkinButtons = new List<Button>();
    private readonly List<Image> m_SkinCells = new List<Image>();
    private readonly List<BrushMainMenu> m_SkinBrushes = new List<BrushMainMenu>();

    private ScrollRect m_SkinScrollRect;
    private IStatsService m_StatsService;
    private int m_SelectedIndex;

    [Inject]
    public void Construct(IStatsService statsService)
    {
        m_StatsService = statsService;
    }

    protected override void Awake()
    {
        base.Awake();

        if (m_BackButton != null)
            m_BackButton.onClick.AddListener(OnBackButton);

        m_IdSkin = m_StatsService != null ? m_StatsService.FavoriteSkin : 0;

        BuildSkinList();
        SetupScrollRect();

        if (GameService == null || GameService.m_Skins == null || GameService.m_Skins.Count == 0)
            return;

        m_SelectedIndex = Mathf.Clamp(m_IdSkin, 0, GameService.m_Skins.Count - 1);

        RefreshSkinModels();
        SetPreview(m_SelectedIndex);
    }

    protected override void OnDestroySpecific()
    {
        base.OnDestroySpecific();

        if (m_BackButton != null)
            m_BackButton.onClick.RemoveListener(OnBackButton);

        if (m_SkinScrollRect != null)
            m_SkinScrollRect.onValueChanged.RemoveListener(OnSkinListScrolled);

        for (int i = 0; i < m_SkinButtons.Count; ++i)
        {
            if (m_SkinButtons[i] != null)
                m_SkinButtons[i].onClick.RemoveAllListeners();
        }
    }

    private float GetContentWidth()
    {
        CanvasScaler scaler = GetComponentInParent<CanvasScaler>();
        if (scaler == null || scaler.uiScaleMode != CanvasScaler.ScaleMode.ScaleWithScreenSize || Screen.height <= 0)
            return 1202f;

        Vector2 reference = scaler.referenceResolution;
        if (reference.x <= 0f || reference.y <= 0f)
            return 1202f;

        float logWidth = Mathf.Log((float)Screen.width / reference.x, 2f);
        float logHeight = Mathf.Log((float)Screen.height / reference.y, 2f);
        float scaleFactor = Mathf.Pow(2f, Mathf.Lerp(logWidth, logHeight, scaler.matchWidthOrHeight));

        float logicalWidth = (float)Screen.width / Mathf.Max(0.0001f, scaleFactor);
        return Mathf.Max(600f, logicalWidth - 40f);
    }

    private void BuildSkinList()
    {
        if (m_SkinItemTemplate == null || m_SkinListContent == null)
            return;

        for (int i = 0; i < m_SkinListContent.childCount; ++i)
            m_SkinListContent.GetChild(i).gameObject.SetActive(false);

        const int columns = 3;
        const float spacing = 20f;

        float contentWidth = GetContentWidth();
        float cellSize = (contentWidth - spacing * (columns + 1)) / columns;
        float gridWidth = columns * cellSize + (columns - 1) * spacing;
        float startX = -gridWidth * 0.5f + cellSize * 0.5f;

        int skinCount = GameService != null && GameService.m_Skins != null
            ? Mathf.Min(c_SkinCount, GameService.m_Skins.Count)
            : c_SkinCount;
        int rows = Mathf.CeilToInt(skinCount / (float)columns);
        float gridHeight = spacing + rows * (cellSize + spacing);
        m_SkinListContent.sizeDelta = new Vector2(m_SkinListContent.sizeDelta.x, gridHeight);

        for (int i = 0; i < c_SkinCount; ++i)
        {
            Button button = Instantiate(m_SkinItemTemplate, m_SkinListContent, false);
            button.gameObject.SetActive(true);
            button.name = "SkinItem_" + i.ToString("00");

            RectTransform rect = button.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 1f);
            rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.localScale = Vector3.one;
            rect.sizeDelta = new Vector2(cellSize, cellSize);

            int col = i % columns;
            int row = i / columns;
            rect.anchoredPosition = new Vector2(
                startX + col * (cellSize + spacing),
                -(spacing + row * (cellSize + spacing) + cellSize * 0.5f));

            Image cell = button.GetComponent<Image>();
            BrushMainMenu brush = button.GetComponentInChildren<BrushMainMenu>(true);

            int index = i;
            button.onClick.AddListener(() => SelectSkin(index));

            m_SkinButtons.Add(button);
            m_SkinCells.Add(cell);
            m_SkinBrushes.Add(brush);
        }
    }

    private void SetupScrollRect()
    {
        RectTransform viewport = m_SkinListContent != null ? m_SkinListContent.parent as RectTransform : null;
        RectTransform root = viewport != null ? viewport.parent as RectTransform : null;
        if (root == null)
            return;

        if (viewport.GetComponent<RectMask2D>() == null)
            viewport.gameObject.AddComponent<RectMask2D>();

        m_SkinScrollRect = root.GetComponent<ScrollRect>();
        if (m_SkinScrollRect == null)
            m_SkinScrollRect = root.gameObject.AddComponent<ScrollRect>();

        m_SkinScrollRect.viewport = viewport;
        m_SkinScrollRect.content = m_SkinListContent;
        m_SkinScrollRect.horizontal = false;
        m_SkinScrollRect.vertical = true;
        m_SkinScrollRect.movementType = ScrollRect.MovementType.Elastic;
        m_SkinScrollRect.elasticity = 0.15f;
        m_SkinScrollRect.inertia = true;
        m_SkinScrollRect.decelerationRate = 0.135f;
        m_SkinScrollRect.scrollSensitivity = 40f;
        m_SkinScrollRect.onValueChanged.AddListener(OnSkinListScrolled);
    }

    private void OnSkinListScrolled(Vector2 _NormalizedPosition)
    {
        UpdateBrushVisibility();
    }

    private void UpdateBrushVisibility()
    {
        if (m_SkinListContent == null || m_SkinListContent.parent == null)
            return;

        RectTransform viewport = m_SkinListContent.parent as RectTransform;
        if (viewport == null)
            return;

        float viewportHeight = viewport.rect.height;
        float contentOffset = m_SkinListContent.anchoredPosition.y;
        int skinCount = GameService != null && GameService.m_Skins != null
            ? Mathf.Min(m_SkinButtons.Count, GameService.m_Skins.Count)
            : 0;

        for (int i = 0; i < m_SkinButtons.Count; ++i)
        {
            if (m_SkinBrushes[i] == null)
                continue;

            bool inView = false;
            if (i < skinCount)
            {
                RectTransform cell = m_SkinButtons[i].transform as RectTransform;
                float half = cell.rect.height * 0.5f;
                float y = contentOffset + cell.anchoredPosition.y;
                inView = y + half <= 0f && y - half >= -viewportHeight;
            }

            m_SkinBrushes[i].gameObject.SetActive(m_SkinButtons[i].gameObject.activeSelf && inView);
        }
    }

    private void RefreshSkinModels()
    {
        if (GameService == null || GameService.m_Skins == null)
            return;

        for (int i = 0; i < m_SkinButtons.Count; ++i)
        {
            bool valid = i < GameService.m_Skins.Count;
            m_SkinButtons[i].gameObject.SetActive(valid && m_Visible);

            if (valid)
            {
                if (m_SkinBrushes[i] != null)
                    m_SkinBrushes[i].Set(GameService.m_Skins[i]);
                if (m_SkinCells[i] != null)
                    m_SkinCells[i].color = i == m_SelectedIndex ? c_SelectedCellColor : c_NormalCellColor;
            }
        }

        UpdateBrushVisibility();
    }

    public void SetPreviewVisible(bool _Visible)
    {
        if (m_BrushGroundLight != null)
            m_BrushGroundLight.SetActive(_Visible);
        if (m_BrushesPrefab != null)
            m_BrushesPrefab.SetActive(_Visible);

        if (_Visible && m_SkinScrollRect != null)
        {
            Canvas.ForceUpdateCanvases();
            m_SkinScrollRect.verticalNormalizedPosition = 1f;
        }

        int skinCount = GameService != null && GameService.m_Skins != null ? GameService.m_Skins.Count : 0;
        for (int i = 0; i < m_SkinButtons.Count; ++i)
        {
            if (m_SkinButtons[i] != null)
                m_SkinButtons[i].gameObject.SetActive(_Visible && i < skinCount);
        }

        UpdateBrushVisibility();
    }

    private void OnBackButton()
    {
        MainMenuView mainMenuView = MainMenuView.Instance;
        if (mainMenuView != null)
            mainMenuView.Transition(true);

        SetPreviewVisible(false);
        Transition(false);
    }

    protected override void OnGamePhaseChanged(GamePhase _GamePhase)
    {
        base.OnGamePhaseChanged(_GamePhase);

        if (_GamePhase != GamePhase.MAIN_MENU && m_Visible)
        {
            SetPreviewVisible(false);
            Transition(false);
        }
    }

    private void SetPreview(int _Index)
    {
        if (m_BrushesPrefab == null || GameService == null || GameService.m_Skins == null)
            return;
        if (_Index < 0 || _Index >= GameService.m_Skins.Count)
            return;

        m_BrushesPrefab.GetComponent<BrushMainMenu>().Set(GameService.m_Skins[_Index]);
    }

    public void SelectSkin(int _Index)
    {
        if (GameService == null || GameService.m_Skins == null)
            return;
        if (_Index < 0 || _Index >= GameService.m_Skins.Count)
            return;

        m_IdSkin = _Index;
        if (m_IdSkin >= GameService.m_Skins.Count)
            m_IdSkin = 0;

        m_SelectedIndex = m_IdSkin;

        if (m_StatsService != null)
            m_StatsService.FavoriteSkin = m_IdSkin;

        GameService.m_PlayerSkinID = m_IdSkin;
        GameService.SetColor(GameService.ComputeCurrentPlayerColor(true, 0));

        RefreshSkinModels();
        SetPreview(_Index);
    }

    protected override void Update()
    {
        base.Update();

        if (m_PreviewRoot != null)
            m_PreviewRoot.Rotate(Vector3.up, 20f * Time.deltaTime, Space.World);

        for (int i = 0; i < m_SkinBrushes.Count; ++i)
        {
            BrushMainMenu brush = m_SkinBrushes[i];
            if (brush == null || !brush.gameObject.activeInHierarchy || brush.transform.parent == null)
                continue;
            Transform brushRotation = brush.transform.parent;
            if (brushRotation != null)
                brushRotation.Rotate(Vector3.up, 20f * Time.deltaTime, Space.World);
        }
    }
}
