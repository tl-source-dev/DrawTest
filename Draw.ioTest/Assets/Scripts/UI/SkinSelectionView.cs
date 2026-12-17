using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;
using Zenject;

public class SkinSelectionView : View<SkinSelectionView>
{
    [Header("Navigation")]
    public Button m_BackButton;

    [Header("Preview")]
    public GameObject m_BrushGroundLight;
    public GameObject m_BrushesPrefab;
    public Transform m_PreviewRoot;

    [Header("Skin List")]
    public RectTransform m_SkinListContent;
    public Button m_SkinItemTemplate;

    private const int c_SkinCount = 12;
    private const int c_Columns = 3;
    private const float c_Spacing = 20f;
    private const float c_FallbackContentWidth = 1202f;
    private const string c_StencilMaterialFolder = "Materials/SkinBrushStencil/";
    private static readonly Color c_SelectedCellColor = new Color(0.45f, 0.32f, 1f, 1f);
    private static readonly Color c_NormalCellColor = new Color(0.16f, 0.14f, 0.28f, 1f);

    private readonly List<Button> m_SkinButtons = new List<Button>();
    private readonly List<Image> m_SkinCells = new List<Image>();
    private readonly List<BrushMainMenu> m_SkinBrushes = new List<BrushMainMenu>();

    private ScrollRect m_SkinScrollRect;
    private Material m_StencilWriterMaterial;
    private static Dictionary<string, Material> s_StencilBrushMaterials;
    private IStatsService m_StatsService;
    private int m_SelectedIndex;
    private float m_CellSize;
    private int m_BuiltSkinCount = -1;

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

        SetupScrollRect();
        TryBuildSkinList();

        if (!IsSkinDataReady())
            return;

