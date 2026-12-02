using System.Collections;
using System.Text;
using Mario.Gameplay.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Mario.Tests.PlayMode
{
    /// <summary>
    /// 가짜 입력이 아니라 실제 Input System(PlayerInputReader)을 쓰는 테스트.
    /// 아무것도 누르지 않았을 때 플레이어가 혼자 움직이면 안 된다.
    /// </summary>
    public class RealInputTests
    {
        const string StageScene = "Stage_1-1";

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
        public IEnumerator Idle_RealInput_DoesNotMovePlayer()
        {
            yield return SceneManager.LoadSceneAsync(StageScene, LoadSceneMode.Additive);
            yield return null;

            var sb = new StringBuilder("[Input] devices:");
            foreach (var device in InputSystem.devices)
            {
                sb.Append($" {device.layout}({device.displayName})");
            }

            Debug.Log(sb.ToString());

            var motor = Object.FindFirstObjectByType<PlayerMotor>();
            var reader = motor.GetComponent<PlayerInputReader>();
            Assert.That(reader, Is.Not.Null);
            Assert.That(reader.enabled, Is.True, "입력 읽기가 켜져 있어야 한다");

            float startX = motor.transform.position.x;
            float maxMoveX = 0f;
            for (int i = 0; i < TestStage.StepsFor(3f); i++)
            {
                yield return new WaitForFixedUpdate();
                maxMoveX = Mathf.Max(maxMoveX, Mathf.Abs(reader.MoveX));
            }

            Debug.Log($"[Input] MoveX max={maxMoveX:0.000} startX={startX:0.00} endX={motor.transform.position.x:0.00}");
            Assert.That(maxMoveX, Is.LessThan(0.05f), "아무 입력이 없는데 MoveX가 0이 아니다 (게임패드 드리프트나 바인딩 문제)");
            Assert.That(Mathf.Abs(motor.transform.position.x - startX), Is.LessThan(0.5f), "입력이 없는데 플레이어가 움직였다");
        }
    }
}
