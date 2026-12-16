using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerCamera : MonoBehaviour
{
    public static PlayerCamera Instance;
    public PlayerManager player;    
    public Camera cameraObject;
    [SerializeField] Transform cameraPivotTransform;


    [Header("Camera Settings")]
    private float cameraSmoothSpeed= 1f;                    // IM WIĘKSZA WARTOŚC TYM DŁUŻEJ KAMERZE ZAJMIE DOJŚCIE DO GRACZA
    [SerializeField] float leftAndRightRotationSpeed = 220f;         
    [SerializeField] float upAndDownRotationSpeed = 220f;
    [SerializeField] float minimumPivot = -30f;             // MINIMALNY KĄT OBRACANIA KAMERY W GÓRĘ
    [SerializeField] float maximumPivot = 60f;              // MAKSYMALNY KĄT OBRACANIA KAMERY W DÓŁ
    [SerializeField] float cameraCollisionRadius = 0.2f;    // PROMIEŃ KOLIZJI KAMERY
    [SerializeField] LayerMask collideWithLayers;           // WARSTWY Z KTÓRYMI KAMERA BĘDZIE WCHODZIĆ W KOLIZJĘ


    [Header("Camera Values")]
    private Vector3 cameraVelocity;
    private Vector3 cameraObjectPosition;
    [SerializeField] float leftAndRightLookAngle;
    [SerializeField] float upAndDownLookAngle;
    [Header("Lock On")]
    [SerializeField] float lockOnTurnSmoothTime = 0.2f;
    [SerializeField] float lockOnTargetHeight = 1.1f;
    private EnemyManager lockOnTarget;
    private float lockOnYawVelocity;
    private float lockOnPitchVelocity;

    public EnemyManager CurrentLockOnTarget => lockOnTarget;
    private float cameraZPosition;                          // DOMYŚLNA POZYCJA KAMERY
    private float targetCameraZPosition;                    // POZYCJA KAMERY W ZALEŻNOŚCI OD KOLIZJI

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void Start()
    {
        DontDestroyOnLoad(gameObject);
        cameraZPosition = cameraObject.transform.localPosition.z;
    }

    private void Update()
    {
        if (player != null && Keyboard.current != null && Keyboard.current.tabKey.wasPressedThisFrame)
            ToggleLockOn();
    }

    public void HandleAllCameraActions()
    {
        if (player != null)
        {
            HandleFollowTarget();
            HandleRotations();
            HandleCollisions();
            HandleLockOnFacing();
        }
    }

    public void ToggleLockOn()
    {
        if (lockOnTarget != null && !lockOnTarget.isDead)
        {
            lockOnTarget = null;
            return;
        }

        lockOnTarget = FindNearestEnemy();
    }

    private EnemyManager FindNearestEnemy()
    {
        if (player == null) return null;

        EnemyManager nearestEnemy = null;
        float nearestDistanceSquared = float.PositiveInfinity;
        EnemyManager[] enemies = FindObjectsByType<EnemyManager>(FindObjectsSortMode.None);
        foreach (EnemyManager enemy in enemies)
        {
            if (enemy == null || !enemy.isActiveAndEnabled || enemy.isDead) continue;

            float distanceSquared = (enemy.transform.position - player.transform.position).sqrMagnitude;
            if (distanceSquared >= nearestDistanceSquared) continue;

            nearestDistanceSquared = distanceSquared;
            nearestEnemy = enemy;
        }

        return nearestEnemy;
    }

    private void HandleLockOnFacing()
    {
        if (lockOnTarget == null || lockOnTarget.isDead || player.isPerformingAction || !player.canRotate)
            return;

        Vector3 directionToTarget = lockOnTarget.transform.position - player.transform.position;
        directionToTarget.y = 0f;
        if (directionToTarget.sqrMagnitude < 0.001f) return;

        Quaternion targetRotation = Quaternion.LookRotation(directionToTarget);
        player.transform.rotation = Quaternion.Slerp(player.transform.rotation, targetRotation, 12f * Time.deltaTime);
    }

    private void HandleFollowTarget()
    {
        Vector3 targetCameraZPosition = Vector3.SmoothDamp(transform.position, player.transform.position, ref cameraVelocity, cameraSmoothSpeed * Time.deltaTime);
        transform.position = targetCameraZPosition;
    }

    private void HandleRotations()
    {
        // ROTACJA KAMERY W LEWO I PRAWO NA PODSTAWIE HORYZONTALNEGO INPUTU GRACZA
        if (lockOnTarget != null && !lockOnTarget.isDead)
        {
            Vector3 targetPosition = lockOnTarget.transform.position + Vector3.up * lockOnTargetHeight;
            Vector3 direction = targetPosition - cameraPivotTransform.position;
            float horizontalDistance = new Vector2(direction.x, direction.z).magnitude;
            float targetYaw = Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
            float targetPitch = -Mathf.Atan2(direction.y, horizontalDistance) * Mathf.Rad2Deg;
            leftAndRightLookAngle = Mathf.SmoothDampAngle(leftAndRightLookAngle, targetYaw, ref lockOnYawVelocity, lockOnTurnSmoothTime);
            upAndDownLookAngle = Mathf.SmoothDampAngle(upAndDownLookAngle, targetPitch, ref lockOnPitchVelocity, lockOnTurnSmoothTime);
        }
        else
        {
            lockOnTarget = null;
            leftAndRightLookAngle += (PlayerInputManager.Instance.cameraHorizontalInput * leftAndRightRotationSpeed) * Time.deltaTime;
            upAndDownLookAngle -= (PlayerInputManager.Instance.cameraVerticalInput * upAndDownRotationSpeed) * Time.deltaTime;
        }
        // ROTACJA KAMERY W GÓRĘ I DÓŁ NA PODSTAWIE WERTYKALNEGO INPUTU GRACZA
        // Pitch is driven by either mouse input or the selected lock-on target above.
        // OGRANICZENIE KĄTA OBRACANIA KAMERY W GÓRĘ I DÓŁ
        upAndDownLookAngle = Mathf.Clamp(upAndDownLookAngle, minimumPivot, maximumPivot);

        Vector3 cameraRotation = Vector3.zero;
        Quaternion targetRotation;

        // OBLICZENIE ROTACJI KAMERY W LEWO I PRAWO

        cameraRotation.y = leftAndRightLookAngle;
        targetRotation = Quaternion.Euler(cameraRotation);
        transform.rotation = targetRotation;

        // OBLICZENIE ROTACJI KAMERY W GÓRĘ I DÓŁ
        cameraRotation = Vector3.zero;
        cameraRotation.x = upAndDownLookAngle;
        targetRotation = Quaternion.Euler(cameraRotation);
        cameraPivotTransform.localRotation = targetRotation;
    }

    private void HandleCollisions()
    {
        targetCameraZPosition = cameraZPosition;
        RaycastHit hit;

        // OBLICZENIE KIERUNKU PROMIENIA OD PIVOTU KAMERY DO OBIEKTU KAMERY
        Vector3 direction = cameraObject.transform.position - cameraPivotTransform.position;
        direction.Normalize();

        // SPRAWDZENIE CZY KAMERA WCHODZI W KOLIZJĘ Z OBIEKTAMI NA WARSTWACH OKREŚLONYCH W collideWithLayers

        if (Physics.SphereCast(cameraPivotTransform.position, cameraCollisionRadius, direction, out hit, Mathf.Abs(targetCameraZPosition), collideWithLayers))
        {
            // OBLICZENIE ODLEGŁOŚCI OD PUNKTU UDERZENIA PROMIENIA DO PIVOTU KAMERY
            float distanceFromHitObject = Vector3.Distance(cameraPivotTransform.position, hit.point);
            targetCameraZPosition = -(distanceFromHitObject - cameraCollisionRadius);
        }

        if (Mathf.Abs(targetCameraZPosition) < cameraCollisionRadius)
        {
            targetCameraZPosition = -cameraCollisionRadius;
        }

        cameraObjectPosition.z = Mathf.Lerp(cameraObject.transform.localPosition.z, targetCameraZPosition, 0.2f);
        cameraObject.transform.localPosition = cameraObjectPosition;

    }


}
