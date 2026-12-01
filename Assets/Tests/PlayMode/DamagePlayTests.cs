using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using TougeDrift.Core;
using TougeDrift.Data;
using TougeDrift.Vehicle;

namespace TougeDrift.Tests
{
    /// <summary>A real Rigidbody2D crash: the AE86 drives into a wall nose first and gets front + engine damage, a slower engine and dented frames.</summary>
    public class DamagePlayTests
    {
        [UnityTest]
        public IEnumerator HeadOnWallHitDamagesTheFront()
        {
            var db = GameDatabase.Load(); var data = db.GetCar(GameIds.CarAe86);
            var car = CarFactory.Spawn(data, data.ToSpec(), Vector2.zero, 0f, data.paintColor, "DmgCar", null, CarPaint.Bake(data, data.paintColor));
            var dmg = car.GetComponent<CarDamage>(); Assert.IsNotNull(dmg, "every spawned car has CarDamage");
            dmg.Strength = DamageRules.Strength((int)DamageRules.Mode.Normal);
            var wall = new GameObject("Wall"); wall.transform.position = new Vector2(0f, 9f); wall.AddComponent<BoxCollider2D>().size = new Vector2(8f, 1f);
            float hitKmh = 0f; dmg.Damaged += (z, a, k) => hitKmh = Mathf.Max(hitKmh, k);
            car.InputSource = new ScriptedInput { Throttle = 1f };
            float t0 = Time.time;
            while (Time.time - t0 < 8f && dmg.State.front <= 0f) yield return new WaitForFixedUpdate();
            yield return null; yield return null;
            Debug.Log("DAMAGE hit=" + hitKmh + " front=" + dmg.State.front + " engine=" + dmg.State.engine + " power=" + car.Model.damage.powerMul);
            Assert.Greater(dmg.State.front, 0f, "front damaged"); Assert.Greater(dmg.State.engine, 0f, "engine hurt");
            Assert.AreEqual(0f, dmg.State.rear + dmg.State.left + dmg.State.right, 1e-5f, "only the front");
            Assert.Less(car.Model.damage.powerMul, 1f, "less power");
            var body = GameObject.Find("DmgCar_visual/body").GetComponent<SpriteRenderer>();
            if (DamageRules.Stage(dmg.State.front) > 0) StringAssert.EndsWith("#damaged", body.sprite.texture.name, "dented frames shown");
            Object.Destroy(car.gameObject); Object.Destroy(wall); yield return null;
        }
    }
}
