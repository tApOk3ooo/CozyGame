using System.Threading;
using CozyGame.Audio;
using CozyGame.Data;
using CozyGame.VFX;
using UnityEngine;

namespace CozyGame.Interaction
{
    public enum ContainerType
    {
        Bag = 0,
        Box = 1
    }

    public enum ContainerOpenState
    {
        Closed = 0,
        Opened = 1,
        Empty = 2
    }

    public sealed class ContainerOpenable : MonoBehaviour
    {
        [Header("Setup")]
        [SerializeField] private ContainerType _containerType;
        [SerializeField] private FigurePoolSO _figurePool;
        [SerializeField] private Rigidbody _rigidbody;
        [SerializeField] private Collider _outerCollider;
        [SerializeField] private Collider[] _cavityColliders;
        [SerializeField] private Collider _topGuardCollider;
        [SerializeField] private Collider _lidCollider;
        [SerializeField] private Collider _openHandleCollider;
        [SerializeField] private Collider _closeHandleCollider;
        [SerializeField] private Collider _pullHandleCollider;
        [SerializeField] private Transform _figureAnchor;

        [Header("Bag Tear Visual")]
        [SerializeField] private Transform _tearStrip;
        [SerializeField] private Vector3 _tearOffset = new Vector3(0.22f, 0.04f, 0f);

        [Header("Box Lid Visual")]
        [SerializeField] private Transform _lidPivot;
        [SerializeField] private float _lidOpenAngle = -115f;

        [Header("Figure Physics & Pull")]
        [SerializeField] private Vector3 _insideLocalOffset = Vector3.zero;
        [SerializeField] private float _extractHeightLocal = 0.21f;
        [SerializeField, Range(0.2f, 1f)] private float _insideScale = 0.48f;
        [SerializeField, Range(0.4f, 0.95f)] private float _openSnapThreshold = 0.80f;
        [SerializeField, Range(0.05f, 0.6f)] private float _closeSnapThreshold = 0.35f;
        [SerializeField, Range(0.4f, 0.95f)] private float _pullSnapThreshold = 0.78f;
        [SerializeField] private float _autoCompleteDuration = 0.22f;

        [Header("Filler VFX")]
        [SerializeField] private FillerType _fillerType;
        [SerializeField] private ParticleSystem _fillerVfx;
        [SerializeField] private Transform _fillerEmitPoint;

        private bool _isOpen;
        private bool _isEmpty;
        private float _openProgress;
        private float _tearDirectionSign;
        private float _pullTargetHeight;
        private float _pullTargetLocalX;
        private Vector3 _tearStartLocalPos;
        private Quaternion _lidClosedLocalRot;
        private GrabbablePhysicsObject _spawnedFigure;
        private Collider _figureCollider;
        private bool _isAutoCompleting;
        private int _remainingSpills = 3;
        private float _spillCooldownTimer;
        private bool _hasEmittedBagTearFiller;

        public ContainerType Type => _containerType;
        public ContainerOpenState State => _isEmpty ? ContainerOpenState.Empty : (_isOpen ? ContainerOpenState.Opened : ContainerOpenState.Closed);
        public bool IsLidOpen => _isOpen;
        public bool HasLidProgress => _openProgress > 0.05f;
        public bool IsAutoCompleting => _isAutoCompleting;
        public float PullSpan => Mathf.Max(0.05f, _extractHeightLocal - _insideLocalOffset.y);
        public Collider OpenHandleCollider => (_containerType == ContainerType.Box ? _openProgress <= 0.05f : !_isOpen) ? _openHandleCollider : null;
        public Collider CloseHandleCollider => _containerType == ContainerType.Box && _openProgress > 0.05f ? _closeHandleCollider : null;
        public Collider PullHandleCollider => _isOpen && !_isEmpty ? _pullHandleCollider : null;

        private void Awake()
        {
            if (_tearStrip != null)
            {
                _tearStartLocalPos = _tearStrip.localPosition;
            }

            if (_lidPivot != null)
            {
                _lidClosedLocalRot = _lidPivot.localRotation;
            }

            SetCavityActive(false);
            SetTopGuardActive(false);
            RefreshHandles();
        }