        SyncSelectedSkin();
    }

    protected override void OnDestroySpecific()
    {
        base.OnDestroySpecific();

        if (m_BackButton != null)
            m_BackButton.onClick.RemoveListener(OnBackButton);

        if (m_StencilWriterMaterial != null)
            Destroy(m_StencilWriterMaterial);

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
            return c_FallbackContentWidth;

        Vector2 reference = scaler.referenceResolution;
        if (reference.x <= 0f || reference.y <= 0f)
            return c_FallbackContentWidth;

        float logWidth = Mathf.Log((float)Screen.width / reference.x, 2f);
        float logHeight = Mathf.Log((float)Screen.height / reference.y, 2f);
        float scaleFactor = Mathf.Pow(2f, Mathf.Lerp(logWidth, logHeight, scaler.matchWidthOrHeight));

        float logicalWidth = (float)Screen.width / Mathf.Max(0.0001f, scaleFactor);
        return Mathf.Max(600f, logicalWidth - 40f);
    }

    private bool IsSkinDataReady()
    {
        return GameService != null && GameService.m_Skins != null && GameService.m_Skins.Count > 0;
    }

    private int GetAvailableSkinCount()
    {
        return IsSkinDataReady() ? Mathf.Min(c_SkinCount, GameService.m_Skins.Count) : 0;
    }

    private void TryBuildSkinList()
    {
        int skinCount = GetAvailableSkinCount();
        if (skinCount <= 0)
            return;

        if (m_BuiltSkinCount == skinCount)
            return;

        BuildSkinList();
        m_BuiltSkinCount = skinCount;
    }

    private void BuildSkinList()
    {
        if (m_SkinItemTemplate == null || m_SkinListContent == null)
            return;

        for (int i = 0; i < m_SkinButtons.Count; ++i)
        {
            if (m_SkinButtons[i] != null)
                Destroy(m_SkinButtons[i].gameObject);
        }
        m_SkinButtons.Clear();
        m_SkinCells.Clear();
        m_SkinBrushes.Clear();

        for (int i = 0; i < m_SkinListContent.childCount; ++i)
            m_SkinListContent.GetChild(i).gameObject.SetActive(false);

        float contentWidth = GetContentWidth();
        float cellSize = (contentWidth - c_Spacing * (c_Columns + 1)) / c_Columns;
        float gridWidth = c_Columns * cellSize + (c_Columns - 1) * c_Spacing;
        float startX = -gridWidth * 0.5f + cellSize * 0.5f;
        m_CellSize = cellSize;

        int skinCount = GetAvailableSkinCount();
        int rows = Mathf.CeilToInt(skinCount / (float)c_Columns);
        float gridHeight = c_Spacing + rows * (cellSize + c_Spacing);
        m_SkinListContent.sizeDelta = new Vector2(m_SkinListContent.sizeDelta.x, gridHeight);

        for (int i = 0; i < c_SkinCount; ++i)
        {
            Button button = Instantiate(m_SkinItemTemplate, m_SkinListContent, false);
            button.gameObject.SetActive(true);
            button.name = "SkinItem_" + i.ToString("00");

            RectTransform rect = button.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(cellSize, cellSize);

            int col = i % c_Columns;
            int row = i / c_Columns;
            rect.anchoredPosition = new Vector2(
                startX + col * (cellSize + c_Spacing),
                -(c_Spacing + row * (cellSize + c_Spacing) + cellSize * 0.5f));

            Image cell = button.GetComponent<Image>();
            BrushMainMenu brush = button.GetComponentInChildren<BrushMainMenu>(true);

            int index = i;
            button.onClick.AddListener(() => SelectSkin(index));

            m_SkinButtons.Add(button);
            m_SkinCells.Add(cell);
            m_SkinBrushes.Add(brush);

            if (i < skinCount && brush != null)
            {
                brush.Set(GameService.m_Skins[i]);
                ApplyBrushStencil(brush);
            }
        }
    }

    private void SetupScrollRect()
    {
        Transform viewport = m_SkinListContent != null ? m_SkinListContent.parent : null;
        Transform root = viewport != null ? viewport.parent : null;
        if (root == null)
            return;

        if (viewport.GetComponent<RectMask2D>() == null)
            viewport.gameObject.AddComponent<RectMask2D>();

        Image stencilImage = viewport.GetComponent<Image>();
        if (stencilImage == null)
            stencilImage = viewport.gameObject.AddComponent<Image>();
        stencilImage.color = Color.white;
        stencilImage.raycastTarget = false;
        stencilImage.material = CreateStencilWriterMaterial();

        m_SkinScrollRect = root.GetComponent<ScrollRect>();
    }

    private Material CreateStencilWriterMaterial()
    {
        Shader shader = Shader.Find("UI/Default");
        if (shader == null)
            return null;

        Material material = new Material(shader);
        material.name = "SkinListStencilWriter";
        material.SetFloat("_Stencil", 1f);
        material.SetFloat("_StencilComp", (float)CompareFunction.Always);
        material.SetFloat("_StencilOp", (float)StencilOp.Replace);
        material.SetFloat("_StencilReadMask", 255f);
        material.SetFloat("_StencilWriteMask", 1f);
        material.SetFloat("_ColorMask", 0f);
        material.SetFloat("_UseUIAlphaClip", 0f);
        material.DisableKeyword("UNITY_UI_ALPHACLIP");
        material.renderQueue = 3000;
        m_StencilWriterMaterial = material;
        return material;
    }

    private void ApplyBrushStencil(BrushMainMenu _Brush)
    {
        Brush brush = _Brush.GetComponentInChildren<Brush>(true);
        if (brush == null)
            return;

        string brushName = brush.gameObject.name;
        int cloneIndex = brushName.IndexOf("(Clone)");
        if (cloneIndex >= 0)
            brushName = brushName.Substring(0, cloneIndex).TrimEnd();

        EnsureStencilBrushMaterials();

        HashSet<Renderer> tintedRenderers = new HashSet<Renderer>();
        if (brush.m_Renderers != null)
        {
            for (int i = 0; i < brush.m_Renderers.Count; ++i)
            {
                if (brush.m_Renderers[i] != null)
                    tintedRenderers.Add(brush.m_Renderers[i]);
            }
        }

        Renderer[] renderers = _Brush.GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < renderers.Length; ++i)
        {
            Renderer renderer = renderers[i];
            string key = brushName + "|" + renderer.gameObject.name;

            Material material;
            if (!s_StencilBrushMaterials.TryGetValue(key, out material) || material == null)
                continue;

            bool tinted = tintedRenderers.Contains(renderer);

            renderer.sharedMaterial = material;

            if (!tinted)
                renderer.SetPropertyBlock(null);
        }
    }

    private static void EnsureStencilBrushMaterials()
    {
        if (s_StencilBrushMaterials != null)
            return;

        s_StencilBrushMaterials = new Dictionary<string, Material>();
        LoadStencilBrushMaterial("Brush_1", "Rouleau", "SkinBrushStencil_Brush1_Rouleau");
        LoadStencilBrushMaterial("Brush_1", "Poignee", "SkinBrushStencil_Brush1_Poignee");
        LoadStencilBrushMaterial("Brush_1", "Manche", "SkinBrushStencil_Brush1_Manche");
        LoadStencilBrushMaterial("Brush_4", "Poignee", "SkinBrushStencil_Brush4_Poignee");
        LoadStencilBrushMaterial("Brush_4", "Poils", "SkinBrushStencil_Brush4_Poils");
        LoadStencilBrushMaterial("Brush_4", "Manche", "SkinBrushStencil_Brush4_Manche");
    }

    private static void LoadStencilBrushMaterial(string _BrushName, string _PartName, string _MaterialName)
    {
        Material material = Resources.Load<Material>(c_StencilMaterialFolder + _MaterialName);
        if (material != null)
            s_StencilBrushMaterials[_BrushName + "|" + _PartName] = material;
    }

    private void RefreshSkinCells()
    {
        if (!IsSkinDataReady())
            return;

        UpdateSkinButtonsActive(m_Visible);
        UpdateSelectionColors();
    }

    private void UpdateSkinButtonsActive(bool _Visible)
    {
        int skinCount = GetAvailableSkinCount();
        for (int i = 0; i < m_SkinButtons.Count; ++i)
        {
            bool active = _Visible && i < skinCount;

            if (m_SkinButtons[i] != null)
                m_SkinButtons[i].gameObject.SetActive(active);
            if (m_SkinBrushes[i] != null)
                m_SkinBrushes[i].gameObject.SetActive(active);
        }
    }

    private void UpdateSelectionColors()
    {
        int skinCount = GetAvailableSkinCount();

        for (int i = 0; i < m_SkinCells.Count; ++i)
        {
            if (i >= skinCount)
                break;
            if (m_SkinCells[i] != null)
                m_SkinCells[i].color = i == m_SelectedIndex ? c_SelectedCellColor : c_NormalCellColor;
        }
    }

    public void SetPreviewVisible(bool _Visible)
    {
        if (m_BrushGroundLight != null)
            m_BrushGroundLight.SetActive(_Visible);
        if (m_BrushesPrefab != null)
            m_BrushesPrefab.SetActive(_Visible);

        if (_Visible)
        {
            TryBuildSkinList();
            SyncSelectedSkin();
            ScrollToSelectedSkin();
        }
        else
        {
            UpdateSkinButtonsActive(false);
        }
    }

    private void ScrollToSelectedSkin()
    {
        if (m_SkinScrollRect == null || m_SkinListContent == null || m_SkinScrollRect.viewport == null)
            return;

        Canvas.ForceUpdateCanvases();

        float contentHeight = m_SkinListContent.rect.height;
        float viewportHeight = m_SkinScrollRect.viewport.rect.height;
        float maxOffset = contentHeight - viewportHeight;
        if (maxOffset <= 0f)
        {
            m_SkinScrollRect.verticalNormalizedPosition = 1f;
            return;
        }

        int row = m_SelectedIndex / c_Columns;
        float cellCenter = c_Spacing + row * (m_CellSize + c_Spacing) + m_CellSize * 0.5f;
        float offset = Mathf.Clamp(cellCenter - viewportHeight * 0.5f, 0f, maxOffset);
        m_SkinScrollRect.verticalNormalizedPosition = 1f - offset / maxOffset;
    }

    private void SyncSelectedSkin()
    {
        if (!IsSkinDataReady())
            return;

        int favoriteSkin = m_StatsService != null ? m_StatsService.FavoriteSkin : m_SelectedIndex;
        m_SelectedIndex = Mathf.Clamp(favoriteSkin, 0, GameService.m_Skins.Count - 1);

        RefreshSkinCells();
        SetPreview(m_SelectedIndex);
    }

    private void Hide()
    {
        SetPreviewVisible(false);
        Transition(false);
    }

    private void OnBackButton()
    {
        MainMenuView mainMenuView = MainMenuView.Instance;
        if (mainMenuView != null)
        {
            mainMenuView.SyncSelectedSkin();
            mainMenuView.Transition(true);
            mainMenuView.SetBrushSelectModelVisible(true);
        }

        Hide();
    }

    protected override void OnGamePhaseChanged(GamePhase _GamePhase)
    {
        base.OnGamePhaseChanged(_GamePhase);

        if (_GamePhase != GamePhase.MAIN_MENU && m_Visible)
            Hide();
    }

    private void SetPreview(int _Index)
    {
        if (m_BrushesPrefab == null || GameService == null || GameService.m_Skins == null)
            return;
        if (_Index < 0 || _Index >= GameService.m_Skins.Count)
            return;

        BrushMainMenu brush = m_BrushesPrefab.GetComponent<BrushMainMenu>();
        if (brush == null)
            return;

        brush.Set(GameService.m_Skins[_Index]);
    }

    public void SelectSkin(int _Index)
    {
        if (GameService == null || GameService.m_Skins == null)
            return;
        if (_Index < 0 || _Index >= GameService.m_Skins.Count)
            return;

        m_SelectedIndex = _Index;

        if (m_StatsService != null)
            m_StatsService.FavoriteSkin = m_SelectedIndex;

        GameService.m_PlayerSkinID = m_SelectedIndex;
        GameService.SetColor(GameService.ComputeCurrentPlayerColor(true, 0));

        RefreshSkinCells();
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
