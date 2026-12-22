using System.Collections.Generic;
using UnityEngine;

/// English is written in the code; Resources/es.txt holds "english = spanish", one per line.
public static class Loc
{
    static Dictionary<string, string> es;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Clean() => es = null;

    static Dictionary<string, string> Table
    {
        get
        {
            if (es != null) return es;
            es = new Dictionary<string, string>();
            var file = Resources.Load<TextAsset>("es");
            if (!file) return es;
            foreach (string line in file.text.Split('\n'))
            {
                int i = line.IndexOf(" = ");
                if (i > 0) es[line.Substring(0, i).Replace("\\n", "\n")] = line.Substring(i + 3).Trim('\r').Replace("\\n", "\n");
            }
            return es;
        }
    }

    public static string T(string s)
    {
        if (string.IsNullOrEmpty(s) || !Options.Spanish) return s;
        if (Table.TryGetValue(s, out string t)) return t;
        return s;
    }

    public static string F(string s, params object[] a)
    {
        for (int i = 0; i < a.Length; i++) if (a[i] is string w) a[i] = T(w);
        return string.Format(T(s), a);
    }
}
