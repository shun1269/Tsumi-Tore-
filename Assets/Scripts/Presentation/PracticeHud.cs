using System;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 練習中の文字情報（進み具合・残りミノ数・結果）を表示する。
/// </summary>
public class PracticeHud : MonoBehaviour
{
    private static readonly Color TextColor = new Color32(0xF2, 0xF4, 0xF8, 0xFF);
    private static readonly Color MutedColor = new Color32(0x6B, 0x74, 0x88, 0xFF);
    private static readonly Color AccentColor = new Color32(0x4C, 0xC9, 0xF0, 0xFF);
    private static readonly Color SuccessColor = new Color32(0x4A, 0xDE, 0x80, 0xFF);
    private static readonly Color FailureColor = new Color32(0xF8, 0x71, 0x71, 0xFF);

    [Header("進み具合")]
    [SerializeField] private TMP_Text _modeText;
    [SerializeField] private TMP_Text _carryText;
    [SerializeField] private GameObject _progressRoot;
    [SerializeField] private Image _tsdDot;
    [SerializeField] private TMP_Text _tsdText;
    [SerializeField] private Image _perfectClearDot;
    [SerializeField] private TMP_Text _perfectClearText;
    [SerializeField] private TMP_Text _remainingText;

    [Header("連続モード")]
    [SerializeField] private Toggle _continuousToggle; // 成功したときだけ、結果のカードに出す
    [SerializeField] private TMP_Text _continuousOnText; // ON の間だけ、練習中も出す

    [Header("技の表示")]
    [SerializeField] private TMP_Text _calloutText;
    [SerializeField] private CanvasGroup _calloutGroup;

    [Header("結果")]
    [SerializeField] private CanvasGroup _resultGroup;
    [SerializeField] private RectTransform _resultCard;
    [SerializeField] private TMP_Text _resultTitleText;
    [SerializeField] private TMP_Text _resultMessageText;
    [SerializeField] private Button _nextButton;
    [SerializeField] private Button _retryButton; // 失敗したときだけ出す
    [SerializeField] private Button _continueButton; // 成功したときだけ出す
    [SerializeField] private Button _titleButton;

    private const float ResultCardHeight = 380f;
    private const float SuccessCardHeight = 440f; // 連続モードのスイッチの分だけ高い

    private GameState _shownState = GameState.Title;
    private int _minoLimit;
    private int _shownRemaining = -1;
    private bool _isResultShown;

    public event Action NextRequested;
    public event Action RetryRequested;
    public event Action ContinueRequested;
    public event Action TitleRequested;
    public event Action<bool> ContinuousChanged;

    /// <summary>必要な部品がそろっているか。セットアップが古いと false になる</summary>
    public bool IsSetUp => _continuousOnText != null;

    public bool IsContinuous
    {
        get => _continuousToggle.isOn;
        set => _continuousToggle.isOn = value;
    }

    private void Awake()
    {
        if (!IsSetUp)
        {
            return;
        }

        _nextButton.onClick.AddListener(() => Request(NextRequested));
        _retryButton.onClick.AddListener(() => Request(RetryRequested));
        _continueButton.onClick.AddListener(() => Request(ContinueRequested));
        _titleButton.onClick.AddListener(() => Request(TitleRequested));
        _continuousToggle.onValueChanged.AddListener(isOn =>
        {
            _continuousOnText.gameObject.SetActive(isOn);
            Request(() => ContinuousChanged?.Invoke(isOn));
        });
        _continuousOnText.gameObject.SetActive(_continuousToggle.isOn);

        _calloutGroup.alpha = 0f;
        _resultGroup.alpha = 0f;
        SetResultInteractable(false);
    }

    public void Render(PracticeSession practice, PlaySession session, bool showsGuide)
    {
        RenderHeader(practice, showsGuide);

        if (practice.State != _shownState)
        {
            RenderSteps(practice.State);
            PlayCallout(practice.State);
            _shownState = practice.State;
        }

        RenderRemaining(practice.State, session.PlacedCount);
        RenderResult(practice, session.IsGameOver);
    }

    private void RenderHeader(PracticeSession practice, bool showsGuide)
    {
        bool isFree = practice.State == GameState.FreePlay;
        _progressRoot.SetActive(!isFree);

        if (isFree)
        {
            _modeText.text = "自由プレイ";
            _carryText.text = "";
            return;
        }

        // お手本を隠している間は、答えになる情報も伏せておく
        bool hidesAnswer = practice.State == GameState.PracticePhase1_BuildTSD && !showsGuide;
        _modeText.text = hidesAnswer && practice.Mode == GameMode.Random ? "組み分け練習" : practice.Template.Name;
        _carryText.text = $"{practice.CarriedMino} 繰り越し"
            + (!hidesAnswer && practice.Template.IsMirrored ? "・左右反転" : "");
    }

