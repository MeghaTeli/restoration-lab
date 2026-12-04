// Assets/Tests/EditMode/TestCases.cs
// Loads the real case files from Assets/Resources/Cases for the tests.
using System.Collections.Generic;
using RL.Core;
using UnityEngine;

namespace RL.Tests
{
    public static class TestCases
    {
        public static string Text(string name)
        {
            var ta = Resources.Load<TextAsset>("Cases/" + name);
            Assert(ta != null, "Missing Assets/Resources/Cases/" + name + ".json");
            return ta.text;
        }

        public static CaseDef Load(string id) => CaseLoader.Parse(Text(id));

        public static List<string> Catalog() => CaseLoader.ParseCatalog(Text("catalog"));

        static void Assert(bool ok, string msg) { if (!ok) throw new System.Exception(msg); }
    }
}
