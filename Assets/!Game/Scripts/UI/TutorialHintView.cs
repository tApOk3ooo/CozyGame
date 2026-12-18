using CozyGame.Input;
using CozyGame.Interaction;
using TMPro;
using UnityEngine;

namespace CozyGame.UI
{
    public sealed class TutorialHintView : MonoBehaviour
    {
        [SerializeField] private GameInputReader _input;
        [SerializeField] private PhysicsHandGrabber _grabber;
        [SerializeField] private ContainerInspector _inspector;
        [SerializeField] private CanvasGroup _canvasGroup;
        [SerializeField] private TMP_Text _hintText;
        [SerializeField] private float _walkDismissTime = 0.4f;
        [SerializeField] private float _fadeSpeed = 8f;

        private bool _hasWalked;
        private float _walkTimer;
        private float _targetAlpha = 1f;
        private GrabbablePhysicsObject _hoveredTarget;
        private ContainerOpenable _inspectedContainer;
        private ContainerOpenState _lastInspectState;
        private bool _lastLidOpen;
        private bool _lastLidProgress;

        private void OnEnable()
        {
            _grabber.HoverChanged += HandleHoverChanged;
            _inspector.Entered += HandleInspectEntered;
            _inspector.Exited += HandleInspectExited;
            RefreshHint();
        }

        private void Update()
        {
            if (!_hasWalked && _input.MoveInput.sqrMagnitude > 0.01f)
            {
                _walkTimer += Time.deltaTime;
                if (_walkTimer >= _walkDismissTime)
                {
                    _hasWalked = true;
                    RefreshHint();
                }
            }

            if (_inspectedContainer != null
                && (_inspectedContainer.State != _lastInspectState
                    || _inspectedContainer.IsLidOpen != _lastLidOpen
                    || _inspectedContainer.HasLidProgress != _lastLidProgress))
            {
                _lastInspectState = _inspectedContainer.State;
                _lastLidOpen = _inspectedContainer.IsLidOpen;
                _lastLidProgress = _inspectedContainer.HasLidProgress;
                RefreshInspectText();
            }

            _canvasGroup.alpha = Mathf.MoveTowards(_canvasGroup.alpha, _targetAlpha, _fadeSpeed * Time.deltaTime);
        }

        private void OnDisable()
        {
            _grabber.HoverChanged -= HandleHoverChanged;
            _inspector.Entered -= HandleInspectEntered;
            _inspector.Exited -= HandleInspectExited;
        }

        private void HandleHoverChanged(GrabbablePhysicsObject target)
        {
            _hoveredTarget = target;
            RefreshHint();
        }

        private void HandleInspectEntered(GrabbablePhysicsObject target)
        {
            if (target.TryGetComponent(out _inspectedContainer))
            {
                _lastInspectState = _inspectedContainer.State;
                _lastLidOpen = _inspectedContainer.IsLidOpen;
                _lastLidProgress = _inspectedContainer.HasLidProgress;
            }

            RefreshHint();
        }

        private void HandleInspectExited(GrabbablePhysicsObject target)
        {
            _inspectedContainer = null;
            RefreshHint();
        }

        private void RefreshHint()
        {
            if (_inspectedContainer != null)
            {
                _targetAlpha = 1f;
                RefreshInspectText();
                return;
            }

            if (_hoveredTarget != null)
            {
                _targetAlpha = 1f;
                bool isOpenable = _hoveredTarget.TryGetComponent(out ContainerOpenable openable)
                    && !(openable.Type == ContainerType.Bag && openable.State == ContainerOpenState.Empty);
                _hintText.SetText(isOpenable
                    ? "ЛКМ (клик) - открыть  |  ЛКМ (удержать) — взять"
                    : "ЛКМ - взять  |  ЛКМ×2 — выровнять  |  ЛКМ+ПКМ — крутить");
                return;
            }

            if (!_hasWalked)
            {
                _targetAlpha = 1f;
                _hintText.SetText("WASD - ходить");
                return;
            }

            _targetAlpha = 0f;
        }

        private void RefreshInspectText()
        {
            if (_inspectedContainer.Type == ContainerType.Box)
            {
                if (!_inspectedContainer.IsLidOpen && !_inspectedContainer.HasLidProgress)
                {
                    _hintText.SetText("Потяните крышку вверх  |  ПКМ (удержать) — крутить  |  ПКМ (клик) — выход");
                }
                else if (!_inspectedContainer.IsLidOpen)
                {
                    _hintText.SetText("Крышку вверх — открыть  |  вниз — закрыть  |  ПКМ — крутить/выход");
                }
                else if (_inspectedContainer.State == ContainerOpenState.Opened)
                {
                    _hintText.SetText("Потяните фигурку вверх  |  Крышку вниз — закрыть  |  ПКМ — крутить/выход");
                }
                else
                {
                    _hintText.SetText("Потяните крышку вниз — закрыть  |  ПКМ (удержать) — крутить  |  ПКМ (клик) — выход");
                }
                return;
            }

            if (_inspectedContainer.State == ContainerOpenState.Closed)
            {
                _hintText.SetText("Потяните ленту влево или вправо  |  ПКМ (удержать) — крутить  |  ПКМ (клик) — выход");
            }
            else if (_inspectedContainer.State == ContainerOpenState.Opened)
            {
                _hintText.SetText("Потяните фигурку вверх  |  ПКМ (удержать) — крутить  |  ПКМ (клик) — выход");
            }
            else
            {
                _targetAlpha = 0f;
            }
        }
    }
}
