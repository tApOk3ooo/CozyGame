using UnityEngine;

namespace CozyGame.Audio
{
    public enum PhysicsAudioProfile
    {
        Box = 0,
        Bag = 1,
        PlasticFigure = 2,
        MetalFigure = 3
    }

    public sealed class PhysicsSurfaceAudio : MonoBehaviour
    {
        [SerializeField] private PhysicsAudioProfile _profile;
        [SerializeField] private Rigidbody _rigidbody;

        [Header("Impact Tuning")]
        [SerializeField] private float _minImpactSpeed = 0.6f;
        [SerializeField] private float _maxImpactSpeed = 6f;
        [SerializeField] private float _impactCooldown = 0.08f;

        [Header("Slide Tuning")]
        [SerializeField] private float _minSlideSpeed = 0.35f;
        [SerializeField] private float _maxSlideSpeed = 3.5f;
        [SerializeField] private float _slideCooldown = 0.22f;

        private float _nextImpactTime;
        private float _nextSlideTime;

        private void OnCollisionEnter(Collision collision)
        {
            if (Time.time < _nextImpactTime)
            {
                return;
            }

            float impactSpeed = collision.relativeVelocity.magnitude;
            if (impactSpeed < _minImpactSpeed)
            {
                return;
            }

            _nextImpactTime = Time.time + _impactCooldown;
            float volumeScale = Mathf.InverseLerp(_minImpactSpeed, _maxImpactSpeed, impactSpeed);
            volumeScale = Mathf.Lerp(0.25f, 1f, volumeScale);

            Vector3 point = collision.contactCount > 0
                ? collision.GetContact(0).point
                : transform.position;

            SoundId soundId = ResolveImpactSound(collision);
            AudioManager.Instance?.PlayAtPoint(soundId, point, volumeScale);
        }

        private void OnCollisionStay(Collision collision)
        {
            if (Time.time < _nextSlideTime || collision.contactCount == 0)
            {
                return;
            }

            ContactPoint contact = collision.GetContact(0);
            Vector3 velocity = _rigidbody.linearVelocity;
            Vector3 tangentialVelocity = velocity - Vector3.Project(velocity, contact.normal);
            float slideSpeed = tangentialVelocity.magnitude;

            if (slideSpeed < _minSlideSpeed)
            {
                return;
            }

            _nextSlideTime = Time.time + _slideCooldown;
            float volumeScale = Mathf.InverseLerp(_minSlideSpeed, _maxSlideSpeed, slideSpeed);
            volumeScale = Mathf.Lerp(0.15f, 0.85f, volumeScale);

            SoundId soundId = ResolveSlideSound();
            AudioManager.Instance?.PlayAtPoint(soundId, contact.point, volumeScale);
        }

        private SoundId ResolveImpactSound(Collision collision)
        {
            if (_profile == PhysicsAudioProfile.Box)
            {
                return SoundId.BoxDrop;
            }

            if (_profile == PhysicsAudioProfile.Bag)
            {
                return SoundId.BagDrop;
            }

            bool hitDynamicBody = collision.rigidbody != null && !collision.rigidbody.isKinematic;
            if (_profile == PhysicsAudioProfile.MetalFigure)
            {
                return hitDynamicBody ? SoundId.MetalFigureHit : SoundId.MetalFigureDrop;
            }

            return hitDynamicBody ? SoundId.PlasticFigureHit : SoundId.PlasticFigureDrop;
        }

        private SoundId ResolveSlideSound()
        {
            switch (_profile)
            {
                case PhysicsAudioProfile.Box:
                    return SoundId.BoxSlide;
                case PhysicsAudioProfile.Bag:
                    return SoundId.BagRub;
                case PhysicsAudioProfile.MetalFigure:
                    return SoundId.MetalFigureSlide;
                default:
                    return SoundId.PlasticFigureSlide;
            }
        }
    }
}
