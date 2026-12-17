using CozyGame.Input;
using CozyGame.Interaction;
using UnityEngine;
using UnityEngine.UI;

namespace CozyGame.UI
{
    public sealed class HandCursorView : MonoBehaviour
    {
        [SerializeField] private GameInputReader _input;
        [SerializeField] private PhysicsHandGrabber _handGrabber;
        [SerializeField] private RectTransform _cursorTransform;
        [SerializeField] private Image _cursorImage;
        [SerializeField] private Sprite _idleHandSprite;
        [SerializeField] private Sprite _hoverHandSprite;
        [SerializeField] private Sprite _grabHandSprite;
        [SerializeField] private Sprite _rotateHandSprite;

        private void OnEnable()
        {
            Cursor.visible = false;
            Cursor.lockState = CursorLockMode.Confined;
            _handGrabber.CursorStateChanged += HandleCursorStateChanged;
        }

        private void LateUpdate()
        {
            if (Cursor.lockState == CursorLockMode.Locked)
            {
                return;
            }

            _cursorTransform.position = _input.PointerPosition;
        }

        private void OnDisable()
        {
            _handGrabber.CursorStateChanged -= HandleCursorStateChanged;
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;
        }

        private void HandleCursorStateChanged(HandCursorState state)
        {
            switch (state)
            {
                case HandCursorState.Idle:
                    _cursorImage.sprite = _idleHandSprite;
                    break;
                case HandCursorState.Hover:
                    _cursorImage.sprite = _hoverHandSprite;
                    break;
                case HandCursorState.Grabbing:
                    _cursorImage.sprite = _grabHandSprite;
                    break;
                case HandCursorState.Rotating:
                    _cursorImage.sprite = _rotateHandSprite;
                    break;
            }
        }
    }
}
