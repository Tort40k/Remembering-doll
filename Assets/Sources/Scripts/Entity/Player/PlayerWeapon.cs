using UnityEngine;
using VContainer;

[ExecuteAlways]
public class PlayertWeapon : MonoBehaviour
{
    private const int MaxHits = 16;

    [Header("Screen & Weapon Aim")]
    [SerializeField] private Camera _aimCamera;
    [SerializeField] private Transform _aimOrigin;
    [SerializeField] private Transform _muzzleOrigin;
    [SerializeField] private Transform _ownerRoot;
    [SerializeField] private bool _rotateWeaponToTarget;

    [Header("Weapon Settings")]
    [SerializeField] private int _damage = 10;
    [SerializeField] private float _maxDistance = 50f;
    [SerializeField] private float _fireCooldown = 0.25f;
    [SerializeField] private float _bulletSpeed = 24f;

    [Header("Gizmo Rays")]
    [SerializeField] private bool _showScreenGizmo = true;
    [SerializeField] private bool _showWeaponGizmo = true;
    [SerializeField] private float _hitPointRadius = 0.08f;
    [SerializeField] private Color _screenGizmoColor = Color.cyan;
    [SerializeField] private Color _weaponGizmoColor = Color.red;

    [Header("Bullet Pool")]
    [SerializeField] private PlayerBullet _bulletPrefab;
    [SerializeField] private int _initialPoolSize = 20;
    [SerializeField] private Transform _poolContainer;

    private readonly RaycastHit[] _hits = new RaycastHit[MaxHits];

    private EventBus _eventBus;
    private ComponentPool<PlayerBullet> _bulletPool;
    private float _cooldownTimer;

    [Inject]
    public void Construct(EventBus eventBus)
    {
        _eventBus = eventBus;

        if (_ownerRoot == null)
            _ownerRoot = transform.root;

        if (_aimCamera == null)
            _aimCamera = Camera.main;

        if (_bulletPrefab != null && _bulletPool == null)
            _bulletPool = new ComponentPool<PlayerBullet>(_bulletPrefab, _initialPoolSize, _poolContainer);
    }

    private void Update()
    {
        if (!Application.isPlaying)
            return;

        if (_cooldownTimer > 0f)
            _cooldownTimer -= Time.deltaTime;

        if (!TryComputeAim(out _, out Vector3 aimEnd, out Vector3 weaponStart, out _, out Vector3 weaponDir))
            return;

        if (_rotateWeaponToTarget && weaponDir.sqrMagnitude > 0.0001f)
            transform.rotation = Quaternion.LookRotation(weaponDir);

        if (Input.GetMouseButton(0))
            TryFire(weaponStart, aimEnd, weaponDir);
    }

    public bool TryFire()
    {
        if (!Application.isPlaying)
            return false;

        if (!TryComputeAim(out _, out Vector3 aimEnd, out Vector3 weaponStart, out _, out Vector3 weaponDir))
            return false;

        return TryFire(weaponStart, aimEnd, weaponDir);
    }

    private bool TryFire(Vector3 weaponStart, Vector3 targetPoint, Vector3 shotDir)
    {
        if (_cooldownTimer > 0f || _bulletPool == null)
            return false;

        _cooldownTimer = _fireCooldown;
        Quaternion rot = shotDir.sqrMagnitude > 0.0001f
            ? Quaternion.LookRotation(shotDir)
            : Quaternion.identity;

        PlayerBullet bullet = _bulletPool.Get(weaponStart, rot);
        bullet.Initialize(targetPoint, _damage, _ownerRoot, ReturnBulletToPool, _bulletSpeed);

        _eventBus?.Invoke(new WeaponFiredSignal(weaponStart, targetPoint));
        return true;
    }

    private bool TryComputeAim(
        out Vector3 screenRayStart,
        out Vector3 aimEnd,
        out Vector3 weaponStart,
        out Vector3 weaponEnd,
        out Vector3 weaponDir)
    {
        Camera cam = _aimCamera != null ? _aimCamera : Camera.main;
        weaponStart = _muzzleOrigin != null
            ? _muzzleOrigin.position
            : (_aimOrigin != null ? _aimOrigin.position : transform.position);

        screenRayStart = default;
        aimEnd = default;
        weaponEnd = default;
        weaponDir = Vector3.forward;

        if (cam == null)
            return false;

        Ray centerRay = cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        screenRayStart = centerRay.origin;
        aimEnd = RaycastTarget(centerRay.origin, centerRay.direction, _maxDistance);

        Vector3 toTarget = aimEnd - weaponStart;
        float dist = toTarget.magnitude;
        if (dist > 0.0001f)
        {
            weaponDir = toTarget / dist;
            weaponEnd = RaycastTarget(weaponStart, weaponDir, dist);
        }
        else
        {
            weaponEnd = aimEnd;
        }

        return true;
    }

    private Vector3 RaycastTarget(Vector3 origin, Vector3 direction, float maxDist)
    {
        Vector3 dir = direction.normalized;
        Vector3 fallback = origin + dir * maxDist;

        int count = Physics.RaycastNonAlloc(origin, dir, _hits, maxDist, Physics.AllLayers, QueryTriggerInteraction.Collide);
        float closestDist = maxDist + 1f;
        Vector3 closestPoint = fallback;
        bool found = false;

        for (int i = 0; i < count; i++)
        {
            RaycastHit hit = _hits[i];
            if (hit.collider == null || hit.collider.isTrigger)
                continue;

            Transform t = hit.transform;
            if (IsIgnoredOwner(t) || t.GetComponentInParent<PlayerBullet>() != null)
                continue;

            if (hit.distance < closestDist)
            {
                closestDist = hit.distance;
                closestPoint = hit.point;
                found = true;
            }
        }

        return found ? closestPoint : fallback;
    }

    private void OnDrawGizmos()
    {
        if (!TryComputeAim(out Vector3 screenStart, out Vector3 aimEnd, out Vector3 weaponStart, out Vector3 weaponEnd, out _))
            return;

        if (_showScreenGizmo)
        {
            Gizmos.color = _screenGizmoColor;
            Gizmos.DrawLine(screenStart, aimEnd);
            if (_hitPointRadius > 0f)
                Gizmos.DrawSphere(aimEnd, _hitPointRadius);
        }

        if (_showWeaponGizmo)
        {
            Gizmos.color = _weaponGizmoColor;
            Gizmos.DrawLine(weaponStart, weaponEnd);
            if (_hitPointRadius > 0f)
                Gizmos.DrawSphere(weaponEnd, _hitPointRadius);
        }
    }

    private void ReturnBulletToPool(PlayerBullet bullet) => _bulletPool?.Return(bullet);

    private bool IsIgnoredOwner(Transform hitTransform)
    {
        if (_ownerRoot == null || hitTransform == null)
            return false;

        return hitTransform == _ownerRoot || hitTransform.IsChildOf(_ownerRoot);
    }
}