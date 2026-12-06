using System;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(VisionSensor))]
public class DetectionMeter : MonoBehaviour
{
    [Header("Рост шкалы")]
    [Tooltip("За сколько секунд шкала заполняется")]
    [SerializeField] private float fillTimeClose = 1.0f;

    [Tooltip("Для этой дистанции рост максимальный")]
    [SerializeField] private float closeDistance = 2f;

    [Tooltip("С этой дистанции рост минимальный")]
    [SerializeField] private float farDistance = 8f;

    [Tooltip("Множитель скорости роста на дальней дистанции")]
    [SerializeField, Range(0.05f, 1f)] private float farFactor = 0.3f;

    [Tooltip("Множитель скорости роста, когда игрок в приседе")]
    [SerializeField, Range(0.05f, 1f)] private float crouchFactor = 0.5f;

    [Header("Спад шкалы")]
    [Tooltip("Сколько секунд после потери игрока из виду шкала не убывает")]
    [SerializeField] private float decayDelay = 0.5f;

    [Tooltip("За сколько секунд шкала опустошается с 100% до 0")]
    [SerializeField] private float decayTime = 3f;

    public static readonly List<DetectionMeter> All = new List<DetectionMeter>();

    public float Value { get; private set; }

    /// <summary>
    /// Вызывается один раз, когда шкала дошло до 100%
    /// </summary>
    public event Action Detected;

    /// <summary>
    /// Вызывается пр икаждом изменении значения шкалы
    /// </summary>
    public event Action<float> ValueChanged;

    private VisionSensor vision;
    private Transform player;
    private PlayerMovement playerMovement;
    private float timeSinceSeen;
    private bool detected;

    private void Awake()
    {
        vision = GetComponent<VisionSensor>();
    }

    private void OnEnable()
    {
        All.Add(this);
    }

    private void OnDisable()
    {
        All.Remove(this);
    }

    private void Start()
    {
        GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
        if (playerObject != null)
        {
            player = playerObject.transform;
            playerMovement = playerObject.GetComponent<PlayerMovement>();
        }
        else
        {
            Debug.LogWarning("Игрок не найден");
        }
    }

    private void Update()
    {
        if (detected || player == null) return;

        float previous = Value;

        if (vision.IsSeeingTarget)
        {
            timeSinceSeen = 0f;
            Value += GetFillRate() * Time.deltaTime;
        }
        else
        {
            timeSinceSeen += Time.deltaTime;
            if (timeSinceSeen >= decayDelay)
                Value -= Time.deltaTime / decayTime;
        }

        Value = Mathf.Clamp01(Value);

        if (!Mathf.Approximately(previous, Value))
            ValueChanged?.Invoke(Value);

        if (Value >= 1f)
        {
            detected = true;
            Detected?.Invoke();
        }
    }

    /// <summary>
    /// Считает скорость роста шкалы по расстоянию и приседанию
    /// </summary>
    /// <returns></returns>
    private float GetFillRate()
    {
        float baseRate = 1f / Mathf.Max(0.01f, fillTimeClose);

        Vector3 delta = player.position - transform.position;
        delta.y = 0f;
        float t = Mathf.InverseLerp(closeDistance, farDistance, delta.magnitude);
        float distanceFactor = Mathf.Lerp(1f, farFactor, t);

        float crouch = (playerMovement != null && playerMovement.IsCrouching) ? crouchFactor : 1f;

        return baseRate * distanceFactor * crouch;
    }
}
