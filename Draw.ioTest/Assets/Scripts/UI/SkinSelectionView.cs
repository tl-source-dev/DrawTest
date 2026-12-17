using System.Collections.Generic;
using DG.Tweening;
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
    public Transform m_PreviewRoot;

    [Header("Skin List")]
    public RectTransform m_SkinListContent;
    public Button m_SkinItemTemplate;
    public Sprite m_StarSprite;

    private const int c_SkinCount = 12;
    private const int c_Columns = 3;
    private const int c_BurstStarCount = 12;
    private const int c_StarPoolSize = 36;
    private const float c_StarSize = 36f;
    private const float c_Spacing = 20f;
    private const float c_FallbackContentWidth = 1202f;
    private const string c_StencilMaterialFolder = "Materials/SkinBrushStencil";
    private static readonly Color c_SelectedCellColor = new Color(0.45f, 0.32f, 1f, 1f);
    private static readonly Color c_NormalCellColor = new Color(0.16f, 0.14f, 0.28f, 1f);

    private readonly List<Button> m_SkinButtons = new List<Button>();
    private readonly List<Image> m_SkinCells = new List<Image>();
    private readonly List<BrushMainMenu> m_SkinBrushes = new List<BrushMainMenu>();
    private readonly List<Vector2> m_CellPositions = new List<Vector2>();
    private readonly List<Image> m_StarPool = new List<Image>();
    private int m_StarCursor;

    private ScrollRect m_SkinScrollRect;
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
        m_CellPositions.Clear();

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
            Vector2 targetPos = new Vector2(
                startX + col * (cellSize + c_Spacing),
                -(c_Spacing + row * (cellSize + c_Spacing) + cellSize * 0.5f));
            rect.anchoredPosition = targetPos;
            m_CellPositions.Add(targetPos);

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

        m_SkinScrollRect = root.GetComponent<ScrollRect>();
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

        string normalizedBrushName = NormalizeName(brushName);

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
            string key = GetBrushPartKey(normalizedBrushName, renderer.gameObject.name);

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
        Material[] materials = Resources.LoadAll<Material>(c_StencilMaterialFolder);
        for (int i = 0; i < materials.Length; ++i)
        {
            Material material = materials[i];
            string[] parts = material.name.Split('_');
            if (parts.Length < 3)
                continue;

            string partName = parts[parts.Length - 1];
            string brushName = string.Join("_", parts, 1, parts.Length - 2);
            s_StencilBrushMaterials[GetBrushPartKey(NormalizeName(brushName), partName)] = material;
        }
    }

    private static string GetBrushPartKey(string _NormalizedBrushName, string _PartName)
    {
        return _NormalizedBrushName + "|" + NormalizeName(_PartName);
    }

    private static string NormalizeName(string _Name)
    {
        char[] buffer = new char[_Name.Length];
        int length = 0;
        for (int i = 0; i < _Name.Length; ++i)
        {
            char c = char.ToLowerInvariant(_Name[i]);
            if (char.IsLetterOrDigit(c))
                buffer[length++] = c;
        }
        return new string(buffer, 0, length);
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
            EnsureStarPool();
            TryBuildSkinList();
            SyncSelectedSkin();
            ScrollToSelectedSkin();
            PlayCellEntrance();
        }
        else
        {
            StopCellTweens();
            DestroyStarPool();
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

        bool sameSkin = _Index == m_SelectedIndex;
        BrushMainMenu previewBrush = m_BrushesPrefab != null ? m_BrushesPrefab.GetComponent<BrushMainMenu>() : null;
        bool previewReady = previewBrush != null && previewBrush.m_Current != null;

        m_SelectedIndex = _Index;

        if (m_StatsService != null)
            m_StatsService.FavoriteSkin = m_SelectedIndex;

        GameService.m_PlayerSkinID = m_SelectedIndex;

        if (!sameSkin || !previewReady)
        {
            GameService.SetColor(GameService.ComputeCurrentPlayerColor(true, 0));
            SetPreview(_Index);
        }

        RefreshSkinCells();
        PlaySelectionBurst(_Index);
    }

    private void PlayCellEntrance()
    {
        for (int i = 0; i < m_SkinButtons.Count; ++i)
        {
            Button button = m_SkinButtons[i];
            if (button == null || i >= m_CellPositions.Count)
                continue;

            RectTransform rect = button.GetComponent<RectTransform>();
            Vector2 target = m_CellPositions[i];

            rect.DOKill();
            button.transform.DOKill();

            rect.anchoredPosition = target + new Vector2(0f, -40f);
            button.transform.localScale = Vector3.one * 0.8f;

            float delay = i * 0.035f;
            rect.DOAnchorPos(target, 0.4f).SetDelay(delay).SetEase(Ease.OutBack);
            button.transform.DOScale(Vector3.one, 0.4f).SetDelay(delay).SetEase(Ease.OutBack);
        }
    }

    private void StopCellTweens()
    {
        for (int i = 0; i < m_SkinButtons.Count; ++i)
        {
            if (m_SkinButtons[i] == null)
                continue;
            m_SkinButtons[i].GetComponent<RectTransform>().DOKill();
            m_SkinButtons[i].transform.DOKill();
        }
    }

    private void EnsureStarPool()
    {
        if (m_StarPool.Count > 0 || m_StarSprite == null || m_SkinListContent == null)
            return;

        for (int i = 0; i < c_StarPoolSize; ++i)
        {
            GameObject star = new GameObject("SelectionStar", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            star.transform.SetParent(m_SkinListContent, false);

            RectTransform rect = (RectTransform)star.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(c_StarSize, c_StarSize);

            Image image = star.GetComponent<Image>();
            image.sprite = m_StarSprite;
            image.raycastTarget = false;
            star.SetActive(false);

            m_StarPool.Add(image);
        }
        m_StarCursor = 0;
    }

    private void DestroyStarPool()
    {
        for (int i = 0; i < m_StarPool.Count; ++i)
        {
            if (m_StarPool[i] != null)
                Destroy(m_StarPool[i].gameObject);
        }
        m_StarPool.Clear();
        m_StarCursor = 0;
    }

    private void PlaySelectionBurst(int _Index)
    {
        if (m_StarSprite == null || _Index < 0 || _Index >= m_SkinButtons.Count)
            return;

        Button cell = m_SkinButtons[_Index];
        if (cell == null)
            return;

        EnsureStarPool();
        if (m_StarPool.Count == 0)
            return;

        Color color = GameService != null && GameService.m_Skins != null && _Index < GameService.m_Skins.Count
            ? GameService.m_Skins[_Index].Color.m_Colors[0]
            : c_SelectedCellColor;
        Color bright = Color.Lerp(color, Color.white, 0.35f);
        Color transparent = new Color(bright.r, bright.g, bright.b, 0f);
        Vector2 center = ((RectTransform)cell.transform).anchoredPosition;

        for (int i = 0; i < c_BurstStarCount; ++i)
        {
            Image image = m_StarPool[m_StarCursor];
            m_StarCursor = (m_StarCursor + 1) % m_StarPool.Count;

            GameObject star = image.gameObject;
            RectTransform rect = (RectTransform)image.transform;
            rect.DOKill();
            image.DOKill();

            star.SetActive(true);
            rect.anchoredPosition = center;
            rect.localRotation = Quaternion.identity;
            rect.localScale = Vector3.one * 0.2f;
            image.color = bright;

            float angle = i * (360f / c_BurstStarCount) + Random.Range(-18f, 18f);
            Vector2 dir = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));
            float distance = Random.Range(100f, 180f);

            float duration = 0.65f + Random.Range(0f, 0.15f);
            rect.DOAnchorPos(center + dir * distance, duration).SetEase(Ease.OutQuad);
            rect.DORotate(new Vector3(0f, 0f, Random.Range(-180f, 180f)), duration).SetEase(Ease.OutCubic);
            image.DOColor(transparent, duration).SetEase(Ease.InQuad).OnComplete(() => star.SetActive(false));

            Sequence scaleSeq = DOTween.Sequence();
            scaleSeq.Append(rect.DOScale(Vector3.one * 1.3f, 0.16f).SetEase(Ease.OutBack));
            scaleSeq.Append(rect.DOScale(Vector3.zero, duration - 0.16f).SetEase(Ease.InQuad));
        }
    }

    protected override void Update()
    {
        base.Update();

        if (m_PreviewRoot != null)
            m_PreviewRoot.RotateAround(m_PreviewRoot.position, m_PreviewRoot.up, Time.deltaTime * 20f);

        for (int i = 0; i < m_SkinBrushes.Count; ++i)
        {
            BrushMainMenu brush = m_SkinBrushes[i];
            if (brush == null || !brush.gameObject.activeInHierarchy || brush.transform.parent == null)
                continue;
            Transform brushRotation = brush.transform.parent;
            if (brushRotation != null)
                brushRotation.RotateAround(brushRotation.position, brushRotation.up, Time.deltaTime * 20f);
        }
    }
}
