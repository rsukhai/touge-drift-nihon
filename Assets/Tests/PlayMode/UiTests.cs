using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using TougeDrift.UI;

namespace TougeDrift.Tests
{
    public class UiTests
    {
        [Test] public void PixelFontsAreLoadedFromUiAssets() { Assert.IsNotNull(UIAssets.I, "UIAssets"); Assert.IsTrue(PixelText.Ready(PixelText.Face.Small)); Assert.IsTrue(PixelText.Ready(PixelText.Face.Tall)); Assert.IsNotNull(UIAssets.Sprite("panel_dark")); }

        [UnityTest]
        public IEnumerator PixelTextBuildsQuads()
        {
            var canvas = UIFactory.CreateCanvas("t");
            var l = UIFactory.At(UIFactory.Label(canvas.transform, "ПРОДОВЖИТИ 123", 1), 0, 0, 200, 10);
            yield return null; yield return null;
            Canvas.ForceUpdateCanvases();
            Debug.Log("PIXELTEXT quads=" + l.DebugQuadCount + " rect=" + l.rectTransform.rect + " tex=" + l.mainTexture);
            var vh = new UnityEngine.UI.VertexHelper();
            typeof(PixelText).GetMethod("OnPopulateMesh", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance, null, new[] { typeof(UnityEngine.UI.VertexHelper) }, null).Invoke(l, new object[] { vh });
            Debug.Log("PIXELTEXT direct verts=" + vh.currentVertCount + " color=" + l.color + " scale=" + l.scale + " text='" + l.Text + "'");
            Assert.Greater(vh.currentVertCount, 20);
            Object.Destroy(canvas.gameObject);
        }

        [UnityTest]
        public IEnumerator GarageShowsAllFiveCarsWithoutPriceOrLock()
        {
            var gm = TougeDrift.Core.GameManager.Ensure(); gm.ResetSaveForTests();
            var go = new GameObject("garage"); go.AddComponent<GarageUI>(); yield return null; yield return null;
            // only this garage's own car list: other objects in the scene (left by earlier tests) must not count
            Canvas garage = null; foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None)) if (c.name == "Garage") garage = c;
            Assert.IsNotNull(garage, "garage canvas"); var list = garage.transform.Find("cars"); Assert.IsNotNull(list, "car list");
            int cars = 0;
            foreach (var b in list.GetComponentsInChildren<UnityEngine.UI.Button>())
            {
                var t = b.GetComponentInChildren<PixelText>(); if (t == null) continue;
                cars++; Assert.IsFalse(t.Text.Contains("[¥]"), "locked tag: " + t.Text);
            }
            Assert.AreEqual(5, cars, "five playable cars listed"); Assert.IsFalse(BuyButtonIn(garage), "no buy button");
            Object.Destroy(go); foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None)) Object.Destroy(c.gameObject); yield return null;
        }

        static bool BuyButtonIn(Canvas c) { foreach (var t in c.GetComponentsInChildren<PixelText>()) if (t.Text == "КУПИТИ") return true; return false; }
    }
}