    private void RenderSteps(GameState state)
    {
        bool isTsdStep = state == GameState.PracticePhase1_BuildTSD;
        bool isPerfectClearStep = state == GameState.PracticePhase2_BuildPC;

        // 失敗したときは、どの段階だったか分かるように直前の表示を残す
        if (!isTsdStep && !isPerfectClearStep)
        {
            return;
        }

        SetStep(_tsdDot, _tsdText, isTsdStep ? AccentColor : SuccessColor, isTsdStep ? TextColor : MutedColor);
        SetStep(_perfectClearDot, _perfectClearText,
            isPerfectClearStep ? AccentColor : MutedColor, isPerfectClearStep ? TextColor : MutedColor);

        Punch((isTsdStep ? _tsdDot : _perfectClearDot).transform, 0.6f);
    }

    private void SetStep(Image dot, TMP_Text label, Color dotColor, Color labelColor)
    {
        dot.DOKill();
        dot.DOColor(dotColor, 0.2f).SetLink(gameObject);
        label.DOKill();
        label.DOColor(labelColor, 0.2f).SetLink(gameObject);
    }

    private void PlayCallout(GameState state)
    {
        string text = state == GameState.PracticePhase2_BuildPC ? "T-SPIN DOUBLE"
            : state == GameState.Result_Success ? "PERFECT CLEAR"
            : null;
        if (text == null)
        {
            // 連続モードでは次のツモが始まるので、表示中の技名は消さずに自然に消えるのを待つ
            return;
        }

        _calloutGroup.DOKill();
        _calloutText.text = text;
        _calloutGroup.alpha = 1f;
        _calloutGroup.DOFade(0f, 0.4f).SetDelay(0.8f).SetLink(gameObject);

        Transform target = _calloutText.transform;
        target.DOKill();
        target.localScale = Vector3.one * 0.8f;
        target.DOScale(1f, 0.25f).SetEase(Ease.OutBack).SetLink(gameObject);
    }

    private void RenderRemaining(GameState state, int placedCount)
    {
        // 結果が出たあとは、その時点の段階の残り数を表示し続ける
        if (state == GameState.PracticePhase1_BuildTSD)
        {
            _minoLimit = PracticeSession.TsdMinoLimit;
        }
        else if (state == GameState.PracticePhase2_BuildPC)
        {
            _minoLimit = PracticeSession.PerfectClearMinoLimit;
        }

        int remaining = _minoLimit - placedCount;
        if (state == GameState.FreePlay || remaining == _shownRemaining)
        {
            return;
        }

        _shownRemaining = remaining;
        _remainingText.text = remaining.ToString();
        Punch(_remainingText.transform, 0.12f);
    }

    private void RenderResult(PracticeSession practice, bool isGameOver)
    {
        bool isSuccess = practice.State == GameState.Result_Success;
        bool isFreeOver = practice.State == GameState.FreePlay && isGameOver;
        bool shows = isSuccess || isFreeOver || practice.State == GameState.Result_Failed;
        if (shows == _isResultShown)
        {
            return;
        }

        _isResultShown = shows;
        SetResultInteractable(shows);
        _resultGroup.DOKill();
        _resultCard.DOKill();

        if (!shows)
        {
            _resultGroup.DOFade(0f, 0.12f).SetLink(gameObject);
            return;
        }

        _continueButton.gameObject.SetActive(isSuccess);
        _retryButton.gameObject.SetActive(!isSuccess);
        _continuousToggle.gameObject.SetActive(isSuccess);
        _resultCard.sizeDelta = new Vector2(_resultCard.sizeDelta.x, isSuccess ? SuccessCardHeight : ResultCardHeight);

        _resultTitleText.text = isSuccess ? "成功" : isFreeOver ? "ゲームオーバー" : "失敗";
        _resultTitleText.color = isSuccess ? SuccessColor : FailureColor;
        _resultMessageText.text = isFreeOver ? "ミノを置けなくなりました" : practice.ResultMessage;

        // 成功時は PERFECT CLEAR の表示を見せてから出す
        float delay = isSuccess ? 0.7f : 0.25f;
        _resultCard.localScale = Vector3.one * 0.92f;
        _resultGroup.DOFade(1f, 0.2f).SetDelay(delay).SetLink(gameObject);
        _resultCard.DOScale(1f, 0.3f).SetDelay(delay).SetEase(Ease.OutBack).SetLink(gameObject);
    }

    private void SetResultInteractable(bool isInteractable)
    {
        _resultGroup.interactable = isInteractable;
        _resultGroup.blocksRaycasts = isInteractable;
    }

    // ボタンを選択状態のまま残すと、次にハードドロップの Space で押されてしまう
    private static void Request(Action action)
    {
        EventSystem.current.SetSelectedGameObject(null);
        action?.Invoke();
    }

    private void Punch(Transform target, float strength)
    {
        target.DOKill(true);
        target.DOPunchScale(Vector3.one * strength, 0.25f, 1, 0f).SetLink(gameObject);
    }
}
