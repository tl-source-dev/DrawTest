using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class DebugView : View<DebugView>
{
    private const string c_BoosterOnText = "Booster Mode : On";
    private const string c_BoosterOffText = "Booster Mode : Off";
    private const string c_SkinMenuOnText = "Skin Menu : On";
    private const string c_SkinMenuOffText = "Skin Menu : Off";

    [Header("Menu")]
    public Button m_CloseButton;
    public Button m_BoosterModeButton;
    public TMP_Text m_BoosterModeText;
    public Button m_SkinMenuButton;
    public TMP_Text m_SkinMenuText;
    public Button m_ResetBoosterButton;

    private bool m_BoosterModeOn = true;
    private bool m_SkinMenuOn = true;

    protected override void Awake()
    {
        base.Awake();

        if (m_CloseButton != null)
            m_CloseButton.onClick.AddListener(OnCloseButton);
        if (m_BoosterModeButton != null)
            m_BoosterModeButton.onClick.AddListener(OnBoosterModeButton);
        if (m_SkinMenuButton != null)
            m_SkinMenuButton.onClick.AddListener(OnSkinMenuButton);
        if (m_ResetBoosterButton != null)
            m_ResetBoosterButton.onClick.AddListener(OnResetBoosterButton);

        UpdateTexts();
    }

    protected override void OnDestroySpecific()
    {
        base.OnDestroySpecific();

        if (m_CloseButton != null)
            m_CloseButton.onClick.RemoveListener(OnCloseButton);
        if (m_BoosterModeButton != null)
            m_BoosterModeButton.onClick.RemoveListener(OnBoosterModeButton);
        if (m_SkinMenuButton != null)
            m_SkinMenuButton.onClick.RemoveListener(OnSkinMenuButton);
        if (m_ResetBoosterButton != null)
            m_ResetBoosterButton.onClick.RemoveListener(OnResetBoosterButton);
    }

    protected override void OnGamePhaseChanged(GamePhase _GamePhase)
    {
        base.OnGamePhaseChanged(_GamePhase);

        if (_GamePhase != GamePhase.MAIN_MENU && m_Visible)
        {
            RestoreBrushSelectModel();
            Transition(false);
        }
    }

    private void OnCloseButton()
    {
        MainMenuView mainMenuView = MainMenuView.Instance;
        if (mainMenuView != null)
            mainMenuView.Transition(true);

        RestoreBrushSelectModel();
        Transition(false);
    }

    private void RestoreBrushSelectModel()
    {
        MainMenuView mainMenuView = MainMenuView.Instance;
        if (mainMenuView != null)
            mainMenuView.SetBrushSelectModelVisible(true);
    }

    private void OnBoosterModeButton()
    {
        m_BoosterModeOn = !m_BoosterModeOn;
        UpdateBoosterText();

        MainMenuView mainMenuView = MainMenuView.Instance;
        if (mainMenuView != null)
            mainMenuView.SetBoosterButtonVisible(m_BoosterModeOn);
    }

    private void OnSkinMenuButton()
    {
        m_SkinMenuOn = !m_SkinMenuOn;
        UpdateSkinMenuText();

        MainMenuView mainMenuView = MainMenuView.Instance;
        if (mainMenuView != null)
            mainMenuView.SetSkinMenuVisible(m_SkinMenuOn);
    }

    private void OnResetBoosterButton()
    {
        PlayerPrefs.SetInt(Constants.c_BoosterLevelSave, 1);
        PlayerPrefs.Save();

        MainMenuView mainMenuView = MainMenuView.Instance;
        if (mainMenuView != null)
            mainMenuView.RefreshBoosterLevelText();
    }

    private void UpdateTexts()
    {
        UpdateBoosterText();
        UpdateSkinMenuText();
    }

    private void UpdateBoosterText()
    {
        if (m_BoosterModeText != null)
            m_BoosterModeText.text = m_BoosterModeOn ? c_BoosterOnText : c_BoosterOffText;
    }

    private void UpdateSkinMenuText()
    {
        if (m_SkinMenuText != null)
            m_SkinMenuText.text = m_SkinMenuOn ? c_SkinMenuOnText : c_SkinMenuOffText;
    }
}
