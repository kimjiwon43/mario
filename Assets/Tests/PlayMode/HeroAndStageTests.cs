using System.Collections;
using Mario.Gameplay.Player;
using Mario.Gameplay.Stage;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Mario.Tests.PlayMode
{
    /// <summary>
    /// 주인공 애니메이션과 Stage_1-1 씬이 실제 실행에서 동작하는지 확인한다.
    /// 씬과 프리팹은 Mario/Setup/Build Stage 1-1로 만든다.
    /// </summary>
    public class HeroAndStageTests
    {
        const string StageScene = "Stage_1-1";

        /// <summary>스테이지를 추가 로드한다 (다른 테스트의 장면에 남지 않도록 TearDown에서 내린다).</summary>
        static IEnumerator LoadStage()
        {
            yield return SceneManager.LoadSceneAsync(StageScene, LoadSceneMode.Additive);
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator UnloadStage()
        {
            var scene = SceneManager.GetSceneByName(StageScene);
            if (scene.IsValid() && scene.isLoaded)
            {
                yield return SceneManager.UnloadSceneAsync(scene);
            }
        }

        [UnityTest]
        public IEnumerator Hero_Animator_Follows_Movement_States()
        {
            yield return LoadStage();

            var motor = Object.FindFirstObjectByType<PlayerMotor>();
            Assert.That(motor, Is.Not.Null, "씬에 플레이어가 있어야 한다");
            var fake = new FakePlayerInput();
            motor.Configure(motor.Settings, fake);

            var animator = motor.GetComponentInChildren<Animator>();
            Assert.That(animator, Is.Not.Null, "주인공 모델에 Animator가 있어야 한다");
            Assert.That(animator.runtimeAnimatorController, Is.Not.Null, "Animator에 컨트롤러가 연결되어 있어야 한다");

            yield return TestStage.Steps(TestStage.StepsFor(0.5f));
            yield return WaitForState(animator, "Idle", 1f);

            fake.MoveX = 1f;
            fake.RunHeld = false;
            yield return TestStage.Steps(TestStage.StepsFor(0.5f));
            yield return WaitForState(animator, "Walk", 1.5f);

            fake.RunHeld = true;
            yield return TestStage.Steps(TestStage.StepsFor(1f));
            yield return WaitForState(animator, "Run", 1.5f);

            fake.PressJump();
            yield return TestStage.Steps(5);
            yield return WaitForState(animator, "Jump", 0.5f);
            fake.JumpHeld = false;
        }

        [UnityTest]
        public IEnumerator Stage_Plays_Through_Start_Section()
        {
            yield return LoadStage();

            var motor = Object.FindFirstObjectByType<PlayerMotor>();
            var stage = Object.FindFirstObjectByType<StageController>();
            Assert.That(motor, Is.Not.Null);
            Assert.That(stage, Is.Not.Null);
            var fake = new FakePlayerInput { MoveX = 1f, RunHeld = false };
            motor.Configure(motor.Settings, fake);

            // 걸으면서 일정 간격으로 점프해 코인(6~10 m)을 먹는다.
            float until = Time.time + 5f;
            int step = 0;
            while (Time.time < until)
            {
                if (step++ % 40 == 0)
                {
                    fake.PressJump();
                }

                yield return new WaitForFixedUpdate();
                if (step % 40 == 20)
                {
                    fake.JumpHeld = false;
                }
            }

            float x = motor.transform.position.x;
            Assert.That(x > 10f || x < 2f, Is.True, $"플레이어가 앞으로 나아가거나(리스폰했다면 시작점 근처) 있어야 한다. x={x:0.0}");
            Assert.That(stage.Lives, Is.GreaterThan(0), "시작 구간에서 게임오버가 되면 안 된다");
            Assert.That(stage.Coins, Is.GreaterThan(0), "시작 구간의 코인을 하나 이상 먹어야 한다");
            Assert.That(stage.IsGameOver, Is.False);
        }

        [UnityTest]
        public IEnumerator Stage_Contains_Varco_Models_With_Textures()
        {
            yield return LoadStage();

            int renderers = 0;
            int untextured = 0;
            foreach (var renderer in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
            {
                if (renderer.name != "Visual" && renderer.name != "texture_mapping")
                {
                    continue;
                }

                renderers++;
                var material = renderer.sharedMaterial;
                if (material == null || !material.HasProperty("_BaseMap") || material.GetTexture("_BaseMap") == null)
                {
                    untextured++;
                }
            }

            foreach (var renderer in Object.FindObjectsByType<SkinnedMeshRenderer>(FindObjectsSortMode.None))
            {
                renderers++;
                var material = renderer.sharedMaterial;
                if (material == null || !material.HasProperty("_BaseMap") || material.GetTexture("_BaseMap") == null)
                {
                    untextured++;
                }
            }

            Assert.That(renderers, Is.GreaterThan(30), "VARCO 모델이 장면에 충분히 배치되어 있어야 한다");
            Assert.That(untextured, Is.EqualTo(0), "모든 VARCO 모델에 텍스처가 입혀져 있어야 한다");
        }

        static IEnumerator WaitForState(Animator animator, string state, float timeout)
        {
            float until = Time.time + timeout;
            while (Time.time < until)
            {
                if (animator.GetCurrentAnimatorStateInfo(0).IsName(state))
                {
                    yield break;
                }

                yield return null;
            }

            Assert.Fail($"Animator가 {timeout}초 안에 '{state}' 상태가 되지 않았다. 현재 상태 해시={animator.GetCurrentAnimatorStateInfo(0).shortNameHash}");
        }
    }
}
