using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Mario.Tests.PlayMode
{
    /// <summary>001 AC-8 (FR-012, FR-013): 카메라 추적과 스크롤 잠금.</summary>
    public class CameraFollowTests
    {
        TestStage stage;

        [SetUp]
        public void SetUp()
        {
            stage = new TestStage();
        }

        [TearDown]
        public void TearDown()
        {
            stage.Dispose();
        }

        [UnityTest]
        public IEnumerator Camera_FollowsRight_DoesNotScrollLeft_PlayerBlocked()
        {
            stage.Ground(-50f, 300f);
            var (motor, input) = stage.Player(new Vector3(0f, 0.01f, 0f));
            var follow = stage.Camera(motor, -50f, 300f);
            yield return TestStage.Steps(5);

            float startCameraX = follow.transform.position.x;
            input.MoveX = 1f;
            float runUntil = Time.time + 3.5f;
            while (Time.time < runUntil)
            {
                yield return null;
            }

            Assert.That(motor.Body.position.x, Is.GreaterThan(18f), "오른쪽으로 20 m 가량 이동해야 한다");
            Assert.That(follow.transform.position.x, Is.GreaterThan(startCameraX + 10f), "카메라가 따라와야 한다");

            float cameraXBeforeTurn = follow.transform.position.x;
            float previousX = cameraXBeforeTurn;
            float maxBackwardStep = 0f;
            input.MoveX = -1f;
            float backUntil = Time.time + 6f;
            while (Time.time < backUntil)
            {
                yield return null;
                float x = follow.transform.position.x;
                maxBackwardStep = Mathf.Max(maxBackwardStep, previousX - x);
                previousX = x;
            }

            Assert.That(maxBackwardStep, Is.LessThanOrEqualTo(1e-4f), "카메라는 왼쪽으로 움직이지 않아야 한다");

            float playerLeft = motor.Body.position.x - TestStage.PlayerRadius;
            Assert.That(playerLeft, Is.GreaterThanOrEqualTo(follow.LeftEdgeX - 0.1f), "플레이어는 화면 왼쪽 끝을 넘지 않아야 한다");
            Assert.That(playerLeft, Is.LessThan(follow.LeftEdgeX + 0.5f), "플레이어는 화면 왼쪽 끝에서 멈춰 있어야 한다");
        }
    }
}
