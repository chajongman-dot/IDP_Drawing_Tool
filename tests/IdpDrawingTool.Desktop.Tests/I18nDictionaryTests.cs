using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using IdpDrawingTool.Core.Compare;
using IdpDrawingTool.Core.Files;
using IdpDrawingTool.Core.Model;
using IdpDrawingTool.Desktop.Services;
using IdpDrawingTool.Desktop.ViewModels;
using Xunit.Abstractions;

namespace IdpDrawingTool.Desktop.Tests;

/// <summary>
/// 화면 언어 선택(F-40) 구현 단위 ② 시험(test-plan 1.8.2 단위 L-U01~L-U08·L-U10·L-U15~L-U19, 1.8.3 L-H07·L-H10·L-H15·L-H21·L-H27 일부).
/// 사전 파일은 앱이 읽는 그대로(<see cref="StringTable.Korean"/>·<see cref="StringTable.English"/>) 읽는다. 언어를 바꾸는 시험은 한 컬렉션으로
/// 직렬화하고 끝에 한국어로 되돌린다. 영어 기대값은 literal이 아니라 영어 사전 값이다(번역을 다듬어도 시험이 깨지지 않게).
/// </summary>
[Collection("Language")]
public partial class I18nDictionaryTests(ITestOutputHelper output)
{
    private static IReadOnlyDictionary<string, string> Ko => StringTable.Korean().Map;

    private static IReadOnlyDictionary<string, string> En => StringTable.English().Map;

    private static readonly Regex Placeholder = PlaceholderRegex();

    [GeneratedRegex(@"\{[A-Za-z0-9_]+\}")]
    private static partial Regex PlaceholderRegex();

