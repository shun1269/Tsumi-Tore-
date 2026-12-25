using DG.Tweening;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// シーンの開始時に画面を明るくし、別のシーンへ移るときに暗くする。
/// </summary>
[RequireComponent(typeof(CanvasGroup))]
public class SceneFader : MonoBehaviour
{
    private const float Duration = 0.25f;

    private CanvasGroup _group;
    private bool _isLeaving;

    private void Awake()
    {
        _group = GetComponent<CanvasGroup>();
    }

    private void Start()
    {
        _group.alpha = 1f;
        _group.blocksRaycasts = false;
        _group.DOFade(0f, Duration).SetLink(gameObject);
    }

    public void LoadScene(string sceneName)
    {
        if (_isLeaving)
        {
            return;
        }

        _isLeaving = true;
        _group.blocksRaycasts = true;
        _group.DOKill();
        _group.DOFade(1f, Duration).SetLink(gameObject).OnComplete(() => SceneManager.LoadScene(sceneName));
    }
}