        private void Update()
        {
            if (_spillCooldownTimer > 0f)
            {
                _spillCooldownTimer -= Time.deltaTime;
            }

            if (!_isOpen || _remainingSpills <= 0 || _spillCooldownTimer > 0f)
            {
                return;
            }

            if (Vector3.Dot(transform.up, Vector3.down) > 0.25f)
            {
                FillerPool pool = FillerPool.Instance;
                if (pool != null)
                {
                    EmitFiller(pool.Config.SpillVfxCount, pool.Config.SpillPhysicalCount);
                    _remainingSpills--;
                    _spillCooldownTimer = pool.Config.SpillCooldown;
                }
            }
        }

        private void OnCollisionEnter(Collision collision)
        {
            ProcessLidCollision(collision, isContinuous: false);
        }

        private void OnCollisionStay(Collision collision)
        {
            ProcessLidCollision(collision, isContinuous: true);
        }

        public void EnterInspectSession()
        {
            PrepareContents();

            if (_isOpen && !_isEmpty)
            {
                ActivateFigurePhysics();
            }
        }

        public void ExitInspectSession()
        {
            if (_spawnedFigure != null)
            {
                _figureCollider.enabled = false;
                _spawnedFigure.SetCavityPhysicsMode(false);
                _spawnedFigure.transform.SetParent(_figureAnchor, false);
                _spawnedFigure.transform.SetLocalPositionAndRotation(_insideLocalOffset, Quaternion.identity);
                _spawnedFigure.transform.localScale = Vector3.one * _insideScale;
            }

            SetCavityActive(false);
            SetTopGuardActive(false);
        }

        public bool AdvanceOpen(float deltaProgress, float localTearSign)
        {
            if (_isOpen || _isAutoCompleting)
            {
                return false;
            }

            if (_containerType == ContainerType.Bag)
            {
                if (_tearDirectionSign == 0f && Mathf.Abs(localTearSign) > 0.01f)
                {
                    _tearDirectionSign = Mathf.Sign(localTearSign);
                }

                float signedStep = _tearDirectionSign != 0f ? deltaProgress * _tearDirectionSign : 0f;
                _openProgress = Mathf.Clamp01(_openProgress + signedStep);

                if (_openProgress <= 0.001f)
                {
                    _openProgress = 0f;
                    _tearDirectionSign = 0f;
                }
            }
            else
            {
                _openProgress = Mathf.Clamp01(_openProgress + deltaProgress);
            }

            ApplyOpenVisual(_openProgress);

            if (_openProgress >= 1f)
            {
                FinishOpening();
                return true;
            }

            return false;
        }

        public bool AdvanceBoxLid(float signedDeltaProgress)
        {
            if (_containerType != ContainerType.Box || _isAutoCompleting)
            {
                return false;
            }

            float previousProgress = _openProgress;
            _openProgress = Mathf.Clamp01(_openProgress + signedDeltaProgress);
            ApplyOpenVisual(_openProgress);

            if (_openProgress >= 1f && !_isOpen)
            {
                FinishOpening();
                return true;
            }

            if (_isOpen && _openProgress <= 0.70f)
            {
                HideContentsForClosing();
            }

            if (previousProgress > 0f && _openProgress <= 0f)
            {
                FinishClosing();
                return true;
            }

            RefreshHandles();
            return false;
        }

        public async Awaitable HandleBoxReleaseAsync(CancellationToken token)
        {
            if (_containerType != ContainerType.Box || _isAutoCompleting)
            {
                return;
            }

            if (_openProgress >= _openSnapThreshold && !_isOpen)
            {
                await TryFinishOpenAsync(token);
            }
            else if (_openProgress <= _closeSnapThreshold && _openProgress > 0f)
            {
                await TryFinishCloseAsync(token);
            }
        }

        public bool AdvanceClose(float deltaProgress)
        {
            return AdvanceBoxLid(-deltaProgress);
        }

