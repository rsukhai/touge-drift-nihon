using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using TougeDrift.Core;
using TougeDrift.Data;
using TougeDrift.Vehicle;

namespace TougeDrift.Tests
{
    /// <summary>The car on a Rigidbody2D in an empty world: accelerates straight, steers, reaches a drift angle.</summary>
    public class CarPhysicsTests
    {
        CarController2D Spawn(ScriptedInput inp)
        {
            var car = ScriptableObject.CreateInstance<CarDataSO>();
            var c = CarFactory.Spawn(car, car.ToSpec(), Vector2.zero, 0f, Color.white, "TestCar", null);
            c.InputSource = inp; return c;
        }

        [UnityTest]
        public IEnumerator AcceleratesStraightUp()
        {
            Debug.Log("Physics: fixedDt=" + Time.fixedDeltaTime + " simMode=" + Physics2D.simulationMode + " timeScale=" + Time.timeScale);
            var inp = new ScriptedInput { Throttle = 1f };
            var c = Spawn(inp);
            for (int i = 0; i < 6; i++) { yield return new WaitForSeconds(0.5f); Debug.Log("CAR t=" + (i + 1) * 0.5f + " pos=" + c.Body.position + " vel=" + c.Body.linearVelocity + " rot=" + c.Body.rotation + " spd=" + c.SpeedMps + " model=" + (c.Model != null)); }
            Assert.Greater(c.Body.position.y, 1f, "moved up");
            Assert.Greater(c.SpeedMps, 3f);
            Object.Destroy(c.gameObject);
        }

        [UnityTest]
        public IEnumerator SteeringRotatesTheCar()
        {
            var inp = new ScriptedInput { Throttle = 0.5f, Steer = 0.3f };
            var c = Spawn(inp);
            yield return new WaitForSeconds(3f);
            Debug.Log("STEER rot=" + c.Body.rotation + " pos=" + c.Body.position + " spd=" + c.SpeedMps);
            Assert.Greater(Mathf.Abs(Mathf.DeltaAngle(0f, c.Body.rotation)), 5f);
            Object.Destroy(c.gameObject);
        }
    }
}
