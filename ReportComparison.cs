namespace Barracuda;

internal static class ReportComparison
{
    public static PolicyReport Compare(PolicyReport before, PolicyReport after)
    {
        var common = before.Scopes.Intersect(after.Scopes).ToArray();
        var previous = Group(before, common);
        var current = Group(after, common);
        var changes = new List<PolicyRow>();
        foreach (var key in previous.Keys.Union(current.Keys))
        {
            var oldRows = previous.GetValueOrDefault(key) ?? [];
            var newRows = current.GetValueOrDefault(key) ?? [];
            if (Values(oldRows).SetEquals(Values(newRows))) continue;
            var row = newRows.FirstOrDefault() ?? oldRows[0];
            var change = oldRows.Length == 0 ? "Eklendi" : newRows.Length == 0 ? "Kaldırıldı" : "Değişti";
            changes.Add(row with
            {
                Value = $"{change}  ·  {Format(oldRows)} → {Format(newRows)}",
                Xml = $"ÖNCE\n{Details(oldRows)}\n\nSONRA\n{Details(newRows)}",
            });
        }
        var missing = Enum.GetValues<Scope>().Except(common).Select(scope => scope == Scope.Computer ? "bilgisayar" : "kullanıcı").ToArray();
        var note = missing.Length == 0 ? "" : $"Ortak olmayan kapsamlar karşılaştırılamadı ({string.Join(", ", missing)}).";
        return new PolicyReport(changes.OrderBy(row => row.Scope).ThenBy(row => row.Name).ToArray(), common, note);
    }

    private static Dictionary<(Scope, string, string), PolicyRow[]> Group(PolicyReport report, Scope[] scopes) =>
        report.Rows.Where(row => row.Kind == RowKind.Setting && scopes.Contains(row.Scope))
            .GroupBy(row => (row.Scope, row.Area.ToUpperInvariant(),
                (string.IsNullOrEmpty(row.SettingPath) ? row.Name : row.SettingPath).ToUpperInvariant()))
            .ToDictionary(group => group.Key, group => group.ToArray());

    private static HashSet<(string, string)> Values(PolicyRow[] rows) => rows.Select(row => (row.Value, row.Source.ToUpperInvariant())).ToHashSet();

    private static string Format(PolicyRow[] rows) => rows.Length == 0 ? "Kayıt yok"
        : string.Join(" / ", rows.Select(row => $"{row.Value} [{(row.Source.Length > 0 ? row.Source : "Kaynak belirtilmemiş")}]").Distinct());

    private static string Details(PolicyRow[] rows) => $"{Format(rows)}\n{string.Join("\n\n", rows.Select(row => row.Xml))}";
}
