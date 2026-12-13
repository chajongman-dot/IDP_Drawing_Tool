namespace IdpDrawingTool.Desktop.Tests;

/// <summary>실제 영어 후보: ui-guide 11.7 C 대표 문구 + 한국어가 가장 긴 메뉴·단추·상태·툴팁·오류 문구를 11.7 번역 규칙(Title Case·문장형·용어 대응표)으로 옮긴 SP-12용 임시 번역. 정식 번역이 아니다.</summary>
internal static class RealEn
{
    public static readonly Dictionary<string, string> Map = new()
    {
        // ui-guide 11.7 C 표
        ["menu.file"] = "_File", ["menu.edit"] = "_Edit", ["menu.view"] = "_View", ["menu.compare"] = "_Compare", ["menu.tools"] = "_Tools", ["menu.help"] = "_Help",
        ["btn.open"] = "Open", ["btn.ok"] = "OK", ["btn.cancel"] = "Cancel", ["btn.saveAs"] = "Save As…", ["btn.dontSave"] = "Don't Save", ["btn.exportCsv"] = "Export to CSV…",
        ["tool.zoomWindow"] = "Zoom Window", ["tool.zoomExtents"] = "Zoom Extents", ["tool.changeLayer"] = "Change Layer", ["tool.snap"] = "Snap",
        ["diff.kind.Deleted"] = "− Removed", ["diff.kind.Added"] = "+ Added", ["diff.kind.Changed"] = "~ Changed", ["diff.kind.Unchanged"] = "= Unchanged",
        ["label.tolerance"] = "Coordinate tolerance", ["status.ready"] = "Ready", ["status.saving"] = "Saving…", ["status.snapOn"] = "Snap on (endpoint, midpoint)",
        ["status.zoomLimitIn"] = "Cannot zoom in any further.", ["prompt.idle"] = "Select objects", ["prompt.measureDistance1"] = "Distance · Specify the first point",
        ["tip.editbar.needSelection"] = "Select objects first.", ["notice.fontFallback"] = "Fonts substituted with the default font: {n}",
        ["notice.skippedEntities"] = "Objects not displayed ({n}): {kinds}", ["notice.nonDwgDrop"] = "Only DWG files can be opened.",
        ["notice.readOnly.generic"] = "This drawing is read-only, so it cannot be edited or saved. You can still view and compare it.",
        ["error.FileNotFound"] = "File not found. It may have been moved or deleted.", ["error.CorruptFile"] = "Cannot open this file. It may be damaged or may not be a DWG file.",
        ["error.SaveFailed"] = "Could not save. The original file was not changed. Check the disk space and folder permissions, then save again or use Save As.",
        ["app.name"] = "Drawing Tool",
        // 한국어가 가장 긴 문구(SP-12 임시 번역)
        ["menu.file.saveAs"] = "Save As…", ["menu.view.fontReport"] = "Font Substitution…", ["menu.view.background"] = "Toggle Background", ["menu.tools.snap"] = "Toggle Snap",
        ["btn.moveSelectionToLayer"] = "Move Selection to This Layer", ["btn.clearRecentList"] = "Clear Recent Files", ["btn.addSelectedMapping"] = "Add Selected Font Mapping…", ["btn.setCurrentLayer"] = "Set as Current Layer",
        ["tool.editText"] = "Edit Text", ["tool.background"] = "Background", ["label.geometryOnly"] = "Compare geometry only (ignore color and linetype differences)",
        ["label.paperSpaceIgnored"] = "ⓘ Layouts are not compared", ["status.readOnlySaveBlocked"] = "This drawing is read-only, so it cannot be saved. Click Read-only in the status bar to see why.",
        ["status.styleChanged.both"] = "Changed color and linetype of {n} objects. Linetypes are shown as solid in this app. Check them in ZWCAD.",
        ["tip.readOnly"] = "Not available for read-only drawings. Click Read-only in the status bar to see why.", ["tip.handle.pending"] = "This object has not been saved yet and has no handle. Saving assigns one.",
        ["dlg.style.linetypeNote"] = "This app shows linetypes as solid. Changed linetypes are saved to the file and can be checked in ZWCAD.",
        ["s8.fontNote"] = "ⓘ Substitute fonts are chosen from fonts installed on this PC and fonts included in the app. New mappings apply when you reopen the drawing.",
        ["prompt.rotateAngle"] = "Rotate · Enter the rotation angle or specify the start direction (degrees, counterclockwise is +)",
        ["notice.readOnly.HandleSeedInvalid"] = "This file has invalid handle management data, so it cannot be edited or saved. You can still view and compare it.",
        ["error.FileLocked.save"] = "Another program is using the file, so it cannot be saved. The original was not changed. Save with a different name, or close that program and save again.",
        ["s6.options"] = "Tolerance {tol} · Excluded layers {n} · Geometry only {geo}",
        // 메뉴·도구 모음·상태 표시줄·S-6 고정 문구(용어 대응표 11.7 B 기준, SP-12 임시 번역)
        ["btn.closeCompare"] = "Close Comparison", ["btn.compare"] = "Compare", ["btn.compareSettings"] = "Compare Setup…", ["btn.nextDiff"] = "Next Difference", ["btn.prevDiff"] = "Previous Difference",
        ["btn.recompare"] = "Compare Again", ["btn.save"] = "Save", ["tool.measure"] = "Measure", ["badge.readOnly"] = "Read-only", ["badge.saveBlocked"] = "Save blocked", ["status.displayLimits"] = "ⓘ Display limits",
        ["s6.show"] = "Show:", ["s6.toggle.Deleted"] = "− Removed {n}", ["s6.toggle.Added"] = "+ Added {n}", ["s6.toggle.Changed"] = "~ Changed {n}", ["s6.toggle.Unchanged"] = "= Unchanged {n}",
        ["s6.tab.layers"] = "Layer Differences {n}", ["s6.tab.entities"] = "Object Differences {n}", ["status.scale"] = "Scale {value}", ["status.selectionCount"] = "Selected: {n}",
        ["s6.position"] = "Difference {i} of {n}", ["s6.elapsed"] = "Comparison time: {sec} s",
        ["menu.view.zoomExtents"] = "Zoom Extents", ["menu.view.zoomWindow"] = "Zoom Window", ["menu.view.zoomIn"] = "Zoom In", ["menu.view.zoomOut"] = "Zoom Out", ["menu.view.layerPanel"] = "Layers Panel",
        ["menu.view.propertyPanel"] = "Properties Panel", ["menu.tools.measure"] = "Measure", ["menu.help.help"] = "Help", ["menu.help.displayLimits"] = "Display Limits", ["menu.file.open"] = "Open…",
        ["menu.file.recent"] = "Recent Files", ["menu.file.save"] = "Save", ["menu.file.close"] = "Close Drawing", ["menu.file.exit"] = "Exit", ["menu.file.settings"] = "Settings…",
        ["menu.edit.undo"] = "Undo", ["menu.edit.redo"] = "Redo", ["menu.edit.selectAll"] = "Select All", ["menu.edit.delete"] = "Delete", ["menu.edit.move"] = "Move", ["menu.edit.copy"] = "Copy",
        ["menu.edit.line"] = "Line", ["menu.edit.changeLayer"] = "Change Layer", ["menu.compare.setup"] = "Compare Setup…", ["menu.compare.rerun"] = "Compare Again", ["menu.compare.next"] = "Next Difference",
        ["menu.compare.prev"] = "Previous Difference", ["menu.compare.export"] = "Export to CSV…", ["menu.compare.close"] = "Close Comparison", ["menu.help.shortcuts"] = "Keyboard Shortcuts", ["menu.help.about"] = "About",
        ["menu.edit.rotate"] = "Rotate", ["menu.edit.circle"] = "Circle", ["menu.edit.arc"] = "Arc", ["menu.edit.style"] = "Color & Linetype…",
        ["tool.measure.angle"] = "Angle", ["tool.measure.area"] = "Area", ["tool.measure.byLines"] = "By Two Lines", ["tool.measure.distance"] = "Distance",
    };

    /// <summary>도구 모음 폭을 맞추려는 단축안(용어 대응표에 별칭 등록이 필요한 것들): S-6 도구 모음이 1024 폭에 들어가는지 확인용.</summary>
    public static readonly Dictionary<string, string> Short = new()
    {
        ["btn.prevDiff"] = "Previous", ["btn.nextDiff"] = "Next", ["btn.recompare"] = "Recompare", ["btn.compareSettings"] = "Setup…", ["btn.exportCsv"] = "Export CSV…",
        ["btn.closeCompare"] = "Close", ["tool.zoomExtents"] = "Extents", ["tool.zoomWindow"] = "Zoom Area", ["tool.background"] = "Background",
        ["s6.toggle.Unchanged"] = "= Same {n}", ["diff.kind.Unchanged"] = "= Same",
    };
}
