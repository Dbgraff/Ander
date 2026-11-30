using UnityEngine;

/// <summary>
/// Базовое перемещение игрока
/// </summary>
[RequireComponent (typeof(CharacterController))]
public class PlayerMovement : MonoBehaviour
{
    public bool CanMove { get; set; } = true; 

    [Header("Движение")]
    [SerializeField] private float moveSpeed = 5f;
    [SerializeField] private float rotationSpeed = 12f;
    [SerializeField] private float gravity = -9.81f;

    [Header("Ускорение")]
    [SerializeField] private float sprintSpeed = 8f;
    [SerializeField] private KeyCode sprintKey = KeyCode.LeftControl;

    [Header("Присед")]
    [SerializeField] private float slowSpeed = 2.5f;
    [SerializeField] private KeyCode slowKey = KeyCode.LeftShift;

    [SerializeField] private float crouchHeight = 1.0f;
    [Tooltip("Скорость изменения высоты. м/сек")]
    [SerializeField] private float crouchTransitionSpeed = 8f;
    [Tooltip("Слои, которые считаются потолком")]
    [SerializeField] private LayerMask ceilingMask;
    [SerializeField] private Transform visual;
    [SerializeField] private bool visualPivotAtCenter = true;

    private CharacterController controller;
    private Transform cam;
    private Vector3 velocity;

    private float standHeight;
    private float standCenterY;
    private Vector3 visualStandScale;
    private Vector3 visualStandLocalPos;

    /// <summary>
    /// Игрок сейчас в приседе
    /// </summary>
    public bool IsCrouching { get; private set; }

    /// <summary>
    /// Текущая высота, относительно полной
    /// </summary>
    public float HeightRatio => controller.height / standHeight;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        standHeight = controller.height;
        standCenterY = controller.center.y;
        if (visual != null)
        {
            visualStandScale = visual.localScale;
            visualStandLocalPos = visual.localPosition;
        }
        cam = Camera.main.transform;

        Cursor.lockState = CursorLockMode.Locked;
    }

    void Update()
    {
        HandleCrouch();
        Move();
    }

    private float GetCurrentSpeed()
    {
        if (IsCrouching) return slowSpeed;
        if (Input.GetKey(sprintKey)) return sprintSpeed;
        return moveSpeed;
    }

    /// <summary>
    /// Движение игрока.
    /// </summary>
    private void Move()
    {
        float x = CanMove ? Input.GetAxisRaw("Horizontal") : 0f;
        float z = CanMove ? Input.GetAxisRaw("Vertical") : 0f;

        Vector3 camForward = Vector3.ProjectOnPlane(cam.forward, Vector3.up).normalized;
        Vector3 camRight = Vector3.ProjectOnPlane(cam.right, Vector3.up).normalized;

        Vector3 move = (camRight * x + camForward * z).normalized;

        if (move.sqrMagnitude > 0.01f)
        {
            Quaternion targetRot = Quaternion.LookRotation(move);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, rotationSpeed * Time.deltaTime);
        }

        controller.Move(move * GetCurrentSpeed() * Time.deltaTime);

        if (controller.isGrounded && velocity.y < 0f)
            velocity.y = -2f;

        velocity.y += gravity * Time.deltaTime;
        controller.Move(velocity * Time.deltaTime);
    }

    /// <summary>
    /// Приседание на удержание Shift, плавно меняет высоту.
    /// Если над головой нет места, встать нельзя.
    /// </summary>
    private void HandleCrouch()
    {
        bool wantCrouch = Input.GetKey(slowKey);
        if (!wantCrouch && IsCrouching && !CanStandUp()) wantCrouch = true;

        IsCrouching = wantCrouch;

        float minHeight = Mathf.Max(crouchHeight, controller.radius * 2f);
        float targetHeight = IsCrouching ? minHeight : standHeight;
        float newHeight = Mathf.MoveTowards(controller.height, targetHeight,
            crouchTransitionSpeed * Time.deltaTime);

        float bottom = standCenterY - standHeight * 0.5f;
        controller.height = newHeight;
        controller.center = new Vector3(controller.center.x, bottom + newHeight * 0.5f, controller.center.z);

        ApplyVisualCrouch(newHeight);
    }

    /// <summary>
    /// Ужимает модель по высоте вслед за контроллером.
    /// </summary>
    /// <param name="currentHeight"></param>
    private void ApplyVisualCrouch(float currentHeight)
    {
        if (visual == null) return;

        float ratio = currentHeight / standHeight;

        Vector3 scale = visualStandScale;
        scale.y *= ratio;
        visual.localScale = scale;

        Vector3 pos = visualStandLocalPos;
        if (visualPivotAtCenter)
            pos.y -= (standHeight - currentHeight) * 0.5f;
        visual.localPosition = pos;
    }

    /// <summary>
    /// Проверяет, свободно ли место над головой, чтобы встать в полный рост
    /// </summary>
    /// <returns></returns>
    private bool CanStandUp()
    {
        float extra = standHeight - controller.height;
        if (extra <= 0.01f) return true;

        Vector3 topSphere = transform.position + controller.center
            + Vector3.up * (controller.height * 0.5f - controller.radius);

        return !Physics.SphereCast(topSphere, controller.radius * 0.9f, Vector3.up,
            out _, extra + 0.05f, ceilingMask, QueryTriggerInteraction.Ignore);
    }
}
