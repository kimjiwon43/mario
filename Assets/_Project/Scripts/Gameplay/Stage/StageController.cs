using Mario.Gameplay.Player;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Mario.Gameplay.Stage
{
    /// <summary>
    /// 목숨, 시간, 코인, 점수, 재시작, 클리어 규칙을 맡는다. (004 규칙의 스테이지 구현)
    /// </summary>
    public sealed class StageController : MonoBehaviour
    {
        public const float TimeLimit = 300f;
        public const int StartingLives = 3;
        public const int MaxLives = 99;
        public const float PitY = -6f;
        public const float HurtGrace = 1.5f;

        [SerializeField] PlayerMotor player;
        [SerializeField] Transform spawnPoint;
        [SerializeField] string stageName = "1-1";

        float graceTimer;

        public string StageName => stageName;

        public int Score { get; private set; }

        public int Coins { get; private set; }

        public int Lives { get; private set; } = StartingLives;

        public float TimeLeft { get; private set; } = TimeLimit;

        public bool IsCleared { get; private set; }

        public bool IsGameOver { get; private set; }

        public void Configure(PlayerMotor playerMotor, Transform spawn, string name)
        {
            player = playerMotor;
            spawnPoint = spawn;
            stageName = name;
        }

        void Awake()
        {
            if (player == null)
            {
                player = FindFirstObjectByType<PlayerMotor>();
            }
        }

        void OnEnable()
        {
            StageEvents.CoinCollected += OnCoinCollected;
            StageEvents.EnemyStomped += OnEnemyStomped;
            StageEvents.PlayerHurt += OnPlayerHurt;
            StageEvents.StageCleared += OnStageCleared;
        }

        void OnDisable()
        {
            StageEvents.CoinCollected -= OnCoinCollected;
            StageEvents.EnemyStomped -= OnEnemyStomped;
            StageEvents.PlayerHurt -= OnPlayerHurt;
            StageEvents.StageCleared -= OnStageCleared;
        }

        void Update()
        {
            if (IsGameOver)
            {
                var keyboard = Keyboard.current;
                if (keyboard != null && keyboard.rKey.wasPressedThisFrame)
                {
                    SceneManager.LoadScene(SceneManager.GetActiveScene().name);
                }

                return;
            }

            if (IsCleared || player == null)
            {
                return;
            }

            graceTimer -= Time.deltaTime;
            TimeLeft -= Time.deltaTime;
            if (TimeLeft <= 0f)
            {
                TimeLeft = 0f;
                Die();
                return;
            }

            if (player.transform.position.y < PitY)
            {
                Die();
            }
        }

        void OnCoinCollected()
        {
            if (IsCleared || IsGameOver)
            {
                return;
            }

            Coins++;
            Score += 100;
            if (Coins >= 100)
            {
                Coins -= 100;
                Lives = Mathf.Min(MaxLives, Lives + 1);
            }
        }

        void OnEnemyStomped()
        {
            if (!IsCleared && !IsGameOver)
            {
                Score += 200;
            }
        }

        /// <summary>개발용(스크린샷 투어): 적에게 닿아도 피격되지 않는다.</summary>
        public bool DebugInvulnerable { get; set; }

        void OnPlayerHurt()
        {
            if (graceTimer > 0f || DebugInvulnerable)
            {
                return;
            }

            Die();
        }

        void OnStageCleared()
        {
            if (IsCleared || IsGameOver)
            {
                return;
            }

            IsCleared = true;
            Score += Mathf.RoundToInt(TimeLeft) * 10;
            player.Halt();
            if (player.TryGetComponent<PlayerAnimator>(out var animator))
            {
                animator.PlayCheer();
            }
        }

        void Die()
        {
            if (IsCleared || IsGameOver)
            {
                return;
            }

            Lives--;
            if (Lives <= 0)
            {
                Lives = 0;
                IsGameOver = true;
                if (player != null)
                {
                    player.gameObject.SetActive(false);
                }

                return;
            }

            TimeLeft = TimeLimit;
            graceTimer = HurtGrace;
            if (player != null && spawnPoint != null)
            {
                player.Teleport(spawnPoint.position);
                StageEvents.RaisePlayerRespawned();
            }
        }
    }
}
