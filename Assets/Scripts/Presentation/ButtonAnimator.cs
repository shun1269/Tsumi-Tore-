using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// ボタンを選んだときに、少し拡大して枠の色を変える。マウスを乗せたときもキー操作と同じく選択状態にする。
/// </summary>
[RequireComponent(typeof(Selectable))]
public class ButtonAnimator : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
{
    private const float Duration = 0.15f;

    [SerializeField] private Graphic _outline;
    [SerializeField] private Color _normalColor = Color.gray;
    [SerializeField] private Color _selectedColor = Color.white;
    [SerializeField] private float _selectedScale = 1.04f;
    [SerializeField] private bool _keepsSelectionOnExit;

    private Tween _scaleTween;

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (GetComponent<Selectable>().IsInteractable())
        {
            EventSystem.current.SetSelectedGameObject(gameObject);
        }
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (!_keepsSelectionOnExit && EventSystem.current.currentSelectedGameObject == gameObject)
        {
            EventSystem.current.SetSelectedGameObject(null);
        }
    }

    public void OnSelect(BaseEventData eventData)
    {
        Animate(_selectedScale, _selectedColor);
    }

    public void OnDeselect(BaseEventData eventData)
    {
        Animate(1f, _normalColor);
    }

    private void Animate(float scale, Color color)
    {
        // transform.DOKill() だと、タイトルの登場アニメーション（移動）まで止めてしまう
        _scaleTween?.Kill();
        _scaleTween = transform.DOScale(scale, Duration).SetEase(Ease.OutQuad).SetLink(gameObject);

        if (_outline != null)
        {
            _outline.DOKill();
            _outline.DOColor(color, Duration).SetLink(gameObject);
        }
    }
}
