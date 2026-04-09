using System.Collections;
using UnityEngine;

public class CameraController : MonoBehaviour
{
    private static CameraController instance;
    public static CameraController Instance => instance;
    private Transform target;
    [SerializeField, Tooltip("无限大地图应关闭；旧竞技场场景可在 Inspector 里打开并设置 min/max。")]
    private bool clampEnabled = false;

    [Header("Follow (XY only; Z locked to -10)")]
    [SerializeField, Tooltip("Lower = snappier follow.")]
    private float followSmoothTime = 0.1f;
    [SerializeField, Tooltip("Caps camera speed so it can catch up when the player moves fast.")]
    private float followMaxSpeed = 180f;
    [SerializeField, Tooltip("若与角色平面距离超过此值则立刻对齐（传送、闪现等，避免 SmoothDamp 长期滞后）。")]
    private float snapFollowIfWorldDistanceExceeds = 6f;
    private Vector3 followVelocity;

    [Header("Clamp size (when clamp enabled)")]
    [SerializeField] private float minX, minY, maxX, maxY;

    [Header("Camera Shake")]
    private Vector3 shakeOffset;
    private float shakeAmplify;
    [SerializeField, Range(0.1f, 1f)] private float shakeMultiplier = 0.4f;
    [SerializeField, Range(0.02f, 0.3f)] private float maxShakeAmplitude = 0.14f;
    [SerializeField, Range(1f, 6f)] private float shakeDecaySpeed = 2.1f;
    private Vector3 followPosition;
    private bool followPositionInitialized;
    private float shakeHoldUntil;
    private float shakeHoldAmplitude;

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
    }

    private void OnDestroy()
    {
        if (instance == this)
            instance = null;
    }

    /// <summary>
    /// Clear before a full scene reload so the new Main Camera's <see cref="CameraController"/> is never
    /// treated as a duplicate of a stale destroyed instance (can delete the new camera / break follow).
    /// </summary>
    public static void PrepareForSceneReload()
    {
        instance = null;
    }

    private void Start()
    {
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        target = player != null ? player.transform : null;

        if (target != null)
        {
            Vector3 snapped = new Vector3(target.position.x, target.position.y, -10f);
            transform.position = snapped;
            CameraClamp();
            followPosition = transform.position;
        }
        else
        {
            followPosition = transform.position;
        }

        followVelocity = Vector3.zero;
        followPositionInitialized = true;
    }

    private void Update()
    {
        if (Time.time < shakeHoldUntil)
        {
            shakeAmplify = Mathf.Clamp(Mathf.Max(shakeAmplify, shakeHoldAmplitude), 0f, maxShakeAmplitude);
        }
        if (shakeAmplify > 0)
        {
            shakeOffset = new Vector3(Random.Range(-shakeAmplify, shakeAmplify), Random.Range(-shakeAmplify, shakeAmplify), 0f);
            if (Time.time >= shakeHoldUntil)
                shakeAmplify -= Time.deltaTime * shakeDecaySpeed;
        }
        else
        {
            shakeOffset = Vector3.zero;
        }
    }

    private void LateUpdate()
    {
        if (target == null)
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player == null)
                return;

            target = player.transform;
            Vector3 snapped = new Vector3(target.position.x, target.position.y, -10f);
            transform.position = snapped;
            CameraClamp();
            followPosition = transform.position;
            followVelocity = Vector3.zero;
            followPositionInitialized = true;
        }

        // Only follow X/Y. Never lerp Z toward the player (player is usually z=0); doing so pulls the
        // orthographic camera onto the sprite plane and the world appears black while UI still renders.
        if (!followPositionInitialized)
        {
            followPosition = transform.position;
            followPositionInitialized = true;
        }

        Vector3 t = target.position;
        Vector3 goal = new Vector3(t.x, t.y, -10f);
        float dx = followPosition.x - t.x;
        float dy = followPosition.y - t.y;
        if (dx * dx + dy * dy > snapFollowIfWorldDistanceExceeds * snapFollowIfWorldDistanceExceeds)
        {
            followPosition = goal;
            followVelocity = Vector3.zero;
        }
        else
        {
            followPosition = Vector3.SmoothDamp(followPosition, goal, ref followVelocity, followSmoothTime, followMaxSpeed, Time.deltaTime);
            followVelocity.z = 0f;
        }
        transform.position = new Vector3(followPosition.x + shakeOffset.x, followPosition.y + shakeOffset.y, -10f);
        CameraClamp();
    }

    private void CameraClamp()
    {
        if (!clampEnabled)
            return;
        transform.position = new Vector3(Mathf.Clamp(transform.position.x, minX, maxX),
                                         Mathf.Clamp(transform.position.y, minY, maxY),
                                         -10f);
    }

    public void SetWorldBounds(float mnX, float mxX, float mnY, float mxY)
    {
        minX = mnX;
        maxX = mxX;
        minY = mnY;
        maxY = mxY;
    }

    public void SetClampEnabled(bool enabled)
    {
        clampEnabled = enabled;
    }

    //OPTIONAL_02 Camera Shake
    public void CameraShake(float _amount)
    {
        float scaled = Mathf.Abs(_amount) * shakeMultiplier;
        shakeAmplify = Mathf.Clamp(Mathf.Max(shakeAmplify, scaled), 0f, maxShakeAmplitude);
    }

    public void CameraShake(float amount, float duration)
    {
        float scaled = Mathf.Clamp(Mathf.Abs(amount) * shakeMultiplier, 0f, maxShakeAmplitude);
        shakeHoldAmplitude = Mathf.Max(shakeHoldAmplitude, scaled);
        shakeHoldUntil = Mathf.Max(shakeHoldUntil, Time.time + Mathf.Max(0f, duration));
        shakeAmplify = Mathf.Max(shakeAmplify, shakeHoldAmplitude);
    }

    public static void ShakeGlobal(float amount)
    {
        CameraController controller = instance != null ? instance : FindObjectOfType<CameraController>();
        if (controller != null)
            controller.CameraShake(amount);
    }

    public static void ShakeGlobal(float amount, float duration)
    {
        CameraController controller = instance != null ? instance : FindObjectOfType<CameraController>();
        if (controller != null)
            controller.CameraShake(amount, duration);
    }

    public static void SnapToTargetGlobal()
    {
        CameraController controller = instance != null ? instance : FindObjectOfType<CameraController>();
        if (controller != null)
            controller.SnapToTargetImmediate();
    }

    public void SnapToTargetImmediate()
    {
        if (target == null)
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player == null)
                return;
            target = player.transform;
        }

        Vector3 snapped = new Vector3(target.position.x, target.position.y, -10f);
        transform.position = snapped;
        CameraClamp();
        followPosition = transform.position;
        followVelocity = Vector3.zero;
        followPositionInitialized = true;
    }

    //OPTIONAL_01 Camera Shake 
    public IEnumerator CameraShakeCo(float _maxTime, float _amount)
    {
        Vector3 originalPos = transform.localPosition;
        float shakeTime = 0.0f;

        while(shakeTime < _maxTime)
        {
            float x = Random.Range(-1f, 1f) * _amount;
            float y = Random.Range(-1f, 1f) * _amount;

            transform.localPosition = new Vector3(x, y, originalPos.z);
            shakeTime += Time.deltaTime;

            yield return new WaitForSeconds(0f);
        }
    }
}
