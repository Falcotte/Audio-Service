using UnityEngine;

namespace AngryKoala.Audio.Demo
{
    public sealed class DemoOrbiter : MonoBehaviour
    {
        [SerializeField] private Vector3 _center = new(0f, 1f, 0f);
        [SerializeField] private float _radius = 4f;
        [SerializeField] private float _degreesPerSecond = 60f;

        private float _angle;

        private void Update()
        {
            _angle += _degreesPerSecond * Time.deltaTime;

            var offset = new Vector3(Mathf.Cos(_angle * Mathf.Deg2Rad), 0f, Mathf.Sin(_angle * Mathf.Deg2Rad)) * _radius;
            transform.position = _center + offset;
        }
    }
}
