using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    private Vector3 _offset = new Vector3(-12f, 17f, -12f); // 45° pitch, 45° yaw — true isometric
    [SerializeField] private float _smoothTime    = 0.12f;
    [SerializeField] private float _shakeRadius   = 0.07f;
    [SerializeField] private float _shakeDuration = 0.10f;

    private Transform _player;
    private Vector3   _velocity;
    private float     _shakeEnd = -1f;

    private void Awake()
    {
        var go = GameObject.FindWithTag("Player");
        if (go != null)
        {
            _player = go.transform;
            transform.position = _player.position + _offset;
        }
    }

    public void TriggerShake() => _shakeEnd = Time.time + _shakeDuration;

    private void LateUpdate()
    {
        if (_player == null) return;

        Vector3 target = _player.position + _offset;
        transform.position = Vector3.SmoothDamp(transform.position, target, ref _velocity, _smoothTime);

        if (Time.time < _shakeEnd)
            transform.position += Random.insideUnitSphere * _shakeRadius;
    }
}
