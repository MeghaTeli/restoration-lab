// Assets/Tests/PlayMode/CaseGuideOnceTests.cs
// Playtest: "whenever we make artifacts the guide always pops up for every new artifact; it should only come the first time".
using System.Collections;
using System.Linq;
using NUnit.Framework;
using RL.Core;
using RL.Presentation;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace RL.PlayTests
{
    public class CaseGuideOnceTests
    {
        const string Key = "rl_case_guide_once_test";

        static IEnumerator OpenSheet()
        {
            var g = Game.I;
            g.Save.active.shardsDelivered = g.ShardsRequired;
            var bench = Station.All.OfType<BenchStation>().First(b => b.hall == 1 && b.benchIndex == 0);
            bench.Use();
            for (int i = 0; i < 20 && !CaseSheet.IsOpen; i++) yield return null;
            Assert.IsTrue(CaseSheet.IsOpen, "the case sheet opened");
            for (int i = 0; i < 10; i++) yield return null;
        }

        [UnityTest]
        public IEnumerator CaseSheetGuide_DoesNotComeBack_OnceAnArtifactIsRestored()
        {
            LogAssert.ignoreFailingMessages = true;
            float volume = AudioListener.volume; AudioListener.volume = 0f;
            try
            {
                SaveSystem.Key = Key; PlayerPrefs.DeleteKey(Key);
                SceneManager.LoadScene("Hall_Egypt");
                while (Game.I == null || Hud.I == null || PlayerController.I == null) yield return null;
                yield return null;
                var s = Game.I.Save;
                for (int i = 0; i < 10; i++) { if (Panels.IsOpen) Panels.CloseForAutopilot(); yield return null; }

                // a save where a case was restored but the sheet's guide was never finished (the playtest's save)
                Assert.IsFalse(Tips.Done(s, "case"));
                var restored = new CaseRecord { done = true, quality = 3 };
                s.cases["E1_done_before"] = restored;
                yield return OpenSheet();
                Assert.IsFalse(Coach.Active, "the case sheet guide does not show again for a new artifact");
                CaseSheet.Close();
                for (int i = 0; i < 5; i++) yield return null;

                // a brand new player: it shows the first time
                s.cases.Remove("E1_done_before");
                yield return OpenSheet();
                Assert.IsTrue(Coach.Active, "the very first case sheet is explained");
            }
            finally
            {
                AudioListener.volume = volume;
                if (CaseSheet.IsOpen) CaseSheet.Close();
                if (Panels.IsOpen) Panels.CloseForAutopilot();
                PlayerPrefs.DeleteKey(Key); SaveSystem.Key = SaveSystem.DefaultKey;
            }
        }
    }
}
