using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Zenject;

public class SkinSelectionView : View<SkinSelectionView>
{
    [Header("Navigation")]
    public Button m_BackButton;

    [Header("Preview")]
    public Transform m_PreviewRoot;
    public BrushMainMenu m_PreviewBrush;

    [Header("Skin List")]
    public RectTransform m_SkinListContent;
    public Button m_SkinItemTemplate;

    private const int c_SkinCount = 12;
    private static readonly Color c_SelectedCellColor = new Color(0.45f, 0.32f, 1f, 1f);
    private static readonly Color c_NormalCellColor = new Color(0.16f, 0.14f, 0.28f, 1f);

    private readonly List<Button> m_SkinButtons = new List<Button>();
    private readonly List<Image> m_SkinCells = new List<Image>();
    private readonly List<Image> m_SkinIcons = new List<Image>();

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

        BuildSkinList();

        if (GameService == null || GameService.m_Skins == null || GameService.m_Skins.Count == 0)
            return;

        m_SelectedIndex = Mathf.Clamp(
            m_StatsService != null ? m_StatsService.FavoriteSkin : 0,
            0,
            GameService.m_Skins.Count - 1);

        for (int i = 0; i < m_SkinIcons.Count; ++i)
        {
            bool valid = i < GameService.m_Skins.Count;
            Image icon = m_SkinIcons[i];

            if (icon != null)
            {
                icon.gameObject.SetActive(valid);
                if (valid)
                {
                    SkinData skin = GameService.m_Skins[i];
                    icon.color = skin != null && skin.Color != null && skin.Color.m_Colors.Count > 0
                        ? skin.Color.m_Colors[0]
                        : Color.white;
                }
            }

            if (m_SkinCells[i] != null)
                m_SkinCells[i].color = i == m_SelectedIndex ? c_SelectedCellColor : c_NormalCellColor;
        }

        ShowPreview(m_SelectedIndex);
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

    private void BuildSkinList()
    {
        if (m_SkinItemTemplate == null || m_SkinListContent == null)
            return;

        for (int i = 0; i < c_SkinCount; ++i)
        {
            Button button = Instantiate(m_SkinItemTemplate, m_SkinListContent);
            button.gameObject.SetActive(true);
            button.name = "SkinItem_" + i.ToString("00");
            button.transform.localScale = Vector3.one;

            Image cell = button.GetComponent<Image>();
            Image icon = button.transform.childCount > 0 ? button.transform.GetChild(0).GetComponent<Image>() : null;

            int index = i;
            button.onClick.AddListener(() => SelectSkin(index));

            m_SkinButtons.Add(button);
            m_SkinCells.Add(cell);
            m_SkinIcons.Add(icon);
        }

        m_SkinItemTemplate.gameObject.SetActive(false);
    }

    private void OnBackButton()
    {
        MainMenuView mainMenuView = MainMenuView.Instance;
        if (mainMenuView != null)
            mainMenuView.Transition(true);

        Transition(false);
    }

    private void ShowPreview(int _Index)
    {
        if (m_PreviewBrush == null || GameService == null || GameService.m_Skins == null)
            return;
        if (_Index < 0 || _Index >= GameService.m_Skins.Count)
            return;

        m_PreviewBrush.Set(GameService.m_Skins[_Index]);
    }

    public void SelectSkin(int _Index)
    {
        if (GameService == null || GameService.m_Skins == null)
            return;
        if (_Index < 0 || _Index >= GameService.m_Skins.Count)
            return;

        m_SelectedIndex = _Index;

        if (m_StatsService != null)
            m_StatsService.FavoriteSkin = _Index;

        GameService.m_PlayerSkinID = _Index;
        GameService.SetColor(GameService.ComputeCurrentPlayerColor(true, 0));

        for (int i = 0; i < m_SkinIcons.Count; ++i)
        {
            bool valid = i < GameService.m_Skins.Count;
            Image icon = m_SkinIcons[i];

            if (icon != null)
            {
                icon.gameObject.SetActive(valid);
                if (valid)
                {
                    SkinData skin = GameService.m_Skins[i];
                    icon.color = skin != null && skin.Color != null && skin.Color.m_Colors.Count > 0
                        ? skin.Color.m_Colors[0]
                        : Color.white;
                }
            }

            if (m_SkinCells[i] != null)
                m_SkinCells[i].color = i == _Index ? c_SelectedCellColor : c_NormalCellColor;
        }

        ShowPreview(_Index);
    }

    protected override void Update()
    {
        base.Update();

        if (m_PreviewRoot != null)
            m_PreviewRoot.Rotate(Vector3.up, 20f * Time.deltaTime, Space.World);

        for (int i = 0; i < m_SkinIcons.Count; ++i)
        {
            Image icon = m_SkinIcons[i];
            if (icon != null && icon.gameObject.activeSelf)
                icon.rectTransform.Rotate(Vector3.forward, -12f * Time.deltaTime);
        }
    }
}