    private static string RepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "IdpDrawingTool.sln")))
        {
            dir = dir.Parent;
        }

        return dir?.FullName ?? throw new InvalidOperationException("repo root not found");
    }

    private static string StripAccess(string menuText) => menuText.Replace("_", string.Empty, StringComparison.Ordinal);

    private static bool HasHangul(string s) => s.Any(c => c is >= '가' and <= '힣' or >= 'ㄱ' and <= 'ㅣ');

    // ---- L-U01~L-U04 ---------------------------------------------------------------

    [AvaloniaFact]
    [Trait("AC", "AC-187")]
    [Trait("Plan", "L-U01")]
    [Trait("Category", "I18n")]
    public void S0_AC187_KeySets_AreIdentical_BothDirections_IncludingNewKeys()
    {
        var missing = Ko.Keys.Except(En.Keys, StringComparer.Ordinal).Order(StringComparer.Ordinal).ToList();
        var orphan = En.Keys.Except(Ko.Keys, StringComparer.Ordinal).Order(StringComparer.Ordinal).ToList();
        Assert.True(missing.Count == 0, "영어 누락 " + missing.Count + ": " + string.Join(", ", missing));
        Assert.True(orphan.Count == 0, "한국어에 없는 영어 키 " + orphan.Count + ": " + string.Join(", ", orphan));

        string[] required =
        [
            "lang.control", "lang.tip", "dlg.settings.language", "dlg.settings.languageNote", "compare.csvPrefix",
            "csv.header.no", "csv.header.summary", "csv.kind.Deleted", "entity.kind.MText", "diff.summary.more", "diff.summary.shape",
        ];
        Assert.All(required, k => Assert.True(En.ContainsKey(k) && Ko.ContainsKey(k), k));
        output.WriteLine("keys ko=" + Ko.Count + " en=" + En.Count);
    }

    [AvaloniaFact]
    [Trait("AC", "AC-187")]
    [Trait("Plan", "L-U02")]
    [Trait("Category", "I18n")]
    public void S0_AC187_EnglishValues_AreNotBlank()
    {
        var blank = En.Where(kv => string.IsNullOrWhiteSpace(kv.Value) && !Ko[kv.Key].All(char.IsWhiteSpace)).Select(kv => kv.Key).ToList();
        Assert.True(blank.Count == 0, string.Join(", ", blank));
    }

    [AvaloniaFact]
    [Trait("AC", "AC-187")]
    [Trait("Plan", "L-U03")]
    [Trait("Category", "I18n")]
    public void S0_AC187_Placeholders_HaveSameNamesAndCounts_InBothLanguages()
    {
        var bad = new List<string>();
        foreach (var (key, ko) in Ko)
        {
            var kn = Placeholder.Matches(ko).Select(m => m.Value).Order(StringComparer.Ordinal).ToList();
            var en = Placeholder.Matches(En[key]).Select(m => m.Value).Order(StringComparer.Ordinal).ToList();
            if (!kn.SequenceEqual(en))
            {
                bad.Add(key + " ko=[" + string.Join(",", kn) + "] en=[" + string.Join(",", en) + "]");
            }
        }

        Assert.True(bad.Count == 0, string.Join("\n", bad));
    }

    /// <summary>의도적으로 한국어와 같은 값(번역하지 않는 고정 표기·기호). 이 밖의 같은 값은 복사 의심으로 출력만 한다(실패 아님).</summary>
    private static readonly HashSet<string> SameAllowed = new(StringComparer.Ordinal)
    {
        "label.layerState.off", "label.layerState.frozen", "label.layerState.locked", "icon.error", "icon.warning", "icon.info",
        "measure.dx", "measure.dy", "status.cursorNone", "status.cursor", "status.dxfFormat", "tip.editbar.format", "prop.kindSeparator",
        "prop.kindCount", "prop.color.byLayer", "prop.color.byBlock", "s6.col.no", "dlg.style.byLayer", "dlg.style.byBlock", "dlg.style.current.aci",
        "dlg.style.current.aciNamed", "label.font.truetype", "version.AC1015", "version.AC1018", "version.AC1021", "version.AC1024", "version.AC1027",
        "version.AC1032", "s6.versions", "prompt.label.radius", "csv.header.x", "csv.header.y", "csv.header.layer", "diff.prop.Layer",
    };

    [AvaloniaFact]
    [Trait("AC", "AC-187")]
    [Trait("Plan", "L-U04")]
    [Trait("Category", "I18n")]
    public void S0_AC187_EnglishEqualToKorean_IsListedNotFailed_AndHangulOnlyInAllowedPlaces()
    {
        var same = En.Where(kv => kv.Value == Ko[kv.Key] && !SameAllowed.Contains(kv.Key)).Select(kv => kv.Key + " = " + kv.Value).ToList();
        output.WriteLine("복사 의심(영어=한국어, 허용 목록 밖) " + same.Count + "건:\n" + string.Join("\n", same));

        // 영어 문구 속 한글은 번역하지 않는 고정 표기(예: 번들 글꼴 이름)뿐이어야 한다.
        var hangul = En.Where(kv => HasHangul(kv.Value)).Select(kv => kv.Key + " = " + kv.Value).ToList();
        Assert.True(hangul.Count == 0, string.Join("\n", hangul));
    }

    // ---- L-U05~L-U08 ---------------------------------------------------------------

    [AvaloniaFact]
    [Trait("AC", "AC-188")]
    [Trait("Plan", "L-U05")]
    [Trait("Category", "I18n")]
    public void S0_AC188_CodeAndXamlKeys_AllExistInBothDictionaries()
    {
        var src = Path.Combine(RepoRoot(), "src", "IdpDrawingTool.Desktop");
        var used = new Dictionary<string, string>(StringComparer.Ordinal);
        var call = new Regex("(?:Strings\\.(?:Get|Format)|LocalizedText\\.Of)\\(\\s*\"([A-Za-z0-9_.]+)\"");
        foreach (var f in Directory.EnumerateFiles(src, "*.cs", SearchOption.AllDirectories).Where(p => !p.Contains(Path.DirectorySeparatorChar + "obj" + Path.DirectorySeparatorChar, StringComparison.Ordinal) && !p.Contains(Path.DirectorySeparatorChar + "bin" + Path.DirectorySeparatorChar, StringComparison.Ordinal)))
        {
            foreach (Match m in call.Matches(File.ReadAllText(f)))
            {
                // 끝이 점인 것은 문자열 연결로 만드는 키의 앞부분이다(L-U06이 enum 전체로 확인한다).
                if (!m.Groups[1].Value.EndsWith('.'))
                {
                    used.TryAdd(m.Groups[1].Value, Path.GetFileName(f));
                }
            }
        }

        var dyn = new Regex("\\{DynamicResource ([A-Za-z0-9_.]+)\\}");
        foreach (var f in Directory.EnumerateFiles(src, "*.axaml", SearchOption.AllDirectories).Where(p => !p.Contains(Path.DirectorySeparatorChar + "obj" + Path.DirectorySeparatorChar, StringComparison.Ordinal) && !p.Contains(Path.DirectorySeparatorChar + "bin" + Path.DirectorySeparatorChar, StringComparison.Ordinal) && !p.Contains("Strings", StringComparison.Ordinal)))
        {
            foreach (Match m in dyn.Matches(File.ReadAllText(f)))
            {
                // 문구 키는 점이 있다(색·간격·글꼴 토큰은 점이 없는 PascalCase).
                if (m.Groups[1].Value.Contains('.', StringComparison.Ordinal))
                {
                    used.TryAdd(m.Groups[1].Value, Path.GetFileName(f));
                }
            }
        }

        Assert.True(used.Count > 100, "추출한 키가 너무 적다: " + used.Count);
        var missingKo = used.Where(kv => !Ko.ContainsKey(kv.Key)).Select(kv => kv.Key + " (" + kv.Value + ")").ToList();
        var missingEn = used.Where(kv => !En.ContainsKey(kv.Key)).Select(kv => kv.Key + " (" + kv.Value + ")").ToList();
        Assert.True(missingKo.Count == 0, "한국어 사전에 없음: " + string.Join(", ", missingKo));
        Assert.True(missingEn.Count == 0, "영어 사전에 없음: " + string.Join(", ", missingEn));
    }

    [AvaloniaFact]
    [Trait("AC", "AC-188")]
    [Trait("AC", "AC-183")]
    [Trait("Plan", "L-U06")]
    [Trait("Category", "I18n")]
    public void S0_AC188_ConcatenatedKeys_EnumsAndRanges_ExistInBothDictionaries()
    {
        var keys = new List<string>();
        keys.AddRange(Enum.GetNames<DiffKind>().SelectMany(n => new[] { "diff.kind." + n, "csv.kind." + n }));
        keys.AddRange(Enum.GetNames<EntityKind>().SelectMany(n => new[] { "entity.kind." + n, "label.entityKind." + n }));
        keys.AddRange(Enum.GetNames<PropertyKey>().Select(n => "diff.prop." + n));
        keys.AddRange(new[] { "AC1015", "AC1018", "AC1021", "AC1024", "AC1027", "AC1032" }.Select(v => "version." + v));
        keys.AddRange(new[] { "AC1021", "AC1024", "AC1027", "AC1032" }.Select(v => "save.version." + v));
        keys.AddRange(new[] { "Black", "White" }.Select(v => "status.background." + v));
        keys.AddRange(new[] { "Endpoint", "Midpoint" }.Select(v => "status.snapKind." + v));
        keys.AddRange(Enumerable.Range(1, 9).Select(i => "dlg.style.aciName." + i));
        keys.AddRange(Enumerable.Range(1, 34).Select(i => "shortcut." + i.ToString("00", CultureInfo.InvariantCulture)));
        keys.AddRange(Enum.GetNames<ErrorCode>().Where(n => Ko.ContainsKey("error." + n)).Select(n => "error." + n));
        var bad = keys.Where(k => !Ko.ContainsKey(k) || !En.ContainsKey(k)).ToList();
        Assert.True(bad.Count == 0, string.Join(", ", bad));

        // 화면(label.entityKind)과 CSV(entity.kind)는 같은 용어: 두 언어에서 값이 같다(AC-184).
        foreach (var n in Enum.GetNames<EntityKind>())
        {
            Assert.Equal(Ko["label.entityKind." + n], Ko["entity.kind." + n]);
            Assert.Equal(En["label.entityKind." + n], En["entity.kind." + n]);
        }

        // 단축키 31행은 4칸(범주|동작|키|범위)이고 칸 수가 두 언어에서 같다.
        for (var i = 1; i <= 34; i++)
        {
            var k = "shortcut." + i.ToString("00", CultureInfo.InvariantCulture);
            Assert.Equal(4, Ko[k].Split('|').Length);
            Assert.Equal(4, En[k].Split('|').Length);
        }
    }

    [AvaloniaFact]
    [Trait("AC", "AC-188")]
    [Trait("Plan", "L-U07")]
    [Trait("Category", "I18n")]
    public void S0_AC188_Xaml_DoesNotReferenceTextKeysWithStaticResource()
    {
        var src = Path.Combine(RepoRoot(), "src", "IdpDrawingTool.Desktop");
        var rx = new Regex("\\{StaticResource ([A-Za-z0-9_.]+)\\}");
        var bad = new List<string>();
        foreach (var f in Directory.EnumerateFiles(src, "*.axaml", SearchOption.AllDirectories).Where(p => !p.Contains(Path.DirectorySeparatorChar + "obj" + Path.DirectorySeparatorChar, StringComparison.Ordinal)))
        {
            foreach (Match m in rx.Matches(File.ReadAllText(f)))
            {
                if (Ko.ContainsKey(m.Groups[1].Value))
                {
                    bad.Add(Path.GetFileName(f) + ": " + m.Groups[1].Value);
                }
            }
        }

        Assert.True(bad.Count == 0, string.Join(", ", bad));
    }

    [AvaloniaFact]
    [Trait("AC", "AC-180")]
    [Trait("Plan", "L-U08")]
    [Trait("Category", "I18n")]
    public void S0_AC180_Xaml_ComboBoxItem_MustNotUseDynamicResourceContent()
    {
        var src = Path.Combine(RepoRoot(), "src", "IdpDrawingTool.Desktop");
        var rx = new Regex("<ComboBoxItem\\b[^>]*\\b(?:Content|Header)=\"\\{DynamicResource", RegexOptions.Singleline);
        var bad = Directory.EnumerateFiles(src, "*.axaml", SearchOption.AllDirectories)
            .Where(p => !p.Contains(Path.DirectorySeparatorChar + "obj" + Path.DirectorySeparatorChar, StringComparison.Ordinal))
            .Where(f => rx.IsMatch(File.ReadAllText(f)))
            .Select(Path.GetFileName)
            .ToList();
        Assert.Empty(bad);

        // 시험 자체가 퇴행을 잡는지: 금지 패턴 예시는 걸린다.
        Assert.Matches(rx, "<ComboBoxItem Content=\"{DynamicResource menu.file}\" />");
    }

    [AvaloniaFact]
    [Trait("AC", "AC-188")]
    [Trait("Plan", "L-U10")]
    [Trait("Category", "I18n")]
    public void S0_AC188_NoKeyNameOrBlank_IsReturned_ForAnyKey_InBothLanguages()
    {
        try
        {
            foreach (var lang in new[] { AppLanguage.Ko, AppLanguage.En })
            {
                StringTable.Install(lang);
                var bad = Ko.Keys.Where(k =>
                {
                    var v = Strings.Get(k);
                    return v == k || (string.IsNullOrWhiteSpace(v) && !Ko[k].All(char.IsWhiteSpace));
                }).ToList();
                Assert.True(bad.Count == 0, lang + ": " + string.Join(", ", bad));
            }
        }
        finally
        {
            StringTable.Install(AppLanguage.Ko);
        }
    }

    // ---- L-U18 길이 예산 -------------------------------------------------------------

    private static readonly string[] Toolbar6 =
        ["btn.open", "btn.compare", "btn.compareSettings", "btn.recompare", "btn.prevDiff", "btn.nextDiff", "tool.zoomExtents", "tool.zoomWindow", "tool.background", "btn.exportCsv", "btn.closeCompare"];

    private static readonly string[] Toolbar4 = ["btn.open", "btn.compare", "btn.save", "tool.snap", "tool.measure", "tool.zoomExtents", "tool.background"];

    /// <summary>대화상자·확인 단추(≤12자). 패널 안 긴 단추(`btn.openLogFolder` 등)는 줄바꿈·자동 폭이라 대상이 아니다.</summary>
    private static readonly string[] DialogButtons =
    [
        "btn.cancel", "btn.ok", "btn.close", "btn.details", "btn.continueOpen", "btn.saveAnyway", "btn.dontSave", "btn.keepViewing", "btn.closeAndReopen",
        "btn.discardContinue", "btn.startCompare", "btn.saveThenCompare", "btn.compareWithoutSave", "btn.apply", "btn.browse", "btn.copy", "btn.saveAs",
        "btn.clearFilter", "btn.addMapping", "btn.removeMapping", "btn.showAllLayers", "btn.clearRecent", "btn.clearRecentConfirm", "btn.swapAB",
    ];

    private static readonly string[] TopMenus = ["menu.file", "menu.edit", "menu.view", "menu.compare", "menu.tools", "menu.help"];

    /// <summary>상태 표시줄 안내 칸에 한 줄로 나오는 고정 문구(자리표시자 없는 것 + 명령 안내). 알림 띠·대화상자·툴팁은 길이 제한이 없다.</summary>
    private static IEnumerable<string> StatusGuidanceKeys() =>
        En.Keys.Where(k => (k.StartsWith("prompt.", StringComparison.Ordinal) && !k.StartsWith("prompt.placeholder.", StringComparison.Ordinal) && !k.StartsWith("prompt.tip.", StringComparison.Ordinal)
                && !k.StartsWith("prompt.hint.", StringComparison.Ordinal) && !k.StartsWith("prompt.label.", StringComparison.Ordinal)
                && !k.StartsWith("prompt.warn.", StringComparison.Ordinal))
            || k is "zoom.first" or "zoom.second" or "zoom.tooSmall" or "zoom.cancelledByCommand" or "zoom.busy"
                or "status.ready" or "status.saving" or "status.saved" or "status.zoomLimitIn" or "status.zoomLimitOut" or "status.snapOn" or "status.snapOff"
                or "status.lockedPick" or "status.readOnlyBlocked" or "status.readOnlySaveBlocked" or "status.selectOneText" or "status.wrapFirst"
                or "status.wrapLast" or "status.exported" or "status.corruptedSaveBlocked");

    [AvaloniaFact]
    [Trait("AC", "AC-192")]
    [Trait("Plan", "L-U18")]
    [Trait("Category", "I18n")]
    public void S0_AC192_LengthBudgets_EnglishWithinAbsoluteBudgets_ListsViolations()
    {
        var bad = new List<string>();
        foreach (var k in Toolbar6.Concat(Toolbar4).Concat(DialogButtons).Distinct())
        {
            if (En[k].Length > 12)
            {
                bad.Add("단추 " + k + " " + En[k].Length + "자 > 12: " + En[k]);
            }
        }

        var s6 = Toolbar6.Sum(k => En[k].Length);
        var s4 = Toolbar4.Sum(k => En[k].Length);
        if (s6 > 95)
        {
            bad.Add("S-6 도구 모음 합계 " + s6 + " > 95");
        }

        if (s4 > 80)
        {
            bad.Add("S-4 도구 모음 합계 " + s4 + " > 80");
        }

        foreach (var k in TopMenus.Where(k => StripAccess(En[k]).Length > 10))
        {
            bad.Add("최상위 메뉴 " + k + " > 10: " + En[k]);
        }

        foreach (var k in StatusGuidanceKeys().Where(k => En[k].Length > 44))
        {
            bad.Add("상태 안내 " + k + " " + En[k].Length + "자 > 44: " + En[k]);
        }

        foreach (var k in En.Keys.Where(k => k.EndsWith(".title", StringComparison.Ordinal) || k.EndsWith("Dialog.title", StringComparison.Ordinal)).Where(k => En[k].Length > 32))
        {
            bad.Add("대화상자 제목 " + k + " > 32: " + En[k]);
        }

        output.WriteLine("S-6 합계 " + s6 + "/95, S-4 합계 " + s4 + "/80");
        Assert.True(bad.Count == 0, string.Join("\n", bad));
    }

    // ---- L-U19 액세스 키 -------------------------------------------------------------

    [AvaloniaFact]
    [Trait("AC", "AC-189")]
    [Trait("Plan", "L-U19")]
    [Trait("Category", "I18n")]
    public void S0_AC189_AccessKeys_SameLetterAsKorean_NoDuplicates_NoLanguageKeyL()
    {
        var koLetters = new List<char>();
        var enLetters = new List<char>();
        foreach (var k in TopMenus)
        {
            var ko = Regex.Match(Ko[k], "\\(_([A-Za-z])\\)");
            Assert.True(ko.Success, k);
            var en = Regex.Match(En[k], "^_([A-Za-z])");
            Assert.True(en.Success, k + " " + En[k]);
            Assert.Equal(char.ToUpperInvariant(ko.Groups[1].Value[0]), char.ToUpperInvariant(en.Groups[1].Value[0]));
            Assert.DoesNotContain("(_", En[k], StringComparison.Ordinal); // 한국어 괄호 꼬리는 영어에서 쓰지 않는다
            koLetters.Add(char.ToUpperInvariant(ko.Groups[1].Value[0]));
            enLetters.Add(char.ToUpperInvariant(en.Groups[1].Value[0]));
        }

        Assert.Equal(koLetters.Count, koLetters.Distinct().Count());
        Assert.Equal(enLetters.Count, enLetters.Distinct().Count());
        Assert.DoesNotContain('L', enLetters);

        // 하위 항목: 한국어에 액세스 키가 없으면 영어에도 없다(예외 목록 없음). 그 밖 `_`는 쓰지 않는다.
        var stray = En.Where(kv => kv.Key.StartsWith("menu.", StringComparison.Ordinal) && !TopMenus.Contains(kv.Key) && kv.Value.Contains('_', StringComparison.Ordinal)).Select(kv => kv.Key).ToList();
        Assert.True(stray.Count == 0, string.Join(", ", stray));
    }

    // ---- L-U16 포매터 일치, L-U15 CSV ------------------------------------------------

    private static IEnumerable<IReadOnlyList<PropertyChange>> ChangeSamples()
    {
        foreach (var key in Enum.GetValues<PropertyKey>())
        {
            yield return [new PropertyChange(key, "true", "false")];
            yield return [new PropertyChange(key, "가나다라마바사아자차카타파하가나다라마바사아자차카타파하", "{after} 'x'")];
            yield return [new PropertyChange(key, "1.5", "2", new Core.Geometry.Vector2(1.23456, -2))];
            yield return [new PropertyChange(key, null, null)];
        }

        yield return [];
        yield return [new PropertyChange(PropertyKey.Layer, "A", "B"), new PropertyChange(PropertyKey.Color, "1", "2"), new PropertyChange(PropertyKey.Scale, "1", "3")];
    }

    [AvaloniaFact]
    [Trait("AC", "AC-184")]
    [Trait("AC", "AC-194")]
    [Trait("Plan", "L-U16")]
    [Trait("Category", "I18n")]
    public void S0_AC184_KoreanLocalizedFormatter_EqualsCoreKoreanFormatter_ForEverything()
    {
        StringTable.Install(AppLanguage.Ko);
        var core = new KoreanDiffTextFormatter();
        var loc = LocalizedDiffTextFormatter.Instance;
        Assert.Equal(core.Headers, loc.Headers);
        Assert.All(Enum.GetValues<DiffKind>(), k => Assert.Equal(core.KindName(k), loc.KindName(k)));
        Assert.All(Enum.GetValues<EntityKind>(), k => Assert.Equal(core.EntityName(k), loc.EntityName(k)));
        Assert.Equal(core.Coordinate(1.0000004), loc.Coordinate(1.0000004));
        foreach (var changes in ChangeSamples())
        {
            Assert.Equal(core.Summarize(changes, full: true), loc.Summarize(changes, full: true));
            Assert.Equal(core.Summarize(changes, full: false), loc.Summarize(changes, full: false));
        }
    }

    [AvaloniaFact]
    [Trait("AC", "AC-184")]
    [Trait("AC", "AC-194")]
    [Trait("Plan", "L-U15")]
    [Trait("Category", "I18n")]
    public async Task S6_AC194_Csv_SameStructureBothLanguages_HeadersKindsFollowLanguage_LayerDataUntouched()
    {
        using var h = await CompareReadyAsync();
        var result = h.Vm.Compare!.Result;
        try
        {
            StringTable.Install(AppLanguage.Ko);
            var koBytes = Csv(result, LocalizedDiffTextFormatter.Instance);
            var coreBytes = Csv(result, new KoreanDiffTextFormatter());
            Assert.Equal(coreBytes, koBytes); // 한국어는 기존과 바이트 동일

            StringTable.Install(AppLanguage.En);
            var enBytes = Csv(result, LocalizedDiffTextFormatter.Instance);
            Assert.Equal([0xEF, 0xBB, 0xBF], enBytes.Take(3).ToArray());
            var ko = Rows(koBytes);
            var en = Rows(enBytes);
            Assert.Equal(ko.Count, en.Count);
            Assert.Equal(1 + result.Diffs.Count, en.Count);
            Assert.Equal(
                ["No", "Kind", "Object Type", "Layer", "Handle A", "Handle B", "X", "Y", "Summary"],
                en[0]);
            for (var i = 1; i < en.Count; i++)
            {
                Assert.Equal(ko[i].Count, en[i].Count);
                Assert.Equal(ko[i][0], en[i][0]); // 번호
                Assert.Equal(ko[i][3], en[i][3]); // 레이어 이름: 도면 데이터는 번역하지 않는다
                Assert.Equal(ko[i][4], en[i][4]); // 핸들
                Assert.Equal(ko[i][5], en[i][5]);
                Assert.Equal(ko[i][6], en[i][6]); // 좌표
                Assert.Equal(ko[i][7], en[i][7]);
                Assert.Contains(en[i][1], new[] { En["csv.kind.Deleted"], En["csv.kind.Added"], En["csv.kind.Changed"], En["csv.kind.Unchanged"] });
                Assert.False(HasHangul(en[i][1] + en[i][2]));
            }
        }
        finally
        {
            StringTable.Install(AppLanguage.Ko);
        }
    }

    [AvaloniaFact]
    [Trait("AC", "AC-184")]
    [Trait("Plan", "L-U17")]
    [Trait("Category", "I18n")]
    public async Task S6_AC184_SamePair_ComparedInBothLanguages_HasSameHandlesLocationsCountsAndOrder()
    {
        try
        {
            static string Key(CompareResult r) => string.Join("|", r.Diffs.Select(d =>
                $"{d.No}/{d.Kind}/{d.Type}/{d.HandleA}/{d.HandleB}/{d.Layer}/{d.Location.X:R},{d.Location.Y:R}"))
                + $"#{r.Counts.Added},{r.Counts.Deleted},{r.Counts.Changed},{r.Counts.Unchanged}";

            StringTable.Install(AppLanguage.Ko);
            string ko;
            using (var h = await CompareReadyAsync())
            {
                ko = Key(h.Vm.Compare!.Result);
            }

            StringTable.Install(AppLanguage.En);
            string en;
            using (var h = await CompareReadyAsync())
            {
                en = Key(h.Vm.Compare!.Result);
            }

            Assert.False(string.IsNullOrEmpty(ko));
            Assert.Equal(ko, en); // 판정·개수·정렬은 언어와 무관
        }
        finally
        {
            StringTable.Install(AppLanguage.Ko);
        }
    }

    private static byte[] Csv(CompareResult result, IDiffTextFormatter f)
    {
        using var ms = new MemoryStream();
        DiffCsvWriter.Write(result, ms, f);
        return ms.ToArray();
    }

    private static List<List<string>> Rows(byte[] bytes) =>
        Encoding.UTF8.GetString(bytes).TrimStart('﻿').Split("\r\n", StringSplitOptions.RemoveEmptyEntries)
            .Select(l => l.Split(',').Select(c => c.Trim('"')).ToList()).ToList();

    private static async Task<Harness> CompareReadyAsync()
    {
        var h = Harness.Create();
        var a = h.OpenFake("기준.dwg", Sample.Doc(TwoLines(12)));
        var b = h.OpenFake("대상.dwg", Sample.Doc(TwoLines(15)));
        h.Dialogs.OnCompareSetup = async s =>
        {
            s.FileA = a;
            s.FileB = b;
            await Harness.PumpUntil(() => s.CanCompare);
            return true;
        };
        await h.Vm.RunCompareAsync(false);
        Harness.Pump(6);
        Assert.NotNull(h.Vm.Compare);
        return h;
    }

    private static DrawingModel TwoLines(double endX) => new(
        new DrawingHeader(DwgVersion.AC1032, new DrawingUnits("Decimal", 3, "Degrees"), "0", new Handle(0x10000), "ANSI_949"),
        [new Layer("0", CadColor.FromAci(7), "Continuous", true, false, false, Sample.H(0x10))],
        [Sample.Line(1, 0, 0, 10, 0), Sample.Line(2, 0, 5, endX, 5)], null, null, null);

    // ---- L-H15 S-6 종류 이름 전환 --------------------------------------------------------

    [AvaloniaFact]
    [Trait("AC", "AC-184")]
    [Trait("AC", "AC-186")]
    [Trait("Plan", "L-H15")]
    [Trait("Category", "I18n")]
    public async Task S6_AC184_LanguageSwitch_KindNamesFiltersAndRows_Refresh_SelectionAndFilterKept()
    {
        using var h = await CompareReadyAsync();
        var ws = h.Vm.Compare!;
        Assert.NotEmpty(ws.Rows);
        ws.SelectedRow = ws.Rows[0];
        var selected = ws.SelectedRow;
        ws.SelectedKindFilter = ws.KindFilters.Single(f => Equals(f.Value, DiffKind.Changed));
        var rowCount = ws.Rows.Count;
        var order = ws.Rows.Select(r => r.No).ToList();
        Harness.Pump(4);

        _ = h.Localization.Set(AppLanguage.En);
        Harness.Pump(6);

        Assert.Same(selected, ws.SelectedRow); // 선택 유지
        Assert.Equal(order, ws.Rows.Select(r => r.No)); // 개수·정렬 불변(AC-184)
        Assert.Equal(rowCount, ws.Rows.Count);
        Assert.Equal(En["diff.kind.Changed"], ws.SelectedKindFilter.Label); // 필터 선택 유지 + 새 언어
        Assert.Equal(En["s6.filter.all"], ws.KindFilters[0].Label);
        Assert.Equal(En["diff.kind.Changed"], selected!.KindText);
        Assert.Equal(En["entity.kind." + selected.Diff.Type], selected.ObjectText);
        Assert.Equal(LocalizedDiffTextFormatter.Instance.Summarize(selected.Diff.Changes, false), selected.Summary);

        // 화면에 실제로 그려진 글자: 보이는 행(MultiBinding)과 닫힌 콤보 선택 상자가 새 언어
        var list = h.Find<ListBox>("S6.DiffList");
        var texts = list.GetVisualDescendants().OfType<TextBlock>().Select(t => t.Text).ToList();
        Assert.Contains(En["diff.kind.Changed"], texts);
        Assert.DoesNotContain(Ko["diff.kind.Changed"], texts);
        var combo = h.Find<ComboBox>("S6.Filter.Kind");
        Assert.Contains(combo.GetVisualDescendants().OfType<TextBlock>(), t => t.Text == En["diff.kind.Changed"]);
        Assert.Equal(ws.SelectedKindFilter, combo.SelectedItem);

        _ = h.Localization.Set(AppLanguage.Ko);
        Harness.Pump(6);
        Assert.Equal(Ko["diff.kind.Changed"], ws.SelectedKindFilter.Label);
        Assert.Contains(Ko["diff.kind.Changed"], list.GetVisualDescendants().OfType<TextBlock>().Select(t => t.Text));
        Assert.Same(selected, ws.SelectedRow);
    }

    // ---- L-H21 CSV 화면 경로, 접두어 -----------------------------------------------------

    [AvaloniaFact]
    [Trait("AC", "AC-194")]
    [Trait("Plan", "L-H21")]
    [Trait("Category", "I18n")]
    public async Task S6_AC194_ExportPath_UsesSelectedLanguage_HeaderAndFileNamePrefix()
    {
        using var h = await CompareReadyAsync();
        var path = Path.Combine(h.Root, "차이.csv");
        h.FileDialog.NextCsv = path;

        await h.Vm.ExportDiffCommand.ExecuteAsync(null);
        Assert.StartsWith(Ko["compare.csvPrefix"] + "_기준_대상_", h.FileDialog.LastSuggestedCsv, StringComparison.Ordinal);
        Assert.StartsWith("번호,차이 종류", (await File.ReadAllTextAsync(path)).TrimStart('﻿'), StringComparison.Ordinal);

        _ = h.Localization.Set(AppLanguage.En);
        Harness.Pump(4);
        await h.Vm.ExportDiffCommand.ExecuteAsync(null);
        Assert.Matches("^" + Regex.Escape(En["compare.csvPrefix"]) + "_기준_대상_\\d{8}-\\d{4}\\.csv$", h.FileDialog.LastSuggestedCsv);
        var text = (await File.ReadAllTextAsync(path)).TrimStart('﻿');
        Assert.StartsWith("No,Kind,Object Type,Layer,Handle A,Handle B,X,Y,Summary", text, StringComparison.Ordinal);
        Assert.Equal(En["status.exported"], h.Vm.StatusMessage);
    }

    // ---- L-H07 영어 상태에서 새로 연 모달 -----------------------------------------------

    [AvaloniaFact]
    [Trait("AC", "AC-179")]
    [Trait("AC", "AC-183")]
    [Trait("Plan", "L-H07")]
    [Trait("Category", "I18n")]
    public void S3_AC183_ModalOpenedAfterSwitch_UsesNewLanguage_AndNoLeakBack()
    {
        using var h = Harness.Create();
        try
        {
            var before = ErrorPresenter.Error(ErrorCode.FileNotFound, "도면.dwg");
            Assert.Equal(Ko["error.FileNotFound.title"], before.Title);

            _ = h.Localization.Set(AppLanguage.En);
            var m = ErrorPresenter.Error(ErrorCode.FileNotFound, "도면.dwg");
            Assert.Equal(En["error.FileNotFound.title"], m.Title);
            Assert.Contains(En["error.FileNotFound"], m.Lines);
            Assert.Equal(En["common.logHint"], ErrorPresenter.Error(ErrorCode.Unexpected, null).LogHint);

            var confirm = ErrorPresenter.ConfirmUnsaved("도면.dwg");
            Assert.Equal(En["confirm.unsaved.title"], confirm.Title);
            Assert.Contains(confirm.Lines, l => l.Contains("도면.dwg", StringComparison.Ordinal)); // 파일 이름은 번역하지 않는다
            Assert.All(confirm.Buttons, b => Assert.False(HasHangul(b.Text), b.Text));
            Assert.Contains(En["btn.dontSave"], confirm.Buttons.Select(b => b.Text));
            var save = ErrorPresenter.SaveError(ErrorCode.SaveFailed, "x.dwg", export: true);
            Assert.Equal(En["error.SaveFailed.export.title"], save.Title);

            // 한국어로 돌아가면 새로 연 모달은 다시 한국어(영어가 새지 않는다)
            _ = h.Localization.Set(AppLanguage.Ko);
            Assert.Equal(Ko["error.FileNotFound.title"], ErrorPresenter.Error(ErrorCode.FileNotFound, "도면.dwg").Title);
        }
        finally
        {
            StringTable.Install(AppLanguage.Ko);
        }
    }

    // ---- L-H27 도구 모음 별칭 ---------------------------------------------------------

    [AvaloniaFact]
    [Trait("AC", "AC-192")]
    [Trait("AC", "AC-190")]
    [Trait("Plan", "L-H27")]
    [Trait("Category", "I18n")]
    public async Task S6_AC192_ToolbarAliases_ButtonsShortTooltipsAndNamesUseFullTerms_AutomationIdsUnchanged()
    {
        using var h = await CompareReadyAsync();
        var ids = new[] { "S6.Toolbar.Setup", "S6.Toolbar.Rerun", "S6.Toolbar.PrevDiff", "S6.Toolbar.NextDiff", "S6.Toolbar.Export", "S6.Toolbar.Close" };
        var before = ids.Select(id => h.Find<Button>(id)).ToList();
        _ = h.Localization.Set(AppLanguage.En);
        Harness.Pump(6);
        var expectedText = new[] { "Setup…", "Recompare", "Previous", "Next", "Export CSV…", "Close" };
        var expectedTip = new[] { "tip.toolbar.setup", "tip.toolbar.rerun", "tip.toolbar.prevDiff", "tip.toolbar.nextDiff", "tip.toolbar.export", "tip.toolbar.close" };
        for (var i = 0; i < ids.Length; i++)
        {
            var b = h.Find<Button>(ids[i]);
            Assert.Same(before[i], b);
            Assert.Equal(expectedText[i], b.Content);
            Assert.Equal(En[expectedTip[i]], ToolTip.GetTip(b));
            Assert.Equal(En[expectedTip[i]], Avalonia.Automation.AutomationProperties.GetName(b));
            Assert.NotEqual(b.Content, ToolTip.GetTip(b)); // 단추 글자는 별칭, 툴팁·이름은 정식 용어
        }

        Assert.Equal("Previous Difference (Shift+F8)", En["tip.toolbar.prevDiff"]);
    }

    // ---- L-H10 편집 도구 막대 이름·툴팁 -----------------------------------------------

    [AvaloniaFact]
    [Trait("AC", "AC-190")]
    [Trait("Plan", "L-H10")]
    [Trait("Category", "I18n")]
    public async Task S4_AC190_EditBar_NamesAndTooltips_AreEnglish_AutomationIdsUnchanged()
    {
        using var h = Harness.Create();
        await h.Vm.OpenPathAsync(h.OpenFake("언어.dwg", Sample.Doc(Sample.TwelveKinds())));
        Harness.Pump();
        string[] ids = ["Select", "Move", "Copy", "Line", "Rotate", "Circle", "Arc", "ChangeLayer", "Undo", "Redo"];
        var buttons = ids.ToDictionary(i => i, i => h.FindOrNull<Button>("S4.EditBar." + i));
        Assert.True(buttons.Count(kv => kv.Value is not null) >= 8);
        var koNames = buttons.Where(kv => kv.Value is not null).ToDictionary(kv => kv.Key, kv => Avalonia.Automation.AutomationProperties.GetName(kv.Value!));

        _ = h.Localization.Set(AppLanguage.En);
        Harness.Pump(6);
        foreach (var (id, b) in buttons.Where(kv => kv.Value is not null))
        {
            Assert.Same(b, h.Find<Button>("S4.EditBar." + id));
            var name = Avalonia.Automation.AutomationProperties.GetName(b!);
            Assert.NotEqual(koNames[id], name);
            Assert.False(HasHangul(name ?? string.Empty), id + " " + name);
            Assert.False(HasHangul(ToolTip.GetTip(b!) as string ?? string.Empty), id + " tip " + ToolTip.GetTip(b!));
        }

        Assert.Equal(En["tool.move"], Avalonia.Automation.AutomationProperties.GetName(buttons["Move"]!));
    }
}
