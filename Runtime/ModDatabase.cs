// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 Astra
using ChudPad.Core;

namespace ChudPad.Runtime;

internal sealed partial class PadController
{
    private IGrouping<string, ClientRule>[] DatabaseEntries() => Feed.Current.Rules.GroupBy(r => r.Client, StringComparer.OrdinalIgnoreCase).OrderBy(g => g.Key, StringComparer.OrdinalIgnoreCase).ToArray();

    private string DatabaseText()
    {
        var entries = DatabaseEntries();
        if (entries.Length == 0) return "Database empty";
        var entry = entries[Math.Min(databaseEntry, entries.Length - 1)];
        return entry.Key + "\nUnverified property associations\n" + string.Join("\n\n", entry.Select(r => r.Property + (r.Match == "equals" ? " = " + r.Value : " (present)") + "\n" + r.Explanation + "\nSource: " + r.Source));
    }

    private void DatabaseView(PadView view)
    {
        var entries = DatabaseEntries();
        if (section == "database-entry")
        {
            view.Text = DatabaseText(); view.Add("Copy Entry", "database-copy"); view.Add("Back", "database-list"); return;
        }
        int pages = Math.Max(1, (entries.Length + 3) / 4);
        listPage = Math.Min(listPage, pages - 1);
        view.Text = "Known Mods   |   " + entries.Length + " entries\n" + Feed.Current.Rules.Count + " rules   |   " + (listPage + 1) + "/" + pages;
        for (int i = listPage * 4; i < Math.Min(entries.Length, listPage * 4 + 4); i++)
            view.Add(entries[i].Key + "  (" + entries[i].Count() + ")", "database:" + i);
        view.ListActions = view.Actions.Count;
        view.Add("Previous", "prev", listPage > 0); view.Add("Next", "next", listPage + 1 < pages); view.Add("Back", "database-back");
    }
}
