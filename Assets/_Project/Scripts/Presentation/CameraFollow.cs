using Mario.Data;
using Mario.Gameplay.Player;
using Mario.Gameplay.Stage;
using UnityEngine;

namespace Mario.Presentation
{
    /// <summary>
    /// 측면 카메라. 플레이어의 X를 따라가고 왼쪽으로는 되돌아가지 않는다 (스크롤 잠금). (001 FR-012, FR-013)
    /// 높이는 기본 높이를 유지하다가 플레이어가 높이 올라가면 부드럽게 따라 올라간다.
    /// 플레이어가 리스폰하면 카메라도 바로 그 자리로 돌아온다.
    /// 화면 왼쪽 끝을 플레이어의 ScreenLeftBound에 알려 준다.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class CameraFollow : MonoBehaviour
    {
        [SerializeField] PlayerMotor target;
        [SerializeField] PlayerMovementSettings settings;
        [Tooltip("스테이지 왼쪽 끝 X. 카메라 화면이 이보다 왼쪽을 보여주지 않는다.")]
        [SerializeField] float stageMinX = -5f;
        [Tooltip("스테이지 오른쪽 끝 X. 카메라 화면이 이보다 오른쪽을 보여주지 않는다.")]
        [SerializeField] float stageMaxX = 10000f;
        [Tooltip("땅 위에 있을 때 카메라 높이.")]
        [SerializeField] float baseHeight = 3.5f;
        [Tooltip("플레이어가 이 높이 위로 올라가면 카메라가 따라 올라가기 시작한다.")]
        [SerializeField] float riseStartHeight = 2.4f;
        [SerializeField, Range(0f, 1f)] float riseFollowRatio = 0.6f;
        [SerializeField, Min(0f)] float verticalSpeed = 3.5f;

        Camera cam;
        ScreenLeftBound leftBound;
        Vector3 shakeOffset;
        float shakeTime;
        float shakeDuration = 0.01f;
        float shakeMagnitude;

        /// <summary>짧은 화면 흔들림. 적을 밟거나 피격당할 때 타격감을 준다.</summary>
        public void Shake(float magnitude, float duration)
        {
            shakeMagnitude = Mathf.Max(shakeMagnitude * (shakeTime / shakeDuration), magnitude);
            shakeDuration = Mathf.Max(0.01f, duration);
            shakeTime = shakeDuration;
        }

        void OnEnemyStomped()
        {
            Shake(0.1f, 0.16f);
            StartCoroutine(HitStop(0.055f));
        }

        /// <summary>적을 밟는 순간 아주 잠깐 시간을 멈춰 타격감을 준다.</summary>
        System.Collections.IEnumerator HitStop(float seconds)
        {
            float previous = Time.timeScale;
            Time.timeScale = 0.04f;
            yield return new WaitForSecondsRealtime(seconds);
            Time.timeScale = previous <= 0.05f ? 1f : previous;
        }

        void OnPlayerHurt()
        {
            Shake(0.22f, 0.3f);
        }

        /// <summary>Z = 0 평면에서 보이는 화면 왼쪽 끝 X.</summary>
        public float LeftEdgeX => transform.position.x - HalfWidthAtPlayPlane();

        public void Configure(PlayerMotor player, PlayerMovementSettings movementSettings, float minX, float maxX)
        {
            target = player;
            settings = movementSettings;
            stageMinX = minX;
            stageMaxX = maxX;
            leftBound = player != null ? player.GetComponent<ScreenLeftBound>() : null;
            SnapToTarget();
        }

        void Awake()
        {
            cam = GetComponent<Camera>();
        }

        void OnEnable()
        {
            StageEvents.PlayerRespawned += SnapNow;
            StageEvents.EnemyStomped += OnEnemyStomped;
            StageEvents.PlayerHurt += OnPlayerHurt;
        }

        void OnDisable()
        {
            StageEvents.PlayerRespawned -= SnapNow;
            StageEvents.EnemyStomped -= OnEnemyStomped;
            StageEvents.PlayerHurt -= OnPlayerHurt;
            if (Time.timeScale < 0.1f)
            {
                Time.timeScale = 1f; // 히트스톱 도중에 꺼져도 시간이 느린 채로 남지 않게 한다.
            }
        }

        void Start()
        {
            if (target != null && leftBound == null)
            {
                leftBound = target.GetComponent<ScreenLeftBound>();
            }

            SnapToTarget();
        }

        void LateUpdate()
        {
            // 지난 프레임의 흔들림을 걷어 내고 진짜 위치에서 계산한다.
            transform.position -= shakeOffset;
            shakeOffset = Vector3.zero;

            if (target == null || settings == null)
            {
                return;
            }

            float halfWidth = HalfWidthAtPlayPlane();
            float lookAhead = settings.cameraLookAheadRatio * halfWidth * target.Facing;
            float desired = target.transform.position.x + lookAhead;

            Vector3 position = transform.position;
            float t = 1f - Mathf.Exp(-settings.cameraFollowSpeed * Time.deltaTime);
            float x = Mathf.Lerp(position.x, desired, t);
            x = Mathf.Max(position.x, x); // 스크롤 잠금: 왼쪽으로 가지 않는다.
            x = ClampToStage(x, halfWidth);

            float ty = 1f - Mathf.Exp(-verticalSpeed * Time.deltaTime);
            position.y = Mathf.Lerp(position.y, DesiredHeight(), ty);
            position.x = x;
            transform.position = position;

            if (leftBound != null)
            {
                leftBound.LeftLimitX = x - halfWidth;
            }

            if (shakeTime > 0f)
            {
                shakeTime -= Time.deltaTime;
                float falloff = Mathf.Clamp01(shakeTime / shakeDuration);
                shakeOffset = new Vector3(Random.Range(-1f, 1f), Random.Range(-1f, 1f), 0f) * (shakeMagnitude * falloff);
                transform.position += shakeOffset;
            }
        }

        /// <summary>플레이어를 순간이동시킨 뒤 카메라도 바로 따라가게 한다.</summary>
        public void SnapNow()
        {
            transform.position -= shakeOffset;
            shakeOffset = Vector3.zero;
            shakeTime = 0f;
            SnapToTarget();
            if (leftBound != null)
            {
                leftBound.LeftLimitX = transform.position.x - HalfWidthAtPlayPlane();
            }
        }

        void SnapToTarget()
        {
            if (target == null)
            {
                return;
            }

            if (cam == null)
            {
                cam = GetComponent<Camera>();
            }

            Vector3 position = transform.position;
            position.x = ClampToStage(target.transform.position.x, HalfWidthAtPlayPlane());
            position.y = DesiredHeight();
            transform.position = position;
        }

        float DesiredHeight()
        {
            float playerY = target != null ? target.transform.position.y : 0f;
            return baseHeight + Mathf.Max(0f, playerY - riseStartHeight) * riseFollowRatio;
        }

        float ClampToStage(float x, float halfWidth)
        {
            float min = stageMinX + halfWidth;
            float max = Mathf.Max(min, stageMaxX - halfWidth);
            return Mathf.Clamp(x, min, max);
        }

        float HalfWidthAtPlayPlane()
        {
            float aspect = cam != null && cam.aspect > 0.01f && !float.IsNaN(cam.aspect) ? cam.aspect : 16f / 9f;
            if (cam != null && cam.orthographic)
            {
                return cam.orthographicSize * aspect;
            }

            float distance = Mathf.Abs(transform.position.z);
            float fov = cam != null ? cam.fieldOfView : 60f;
            float halfHeight = distance * Mathf.Tan(0.5f * fov * Mathf.Deg2Rad);
            return halfHeight * aspect;
        }
    }
}
