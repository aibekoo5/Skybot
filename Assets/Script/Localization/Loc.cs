using System;
using System.Collections.Generic;
using UnityEngine;

public enum Lang { En, Ru, Kk }

public static class Loc
{
    public static readonly string[] Codes = { "en", "ru", "kk" };
    public static readonly string[] Names = { "ENG", "РУС", "ҚАЗ" };

    static Dictionary<string, string[]> table;
    static Lang? current;

    public static event Action Changed;

    public static Lang Current
    {
        get
        {
            if (current == null) current = FromCode(SaveSystem.Settings.language);
            return current.Value;
        }
    }

    public static IEnumerable<string> Keys { get { Load(); return table.Keys; } }

    public static void Set(Lang lang)
    {
        current = lang;
        SaveSystem.Settings.language = Codes[(int)lang];
        SaveSystem.SaveSoon();
        Changed?.Invoke();
    }

    public static bool Has(string key) { Load(); return key != null && table.ContainsKey(key); }

    public static string T(string key) => T(key, Current);

    public static string T(string key, Lang lang)
    {
        if (string.IsNullOrEmpty(key)) return key;
        Load();
        if (!table.TryGetValue(key, out string[] row)) return key;
        string s = row[(int)lang];
        return string.IsNullOrEmpty(s) ? row[0] : s;
    }

    public static string F(string key, params object[] args) => string.Format(T(key), args);

    public static Lang FromCode(string code)
    {
        int i = Array.IndexOf(Codes, code);
        if (i >= 0) return (Lang)i;
        return Application.systemLanguage == SystemLanguage.Russian ? Lang.Ru : Lang.En;
    }

    public static void Reload() { table = null; current = null; }

    static void Load()
    {
        if (table != null) return;
        table = new Dictionary<string, string[]>();
        TextAsset file = Resources.Load<TextAsset>("Localization/strings");
        if (file == null) { Debug.LogError("Resources/Localization/strings.txt not found"); return; }

        foreach (string raw in file.text.Split('\n'))
        {
            string line = raw.TrimEnd('\r');
            if (line.Length == 0 || line.StartsWith("#")) continue;
            string[] cols = line.Split('\t');
            if (cols.Length < 4) { Debug.LogWarning("Localization: bad line " + line); continue; }
            string[] row = new string[3];
            for (int i = 0; i < 3; i++) row[i] = Unescape(cols[i + 1]);
            table[Unescape(cols[0])] = row;
        }
    }

    static string Unescape(string s) => s.Replace("\\n", "\n").Replace("\\t", "\t");
}
