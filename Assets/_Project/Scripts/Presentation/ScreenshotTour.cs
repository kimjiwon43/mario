using System;
using System.Collections;
using System.IO;
using Mario.Gameplay.Enemies;
using Mario.Gameplay.Player;
using Mario.Gameplay.Stage;
using UnityEngine;

namespace Mario.Presentation
{
    /// <summary>
    /// 개발용: 실행 파일을 `-screenshotTour -tourDir &lt;폴더&gt;` 인자로 켜면 정해진 위치로 이동하며
    /// 게임 화면(HUD 포함)을 PNG로 저장하고 종료한다. 평소에는 아무 일도 하지 않는다.
    /// 이펙트(코인 반짝임, 밟기, 클리어 꽃가루)가 터지는 순간도 찍는다.
    /// </summary>
    public sealed class ScreenshotTour : MonoBehaviour
    {
        sealed class TourBot : IPlayerInput
        {
            bool jumpQueued;
            float nextJump = 0.6f;
            float elapsed;

            public bool Idle { get; set; }

            public bool NoJump { get; set; }

            public float Direction { get; set; } = 1f;

            /// <summary>점프 한 번을 직접 지시한다 (정지한 채로 제자리 점프 장면을 찍을 때).</summary>
            public bool ForceJumpHeld { get; set; }

            public void QueueJump()
            {
                jumpQueued = true;
                ForceJumpHeld = true;
            }

            public float MoveX => Idle ? 0f : Direction;

            public bool RunHeld => !Idle;

            public bool JumpHeld => ForceJumpHeld || (!Idle && !NoJump && elapsed % 1.4f < 0.5f);

            public bool DownHeld => false;

            public void Tick(float dt)
            {
                elapsed += dt;
                if (!Idle && !NoJump && elapsed >= nextJump)
                {
                    jumpQueued = true;
                    nextJump += 1.4f;
                }
            }

            public bool ConsumeJumpPressed()
            {
                bool pressed = jumpQueued;
                jumpQueued = false;
                return pressed;
            }
        }

        string directory;

        void Start()
        {
            var args = Environment.GetCommandLineArgs();
            if (Array.IndexOf(args, "-screenshotTour") < 0)
            {
                Destroy(this);
                return;
            }

            int i = Array.IndexOf(args, "-tourDir");
            directory = i >= 0 && i + 1 < args.Length ? args[i + 1] : Path.Combine(Application.persistentDataPath, "tour");
            Directory.CreateDirectory(directory);
            StartCoroutine(Tour());
        }