        public async Awaitable<bool> TryFinishOpenAsync(CancellationToken token)
        {
            if (_isOpen || _isAutoCompleting || _openProgress < _openSnapThreshold)
            {
                return false;
            }

            _isAutoCompleting = true;
            float start = _openProgress;
            float elapsed = 0f;

            while (elapsed < _autoCompleteDuration)
            {
                float t = Mathf.SmoothStep(0f, 1f, elapsed / _autoCompleteDuration);
                _openProgress = Mathf.Lerp(start, 1f, t);
                ApplyOpenVisual(_openProgress);
                await Awaitable.NextFrameAsync(token);
                elapsed += Time.deltaTime;
            }

            _openProgress = 1f;
            ApplyOpenVisual(1f);
            FinishOpening();
            _isAutoCompleting = false;
            return true;
        }

        public async Awaitable<bool> TryFinishCloseAsync(CancellationToken token)
        {
            return await TryFinishCloseAsync(token, _closeSnapThreshold);
        }

        private async Awaitable<bool> TryFinishCloseAsync(CancellationToken token, float maxAllowedProgress)
        {
            if (_containerType != ContainerType.Box || _isAutoCompleting || _openProgress > maxAllowedProgress || _openProgress <= 0f)
            {
                return false;
            }

            if (_isOpen)
            {
                HideContentsForClosing();
            }

            _isAutoCompleting = true;
            float start = _openProgress;
            float elapsed = 0f;

            while (elapsed < _autoCompleteDuration)
            {
                float t = Mathf.SmoothStep(0f, 1f, elapsed / _autoCompleteDuration);
                _openProgress = Mathf.Lerp(start, 0f, t);
                ApplyOpenVisual(_openProgress);
                await Awaitable.NextFrameAsync(token);
                elapsed += Time.deltaTime;
            }

            _openProgress = 0f;
            ApplyOpenVisual(0f);
            FinishClosing();
            _isAutoCompleting = false;
            return true;
        }

        public void BeginPhysicalPull()
        {
            if (!_isOpen || _isEmpty || _spawnedFigure == null)
            {
                return;
            }

            Vector3 localPos = _figureAnchor.InverseTransformPoint(_spawnedFigure.CurrentPosition);
            _pullTargetHeight = localPos.y;
            _pullTargetLocalX = localPos.x;
            SetTopGuardActive(false);
            _spawnedFigure.BeginGrab(_spawnedFigure.CurrentPosition);
        }

        public GrabbablePhysicsObject AdvancePhysicalPull(float deltaHeight, float deltaHorizontal)
        {
            if (!_isOpen || _isEmpty || _spawnedFigure == null || _isAutoCompleting)
            {
                return null;
            }

            _pullTargetHeight = Mathf.Clamp(_pullTargetHeight + deltaHeight, _insideLocalOffset.y - 0.04f, _extractHeightLocal + 0.08f);
            _pullTargetLocalX = Mathf.Clamp(_pullTargetLocalX + deltaHorizontal, -0.04f, 0.04f);

            Vector3 targetLocal = new Vector3(_pullTargetLocalX, _pullTargetHeight, _insideLocalOffset.z);
            _spawnedFigure.SetGrabTarget(_figureAnchor.TransformPoint(targetLocal));

            float currentLocalY = _figureAnchor.InverseTransformPoint(_spawnedFigure.CurrentPosition).y;
            if (currentLocalY >= _extractHeightLocal)
            {
                return CompleteExtraction();
            }

            return null;
        }

        public async Awaitable<GrabbablePhysicsObject> ReleaseOrSnapPullAsync(CancellationToken token)
        {
            if (!_isOpen || _isEmpty || _spawnedFigure == null || _isAutoCompleting)
            {
                return null;
            }

            float currentLocalY = _figureAnchor.InverseTransformPoint(_spawnedFigure.CurrentPosition).y;
            float ratio = Mathf.InverseLerp(_insideLocalOffset.y, _extractHeightLocal, currentLocalY);

            if (ratio < _pullSnapThreshold)
            {
                _spawnedFigure.SetCavityPhysicsMode(true);
                SetTopGuardActive(true);
                return null;
            }

            _isAutoCompleting = true;
            float startY = currentLocalY;
            float elapsed = 0f;

            while (elapsed < _autoCompleteDuration)
            {
                float t = Mathf.SmoothStep(0f, 1f, elapsed / _autoCompleteDuration);
                float targetY = Mathf.Lerp(startY, _extractHeightLocal + 0.02f, t);
                _spawnedFigure.SetGrabTarget(_figureAnchor.TransformPoint(new Vector3(0f, targetY, _insideLocalOffset.z)));
                await Awaitable.NextFrameAsync(token);
                elapsed += Time.deltaTime;
            }

            _isAutoCompleting = false;
            return CompleteExtraction();
        }

