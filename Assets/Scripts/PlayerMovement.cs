using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class PlayerMovement : MonoBehaviour
{
    [SerializeField] private float _moveSpeed    = 9f;
    [SerializeField] private float _dashSpeed    = 22f;
    [SerializeField] private float _dashDuration = 0.12f;
    [SerializeField] private float _dashCooldown = 0.6f;

    private CharacterController _controller;
    private MeleeAttack         _meleeAttack;
    private Camera              _cam;
    private CameraFollow        _cameraFollow;

    private float   _dashEndTime  = -1f;
    private float   _nextDashTime = -1f;
    private Vector3 _dashDir;
    private Vector3 _lastMoveDir;
    private float   _velocityY    = 0f;
    private float   _hitStopEnd   = -1f;

    private static readonly Vector3 IsoForward = new Vector3(1, 0, 1).normalized;
    private static readonly Vector3 IsoRight   = new Vector3(1, 0, -1).normalized;

    private void Awake()
    {
        _controller   = GetComponent<CharacterController>();
        _meleeAttack  = GetComponent<MeleeAttack>();
        _cam          = Camera.main;
        _cameraFollow = _cam.GetComponent<CameraFollow>();
        _lastMoveDir  = IsoForward;
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Space) && Time.time >= _nextDashTime && !IsDashing())
        {
            float dh = Input.GetAxisRaw("Horizontal");
            float dv = Input.GetAxisRaw("Vertical");
            Vector3 inputDir = (IsoForward * dv + IsoRight * dh).normalized;
            _dashDir      = inputDir != Vector3.zero ? inputDir : _lastMoveDir;
            _dashEndTime  = Time.time + _dashDuration;
            _nextDashTime = Time.time + _dashCooldown;
            _meleeAttack.CancelInteraction();
        }

        Move();
        FaceMousePosition();
    }

    public void OnHitLanded()
    {
        _hitStopEnd = Time.time + 0.10f;
        _cameraFollow?.TriggerShake();
    }

    private bool IsDashing() => Time.time < _dashEndTime;

    private void Move()
    {
        _velocityY = _controller.isGrounded ? -2f : _velocityY - 9.81f * Time.deltaTime;

        if (Time.time < _hitStopEnd) return;

        if (_meleeAttack.IsInteracting)
        {
            _controller.Move(Vector3.up * (_velocityY * Time.deltaTime));
            return;
        }

        if (IsDashing())
        {
            _controller.Move(new Vector3(_dashDir.x * _dashSpeed, _velocityY, _dashDir.z * _dashSpeed) * Time.deltaTime);
            return;
        }

        float h = Input.GetAxisRaw("Horizontal");
        float v = Input.GetAxisRaw("Vertical");

        Vector3 dir = (IsoForward * v + IsoRight * h).normalized;
        if (dir != Vector3.zero) _lastMoveDir = dir;
        Vector3 move = dir * _moveSpeed;
        move.y = _velocityY;
        _controller.Move(move * Time.deltaTime);
    }

    private void FaceMousePosition()
    {
        Ray ray = _cam.ScreenPointToRay(Input.mousePosition);
        Plane ground = new Plane(Vector3.up, Vector3.zero);

        if (ground.Raycast(ray, out float dist))
        {
            Vector3 target = ray.GetPoint(dist);
            Vector3 dir = target - transform.position;
            dir.y = 0;
            if (dir.sqrMagnitude > 0.01f)
                transform.forward = dir.normalized;
        }
    }
}