        IEnumerator Tour()
        {
            var motor = FindFirstObjectByType<PlayerMotor>();
            var follow = FindFirstObjectByType<CameraFollow>();
            var stage = FindFirstObjectByType<StageController>();
            stage.DebugInvulnerable = true;

            // 시작 연출(월드 타이틀)
            yield return new WaitForSeconds(0.9f);
            yield return Capture("00_intro");
            yield return new WaitForSeconds(1.6f);

            var stops = new (string name, float x)[] { ("01_start", 0f), ("02_pipes", 22f), ("03_blocks", 44f), ("04_platform", 88f), ("05_goal", 124f) };
            foreach (var (name, x) in stops)
            {
                motor.Teleport(new Vector3(x, 0.02f, 0f));
                follow.SnapNow();
                yield return new WaitForSeconds(1.2f);
                yield return Capture(name);
            }

            // 달리기 + 점프 구간: 구멍 뒤 평지에서 달리면서 세 장 찍는다.
            motor.Teleport(new Vector3(36f, 0.02f, 0f));
            follow.SnapNow();
            var bot = new TourBot();
            motor.Configure(motor.Settings, bot);
            float t = 0f;
            int shot = 0;
            float[] when = { 0.9f, 1.5f, 2.2f };
            while (shot < when.Length)
            {
                yield return null;
                t += Time.deltaTime;
                bot.Tick(Time.deltaTime);
                if (t >= when[shot])
                {
                    yield return Capture($"06_run_{shot + 1}");
                    shot++;
                }
            }

            // 평지 달리기: 점프 없이 땅에서 달리는 모습을 일정 간격으로 네 장 찍는다 (달리기 모션 확인용).
            // 장면에 적과 가시가 겹쳐 보이지 않도록, 촬영 중에는 위험물을 잠시 꺼 둔다. (투어 주인공은 피격되지 않아 겹쳐 지나가기 때문)
            SetHazards(false);
            bot.NoJump = true;
            // 계단·파이프·가시가 없는 열린 평지(92~100 m)에서 달린다. 바닥이 막히면 달리기 자세가 아니라 멈춘 자세가 찍힌다.
            motor.Teleport(new Vector3(91.5f, 0.02f, 0f));
            follow.SnapNow();
            float rt = 0f;
            int cycle = 0;
            float[] cycleAt = { 0.9f, 1.0f, 1.1f, 1.2f };
            while (cycle < cycleAt.Length)
            {
                yield return null;
                rt += Time.deltaTime;
                bot.Tick(Time.deltaTime);
                if (rt >= cycleAt[cycle])
                {
                    var probe = motor.GetComponentInChildren<Animator>();
                    if (probe != null)
                    {
                        var info = probe.GetCurrentAnimatorStateInfo(0);
                        string state = info.IsName("Run") ? "Run" : info.IsName("Walk") ? "Walk" : info.IsName("Idle") ? "Idle" : info.IsName("Jump") ? "Jump" : info.IsName("Fall") ? "Fall" : "other";
                        Debug.Log($"[TourProbe] shot={cycle + 1} state={state} t={info.normalizedTime:0.00} speed={motor.Velocity.x:0.0} grounded={motor.IsGrounded} x={motor.transform.position.x:0.0} modelEuler={probe.transform.localEulerAngles} inTransition={probe.IsInTransition(0)}");
                    }

                    yield return Capture($"10_runcycle_{cycle + 1}");
                    cycle++;
                }
            }

            // 왼쪽 달리기: 방향을 바꿔서 몸이 제대로 뒤집히고 달리는지 확인한다.
            bot.Direction = -1f;
            float lt = 0f;
            bool leftShot = false;
            while (!leftShot)
            {
                yield return null;
                lt += Time.deltaTime;
                bot.Tick(Time.deltaTime);
                if (lt >= 0.45f)
                {
                    yield return Capture("12_run_left");
                    leftShot = true;
                }
            }

            bot.Direction = 1f;
            bot.Idle = true;

            // 점프: 서 있다가 한 번 뛰어서 올라가는 순간, 정점, 착지 직후를 찍는다 (늘어남과 눌림 확인용).
            yield return new WaitForSeconds(0.5f);
            motor.Teleport(new Vector3(112.5f, 0.02f, 0f));
            follow.SnapNow();
            yield return new WaitForSeconds(0.6f);
            bot.QueueJump();
            float jt = 0f;
            float[] jumpAt = { 0.2f, 0.42f, 0.8f };
            string[] jumpNames = { "13_jump_rise", "13_jump_apex", "13_jump_land" };
            int js = 0;
            while (js < jumpAt.Length)
            {
                yield return null;
                jt += Time.deltaTime;
                if (jt > 0.1f)
                {
                    bot.ForceJumpHeld = true;
                }

                if (jt >= jumpAt[js])
                {
                    yield return Capture(jumpNames[js]);
                    js++;
                }
            }

            bot.ForceJumpHeld = false;
            SetHazards(true);

            // 피격 연출: 피격 이벤트만 발생시켜 붉은 번쩍임과 화면 흔들림을 찍는다 (투어 중에는 실제로 다치지 않는다).
            yield return new WaitForSeconds(0.4f);
            StageEvents.RaisePlayerHurt();
            yield return new WaitForSeconds(0.07f);
            yield return Capture("11_hurt_flash");
            yield return new WaitForSeconds(0.5f);

            // 코인 반짝임: 코인 줄(6~10 m) 한가운데로 이동해서 먹는 순간을 찍는다.
            motor.Teleport(new Vector3(7.5f, 1.0f, 0f));
            follow.SnapNow();
            yield return new WaitForSeconds(0.14f);
            yield return Capture("07_coin_fx");

            // 밟기 이펙트: 가장 가까운 적 바로 위로 이동해서 밟는 순간을 찍는다.
            var enemy = NearestWalker(12f);
            if (enemy != null)
            {
                Vector3 p = enemy.transform.position;
                motor.Teleport(new Vector3(p.x, p.y + 1.15f, 0f));
                follow.SnapNow();
                yield return new WaitForSeconds(0.26f);
                yield return Capture("08_stomp_fx");
            }

            // 클리어 꽃가루: 깃대에 닿아서 터지는 순간을 두 번 찍는다.
            yield return new WaitForSeconds(0.6f);
            motor.Teleport(new Vector3(131.6f, 2.5f, 0f));
            follow.SnapNow();
            yield return new WaitForSeconds(0.55f);
            yield return Capture("09_clear_1");
            yield return new WaitForSeconds(0.9f);
            yield return Capture("09_clear_2");

            Application.Quit();
        }

        readonly System.Collections.Generic.List<GameObject> hiddenHazards = new System.Collections.Generic.List<GameObject>();

        /// <summary>촬영 중에만 적과 가시를 켜고 끈다.</summary>
        void SetHazards(bool visible)
        {
            if (visible)
            {
                foreach (var go in hiddenHazards)
                {
                    if (go != null)
                    {
                        go.SetActive(true);
                    }
                }

                hiddenHazards.Clear();
                return;
            }

            foreach (var walker in FindObjectsByType<WalkerEnemy>(FindObjectsSortMode.None))
            {
                hiddenHazards.Add(walker.gameObject);
                walker.gameObject.SetActive(false);
            }

            foreach (var flyer in FindObjectsByType<FlyingEnemy>(FindObjectsSortMode.None))
            {
                hiddenHazards.Add(flyer.gameObject);
                flyer.gameObject.SetActive(false);
            }

            foreach (var spike in FindObjectsByType<SpikeHazard>(FindObjectsSortMode.None))
            {
                hiddenHazards.Add(spike.gameObject);
                spike.gameObject.SetActive(false);
            }
        }

        static WalkerEnemy NearestWalker(float x)
        {
            WalkerEnemy best = null;
            float bestDistance = float.MaxValue;
            foreach (var walker in FindObjectsByType<WalkerEnemy>(FindObjectsSortMode.None))
            {
                float d = Mathf.Abs(walker.transform.position.x - x);
                if (d < bestDistance)
                {
                    bestDistance = d;
                    best = walker;
                }
            }

            return best;
        }

        IEnumerator Capture(string name)
        {
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(Path.Combine(directory, name + ".png"));
            yield return null;
            yield return null;
        }
    }
}
