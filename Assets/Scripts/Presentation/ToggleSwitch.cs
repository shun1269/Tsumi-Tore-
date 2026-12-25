using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Toggle を、つまみが左右に動くスイッチとして見せる。
/// </summary>
[RequireComponent(typeof(Toggle))]
public class ToggleSwitch : MonoBehaviour
{
    private const float Duration = 0.15f;

    [SerializeField] private Image _track;
    [SerializeField] private RectTransform _knob;
    [SerializeField] private float _knobOffset; // 中央からつまみまでの距離
    [SerializeField] private Color _offColor = Color.gray;
    [SerializeField] private Color _onColor = Color.white;

    private void Awake()
    {
        var toggle = GetComponent<Toggle>();
        toggle.onValueChanged.AddListener(Animate);
        Animate(toggle.isOn);
    }

    private void Animate(bool isOn)
    {
        _knob.DOKill();
        _knob.DOAnchorPos(new Vector2(isOn ? _knobOffset : -_knobOffset, 0f), Duration)
            .SetEase(Ease.OutQuad).SetLink(gameObject);
        _track.DOKill();
        _track.DOColor(isOn ? _onColor : _offColor, Duration).SetLink(gameObject);
    }
}
