using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Zenject;

public class MainMenuView : View<MainMenuView>
{
    private const string m_BestScorePrefix = "BEST SCORE ";

    public Text m_BestScoreText;
    public Image m_BestScoreBar;
    public GameObject m_BestScoreObject;
    public InputField m_InputField;
    public List<Image> m_ColoredImages;
    public List<Text> m_ColoredTexts;

    public GameObject m_BrushGroundLight;
    public GameObject m_BrushesPrefab;
    public int m_IdSkin = 0;
    public GameObject m_PointsPerRank;
    public RankingView m_RankingView;
    public Text m_LevelText;
    public Button m_SkinPanelButton;

    [Header("Debug")]
    public Button m_DebugButton;
    public Button m_BoosterButton;
    public GameObject m_BrushSelect;
    public GameObject m_BrushRotation;

    [Header("Ranks")]
    public string[] m_Ratings;

    private IStatsService m_StatsService;

    [Inject]
    public void Construct(IStatsService statsService)
    {
        m_StatsService = statsService;
    }

    protected override void Awake()
    {
        base.Awake();

        if (m_DebugButton != null)
            m_DebugButton.onClick.AddListener(OnDebugButton);

        m_IdSkin = m_StatsService.FavoriteSkin;
    }

    protected override void OnDestroySpecific()
    {
        base.OnDestroySpecific();

        if (m_DebugButton != null)
            m_DebugButton.onClick.RemoveListener(OnDebugButton);
    }

    public void OnDebugButton()
    {
        if (GameService.currentPhase != GamePhase.MAIN_MENU)
            return;

        DebugView debugView = DebugView.Instance;
        if (debugView == null)
            return;

        Transition(false);
        debugView.Transition(true);
        SetBrushSelectModelVisible(false);
    }

    public void SetBrushSelectModelVisible(bool _Visible)
    {
        if (m_BrushRotation != null)
            m_BrushRotation.SetActive(_Visible);
    }

    public void SyncSelectedSkin()
    {
        if (GameService == null || GameService.m_Skins == null || GameService.m_Skins.Count == 0)
            return;

        m_IdSkin = Mathf.Clamp(m_StatsService.FavoriteSkin, 0, GameService.m_Skins.Count - 1);
    }

    public void SetBoosterButtonVisible(bool _Visible)
    {
        if (m_BoosterButton != null)
            m_BoosterButton.gameObject.SetActive(_Visible);
    }

    public void SetSkinMenuVisible(bool _Visible)
    {
        if (m_BrushSelect != null)
            m_BrushSelect.SetActive(!_Visible);
        if (m_SkinPanelButton != null)
            m_SkinPanelButton.gameObject.SetActive(_Visible);
    }

    public void OnSkinPanelButton()
    {
        if (GameService.currentPhase != GamePhase.MAIN_MENU)
            return;

        SkinSelectionView skinSelectionView = SkinSelectionView.Instance;
        if (skinSelectionView == null)
            return;

        Transition(false);
        skinSelectionView.Transition(true);
        skinSelectionView.SetPreviewVisible(true);
        SetBrushSelectModelVisible(false);
    }

    public void OnPlayButton()
    {
        if (GameService.currentPhase == GamePhase.MAIN_MENU)
        {
            GameService.SetGameMode(GameMode.NORMAL);
            GameService.ChangePhase(GamePhase.LOADING);
        }
    }

    public void OnBoosterButton()
    {
        if (GameService.currentPhase == GamePhase.MAIN_MENU)
        {
            GameService.SetGameMode(GameMode.BOOSTER);
            GameService.ChangePhase(GamePhase.LOADING);
        }
    }

    protected override void OnGamePhaseChanged(GamePhase _GamePhase)
    {
        base.OnGamePhaseChanged(_GamePhase);

        switch (_GamePhase)
        {
            case GamePhase.MAIN_MENU:
                m_BrushGroundLight.SetActive(true);
                SyncSelectedSkin();
                SetBrushSelectModelVisible(true);
                Transition(true);
                break;

            case GamePhase.LOADING:
                m_BrushGroundLight.SetActive(false);
                SetBrushSelectModelVisible(false);
                m_BrushesPrefab.SetActive(false);

                if (m_Visible)
                    Transition(false);
                break;
        }
    }

    public void SetTitleColor(Color _Color)
    {
        m_BrushesPrefab.SetActive(true);
        int favoriteSkin = Mathf.Min(m_StatsService.FavoriteSkin, GameService.m_Skins.Count - 1);
        m_BrushesPrefab.GetComponent<BrushMainMenu>().Set(GameService.m_Skins[favoriteSkin]);
        string playerName = m_StatsService.GetNickname();

        if (playerName != null)
            m_InputField.text = playerName;

        for (int i = 0; i < m_ColoredImages.Count; ++i)
            m_ColoredImages[i].color = _Color;

        for (int i = 0; i < m_ColoredTexts.Count; i++)
            m_ColoredTexts[i].color = _Color;
            
        m_RankingView.gameObject.SetActive(true);
        m_RankingView.RefreshNormal();

        if (PlayerPrefs.HasKey(Constants.c_BoosterLevelSave) == false)
            PlayerPrefs.SetInt(Constants.c_BoosterLevelSave, 1);

        RefreshBoosterLevelText();
    }

    public void RefreshBoosterLevelText()
    {
        if (m_LevelText == null)
            return;

        int level = PlayerPrefs.GetInt(Constants.c_BoosterLevelSave, 1);
        m_LevelText.text = "Lvl " + level.ToString("00");
    }

    public void OnSetPlayerName(string _Name)
    {
        m_StatsService.SetNickname(_Name);
    }

    public string GetRanking(int _Rank)
    {
        return m_Ratings[_Rank];
    }

    public int GetRankingCount()
    {
        return m_Ratings.Length;
    }

    public void LeftButtonBrush()
    {
        ChangeBrush(m_IdSkin - 1);
    }

    public void RightButtonBrush()
    {
        ChangeBrush(m_IdSkin + 1);
    }

    public void ChangeBrush(int _NewBrush)
    {
        _NewBrush = Mathf.Clamp(_NewBrush, 0, GameService.m_Skins.Count);
        m_IdSkin = _NewBrush;
        if (m_IdSkin >= GameService.m_Skins.Count)
            m_IdSkin = 0;
        GameService.m_PlayerSkinID = m_IdSkin;
        m_BrushesPrefab.GetComponent<BrushMainMenu>().Set(GameService.m_Skins[m_IdSkin]);
        m_StatsService.FavoriteSkin = m_IdSkin;
        GameService.SetColor(GameService.ComputeCurrentPlayerColor(true, 0));
    }
}