        private void ProcessLidCollision(Collision collision, bool isContinuous)
        {
            if (_containerType != ContainerType.Box || _openProgress <= 0.05f || _isAutoCompleting || _rigidbody.isKinematic)
            {
                return;
            }

            float impact = collision.relativeVelocity.magnitude;
            float impulse = collision.impulse.magnitude;
            if (!isContinuous && impact < 0.15f && impulse < 0.05f)
            {
                return;
            }

            if (isContinuous && impact < 0.08f && impulse < 0.01f)
            {
                return;
            }

            Vector3 closeDir = Vector3.Cross(_lidPivot.right, _lidCollider.transform.position - _lidPivot.position).normalized;
            int count = collision.contactCount;

            for (int i = 0; i < count; i++)
            {
                ContactPoint contact = collision.GetContact(i);
                if (contact.thisCollider != _lidCollider || contact.otherCollider == _figureCollider)
                {
                    continue;
                }

                if (contact.otherCollider.TryGetComponent(out FillerPiece _))
                {
                    continue;
                }

                // ContactPoint.normal points from thisCollider toward otherCollider, so push force on lid is -contact.normal.
                if (Vector3.Dot(-contact.normal, closeDir) > 0.05f)
                {
                    float closeAmount = isContinuous
                        ? Mathf.Max(Time.fixedDeltaTime * 5f, Mathf.Clamp(impact * 0.4f, 0.08f, 0.5f))
                        : Mathf.Clamp(Mathf.Max(impact * 0.75f, impulse * 0.25f), 0.35f, 1f);

                    AdvanceBoxLid(-closeAmount);
                    float snapLimit = isContinuous ? _closeSnapThreshold : 0.55f;
                    if (_openProgress > 0f && _openProgress <= snapLimit)
                    {
                        _ = TryFinishCloseAsync(destroyCancellationToken, snapLimit);
                    }
                    break;
                }
            }
        }

        private void PrepareContents()
        {
            if (_isEmpty || _spawnedFigure != null)
            {
                return;
            }

            FigureDefinitionSO def = _figurePool.PickRandomFigure();
            if (def == null)
            {
                return;
            }

            GameObject instance = Instantiate(def.Prefab, _figureAnchor);
            instance.transform.SetLocalPositionAndRotation(_insideLocalOffset, Quaternion.identity);
            instance.transform.localScale = Vector3.one * _insideScale;

            _spawnedFigure = instance.GetComponent<GrabbablePhysicsObject>();
            _figureCollider = _spawnedFigure.GetComponent<Collider>();
            _figureCollider.enabled = false;
            _spawnedFigure.SetCavityPhysicsMode(false);
            _spawnedFigure.gameObject.SetActive(_isOpen);
        }

        private void FinishOpening()
        {
            _isOpen = true;
            RefreshHandles();

            SoundId openSound = _containerType == ContainerType.Bag
                ? SoundId.BagTear
                : SoundId.BoxOpen;
            Vector3 soundPos = _openHandleCollider != null
                ? _openHandleCollider.bounds.center
                : transform.position;
            AudioManager.Instance?.PlayAtPoint(openSound, soundPos);

            if (!_isEmpty)
            {
                ActivateFigurePhysics();
            }

            if (_containerType == ContainerType.Bag && !_hasEmittedBagTearFiller)
            {
                _hasEmittedBagTearFiller = true;
                FillerPool pool = FillerPool.Instance;
                if (pool != null)
                {
                    EmitFiller(pool.Config.BagTearVfxCount, pool.Config.BagTearPhysicalCount);
                }
            }
        }

