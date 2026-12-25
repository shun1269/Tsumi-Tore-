using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using VContainer;

/// <summary>
/// タイトル画面。練習するDPCを選び、練習シーンへ進む。
/// </summary>
public class TitleController : MonoBehaviour
{
    private const string PracticeSceneName = "PracticeScene";

    [SerializeField] private Button _kurumaButton;
    [SerializeField] private Button _limeButton;
    [SerializeField] private SceneFader _fader;
    [SerializeField] private CanvasGroup[] _entranceGroups; // 上から順に浮かび上がらせる要素

    private GameContext _context;
    private GameObject _lastSelected;

    [Inject]
    public void Construct(GameContext context)
    {
        _context = context;
    }

    private void Start()
    {
        if (_kurumaButton == null)
        {
            Debug.LogError("UIがありません。メニューの Tools > 積みトレ > UIをセットアップ を実行してください。", this);
            return;
        }

        _kurumaButton.onClick.AddListener(() => StartPractice(GameMode.Kuruma));
        _limeButton.onClick.AddListener(() => StartPractice(GameMode.Lime));

        // 前回選んだものを選んでおく
        Button initial = _context.SelectedMode == GameMode.Lime ? _limeButton : _kurumaButton;
        _lastSelected = initial.gameObject;
        EventSystem.current.SetSelectedGameObject(_lastSelected);

        PlayEntrance();
    }

    // 何もない場所をクリックすると選択が外れ、キーで操作できなくなるので元に戻す
    private void Update()
    {
        EventSystem eventSystem = EventSystem.current;
        if (eventSystem.currentSelectedGameObject != null)
        {
            _lastSelected = eventSystem.currentSelectedGameObject;
        }
        else if (_lastSelected != null)
        {
            eventSystem.SetSelectedGameObject(_lastSelected);
        }
    }

    private void PlayEntrance()
    {
        for (int i = 0; i < _entranceGroups.Length; i++)
        {
            CanvasGroup group = _entranceGroups[i];
            var rect = (RectTransform)group.transform;
            Vector2 position = rect.anchoredPosition;
            float delay = 0.1f + i * 0.08f;

            group.alpha = 0f;
            rect.anchoredPosition = position + Vector2.down * 24f;
            group.DOFade(1f, 0.4f).SetDelay(delay).SetLink(gameObject);
            rect.DOAnchorPos(position, 0.4f).SetDelay(delay).SetEase(Ease.OutCubic).SetLink(gameObject);
        }
    }

    private void StartPractice(GameMode mode)
    {
        _context.SelectedMode = mode;
        _fader.LoadScene(PracticeSceneName);
    }
}
