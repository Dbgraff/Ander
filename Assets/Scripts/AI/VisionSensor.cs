using System;
using UnityEngine;

public class VisionSensor : MonoBehaviour
{
    [Header("Зрение")]
    [Tooltip("Максимальная дальность обзора")]
    [SerializeField] private float viewDistance = 8f;

    [Tooltip("Полный угол конуса обзора")]
    [SerializeField, Range(1f, 360f)] private float viewAngle = 90f;

    [Tooltip("Высота глаз над позицией врага")]
    [SerializeField] private float eyeHeight = 1.6f;

    [SerializeField] private Transform eyePoint;

    [Tooltip("Частота проверка зрения")]
    [SerializeField] private float checkInterval = 0.1f;

    [Header("Что считывает луч")]
    [SerializeField] private LayerMask visionMask;
    [SerializeField] private string targetTag = "Player";
    [SerializeField] private float[] targetPointHeights = { 0.3f, 1.0f, 1.6f };

    public bool IsSeeingTarget { get; private set; }

    public event Action TargetSpotted;

    private Transform target;
    private PlayerMovement playerMovement;
    private float nextCheckTime;

    private void Start()
    {
        GameObject player = GameObject.FindGameObjectWithTag(targetTag);
        if (player != null)
        {
            target = player.transform;
            playerMovement = player.GetComponent<PlayerMovement>();
        }
        else
        {
            Debug.LogWarning($"Object with tag {targetTag} didn`t find");
        }
    }

    private void Update()
    {
        if (target == null || Time.time < nextCheckTime) return;
        nextCheckTime = Time.time + checkInterval;

        bool sees = CanSeeTarget();
        if (sees && !IsSeeingTarget)
            TargetSpotted?.Invoke();
        IsSeeingTarget = sees;
    }

    private Vector3 GetEyePosition()
    {
        return eyePoint != null ? eyePoint.position : transform.position + Vector3.up * eyeHeight;
    }

    /// <summary>
    /// Проверка трех условий: расстояние, угол, прямая видимость
    /// Достаточно, чтобы хотя бы одна точка тела игрока прошла все три
    /// </summary>
    /// <returns></returns>
    public bool CanSeeTarget()
    {
        Vector3 eye = GetEyePosition();

        float heightScale = playerMovement != null ? playerMovement.HeightRatio : 1f;

        foreach (float height in targetPointHeights)
        {
            Vector3 point = target.position + Vector3.up * height * heightScale;
            Vector3 toPoint = point - eye;
            float distance = toPoint.magnitude;

            if (distance > viewDistance) continue;

            Vector3 flat = new Vector3(toPoint.x, 0f, toPoint.z);
            if (flat.sqrMagnitude > 0.0001f &&
                Vector3.Angle(transform.forward, flat) > viewAngle * 0.5f) continue;


            bool hitSomething = Physics.Raycast(eye, toPoint / distance, out RaycastHit hit,
                distance + 0.1f, visionMask, QueryTriggerInteraction.Ignore);

            bool visible = hitSomething &&
                (hit.transform == target || hit.transform.IsChildOf(target));

            Debug.DrawLine(eye, hitSomething ? hit.point : point,
                visible ? Color.green : Color.red, checkInterval);

            if (visible) return true;
        }
        return false;
    }

    /// <summary>
    /// Рисует конус зрения
    /// </summary>
    private void OnDrawGizmosSelected()
    {
        Vector3 eye = GetEyePosition();
        Gizmos.color = IsSeeingTarget ? Color.red : Color.yellow;

        float half = viewAngle * 0.5f;
        const int steps = 20;
        Vector3 previous = eye + Quaternion.Euler(0f, -half, 0f) * transform.forward * viewDistance;

        Gizmos.DrawLine(eye, previous);
        for (int i = 1; i < steps; i++)
        {
            float angle = -half + viewAngle * i / steps;
            Vector3 next = eye + Quaternion.Euler(0f, angle, 0f) * transform.forward * viewDistance;
            Gizmos.DrawLine(previous, next);
            previous = next;
        }
        Gizmos.DrawLine(eye, previous);
    }
}