        private void HideContentsForClosing()
        {
            _isOpen = false;
            SetCavityActive(false);
            SetTopGuardActive(false);

            if (_spawnedFigure != null)
            {
                _figureCollider.enabled = false;
                _spawnedFigure.SetCavityPhysicsMode(false);
                _spawnedFigure.transform.SetParent(_figureAnchor, false);
                _spawnedFigure.transform.SetLocalPositionAndRotation(_insideLocalOffset, Quaternion.identity);
                _spawnedFigure.transform.localScale = Vector3.one * _insideScale;
                _spawnedFigure.gameObject.SetActive(false);
            }

            RefreshHandles();
        }

        private void FinishClosing()
        {
            HideContentsForClosing();
        }

        private void ActivateFigurePhysics()
        {
            if (_spawnedFigure == null)
            {
                return;
            }

            SetCavityActive(true);
            SetTopGuardActive(true);
            _spawnedFigure.gameObject.SetActive(true);
            _figureCollider.enabled = true;
            _spawnedFigure.SetCavityPhysicsMode(true);
        }

        private GrabbablePhysicsObject CompleteExtraction()
        {
            _isEmpty = true;
            RefreshHandles();
            SetCavityActive(false);
            SetTopGuardActive(false);

            FillerPool pool = FillerPool.Instance;
            if (pool != null)
            {
                EmitFiller(pool.Config.ExtractVfxCount, pool.Config.ExtractPhysicalCount);
            }

            GrabbablePhysicsObject extracted = _spawnedFigure;
            _spawnedFigure = null;

            if (extracted != null)
            {
                extracted.transform.SetParent(null, true);
                extracted.transform.localScale = Vector3.one;
                _figureCollider.enabled = true;
                extracted.EndGrab();
                extracted.SetInspectMode(true);
            }

            return extracted;
        }

        private void EmitFiller(int vfxCount, int physicalCount)
        {
            SoundId fillerSound = _fillerType == FillerType.FoamPeanut
                ? SoundId.StyrofoamPour
                : SoundId.PaperPour;
            Vector3 emitPos = _fillerEmitPoint != null
                ? _fillerEmitPoint.position
                : transform.position;
            AudioManager.Instance?.PlayAtPoint(fillerSound, emitPos);

            if (_fillerVfx != null)
            {
                _fillerVfx.Emit(vfxCount);
            }

            FillerPool pool = FillerPool.Instance;
            if (pool != null && _fillerEmitPoint != null)
            {
                Vector3 ejectDir = (_fillerEmitPoint.up + Vector3.up).normalized;
                pool.SpawnBurst(_fillerType, _fillerEmitPoint.position, ejectDir, physicalCount);
            }
        }

        private void SetCavityActive(bool active)
        {
            _outerCollider.enabled = !active;
            for (int i = 0; i < _cavityColliders.Length; i++)
            {
                _cavityColliders[i].enabled = active;
            }
        }

        private void SetTopGuardActive(bool active)
        {
            if (_topGuardCollider != null)
            {
                _topGuardCollider.enabled = active;
            }
        }

        private void ApplyOpenVisual(float progress)
        {
            if (_containerType == ContainerType.Bag && _tearStrip != null)
            {
                float dir = _tearDirectionSign != 0f ? _tearDirectionSign : 1f;
                Vector3 offset = new Vector3(_tearOffset.x * dir, _tearOffset.y, _tearOffset.z);
                _tearStrip.localPosition = Vector3.Lerp(_tearStartLocalPos, _tearStartLocalPos + offset, progress);
                if (progress >= 1f)
                {
                    _tearStrip.gameObject.SetActive(false);
                }
            }
            else if (_containerType == ContainerType.Box && _lidPivot != null)
            {
                _lidPivot.localRotation = _lidClosedLocalRot * Quaternion.Euler(_lidOpenAngle * progress, 0f, 0f);
            }
        }

        private void RefreshHandles()
        {
            if (_containerType == ContainerType.Box)
            {
                _openHandleCollider.enabled = _openProgress <= 0.05f;
                _pullHandleCollider.enabled = _isOpen && !_isEmpty;
                if (_closeHandleCollider != null)
                {
                    _closeHandleCollider.enabled = _openProgress > 0.05f;
                }
                return;
            }

            _openHandleCollider.enabled = !_isOpen;
            _pullHandleCollider.enabled = _isOpen && !_isEmpty;
            if (_closeHandleCollider != null)
            {
                _closeHandleCollider.enabled = false;
            }
        }
    }
}
