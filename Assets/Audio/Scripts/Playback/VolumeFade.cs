using UnityEngine;

namespace AngryKoala.Audio
{
    internal sealed class VolumeFade
    {
        public float Current { get; private set; } = 1f;
        public bool HasReachedTarget => Mathf.Approximately(Current, _target);
        public float RemainingSeconds => _speed > 0f ? Mathf.Abs(_target - Current) / _speed : 0f;

        private float _target = 1f;
        private float _speed;

        public void StartFade(float target, float seconds)
        {
            _target = Mathf.Clamp01(target);

            if (seconds <= 0f)
            {
                Current = _target;
                _speed = 0f;
                return;
            }

            _speed = Mathf.Abs(_target - Current) / seconds;
        }

        public void Tick(float deltaTime)
        {
            Current = Mathf.MoveTowards(Current, _target, _speed * deltaTime);
        }

        public void Reset()
        {
            Current = 1f;
            _target = 1f;
            _speed = 0f;
        }
    }
}
