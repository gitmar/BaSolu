using BlazorBootstrap;

using global::GxPilo.Components.Uifrags;

using GxOdShared.GxGuards;

using GxShared.GxDtos;
using GxShared.Helpers;
using GxShared.Utilities;
using GxShared.Sess;

namespace GxPilo.Components.PRubs;

public partial class PrubCalc : PrubCrudBase
{
    public PrubCalc(IPendingChangesGuard guard) : base(guard)
    {
        IMyDom = 5;             // calculs
    }

    protected override int IMyGpln => 5;

    private List<Gpvar> LsGties = new();
    //private Modal pForuModal = default!;
    // --- modal management
    private string _fpsrcOriginal ="", _fpsrcEditor = "", _fpsrcEditorInitial = "";
    private Modal _modal = default!;
    private string _title = "Formula";
    private string _editorText = string.Empty;
    private string _originalFormula = string.Empty;
    private bool _canEdit;

    private Func<string, Task>? _onAccept;
    protected override void OnParentData() =>
        LsGties = toChild.LsVars.Where(v => v.Gvars == 5 && v.Itb == 5 && v.Ityp == 1 && v.Elea != 0).ToList();

    protected override void InitRub(RubvarDto rub) => rub.Vgpe = 5;

    private static string RubLabel(PlngenDto plan, int? id) =>
        plan.Rubvars.FirstOrDefault(r => r.Id > 0 && r.Id == id) is { } r ? $"{r.Abg}-{r.Liba}" : "";

    //private Modal _modal = default!;
    //private string _title = "Formule";
    private string _editorInitial = "";
    //private bool _canEdit;
    private Action<string>? _apply;

    private bool IsDraftRow(EntityLevel level, Guid rowguid) =>
        GetRowState(level, rowguid) is RowState.AddPending or RowState.EditPending;

    private Task OpenPlanFormula(PlngenDto plan)
    {
        curPlan = plan;
        var editing = draftPln is not null && draftPln.Rowguid == plan.Rowguid
                      && IsDraftRow(EntityLevel.Plan, plan.Rowguid);
        return ShowAsync(editing ? draftPln!.Fpsrc : plan.Fpsrc, editing,
                         "Formule plan", s => draftPln!.Fpsrc = s);
    }

    private Task OpenFmtFormula(RubfmtDto fmt)
    {
        curFmat = fmt;
        var editing = draftFmt is not null && draftFmt.Rowguid == fmt.Rowguid
                      && IsDraftRow(EntityLevel.Fmt, fmt.Rowguid);
        return ShowAsync(editing ? draftFmt!.Ftsrc : fmt.Ftsrc, editing,
                         "Formule format", s => draftFmt!.Ftsrc = s);
    }

    private Task ShowAsync(string? formula, bool canEdit, string title, Action<string>? apply)
    {
        _originalFormula = formula ?? "";
        _editorText = _editorInitial = FormulaTextConverter.ToEditor(_originalFormula);
        _canEdit = canEdit; _title = title; _apply = apply;
        return _modal.ShowAsync();
    }

    private async Task Accept()
    {
        // unchanged text keeps the exact original string; changed text goes back to canonical
        if (_canEdit && _editorText != _editorInitial)
            _apply?.Invoke(FormulaTextConverter.ToCanonical(_editorText));
        await _modal.HideAsync();
    }

    private Task Dismiss() => _modal.HideAsync();

    ////private async Task OpenFormulaModal(PlngenDto plan)
    ////{
    ////    curPlan = plan;
    ////    _fpsrcOriginal = plan.Fpsrc ?? string.Empty;
    ////    _fpsrcEditor = FormulaTextConverter.ToEditor(_fpsrcOriginal);
    ////    _fpsrcEditorInitial = _fpsrcEditor;
    ////    // Determine whether this row is being edited.
    ////    if (IsRowPending(EntityLevel.Plan, plan.Rowguid))
    ////    {
    ////        await ShowAsync(_fpsrcEditorInitial, true, "Formula");
    ////    } else
    ////    {
    ////        await ShowAsync(_fpsrcEditorInitial, false, "Formula");
    ////    }

    ////    //await _modal.ShowAsync();
    ////}
    ////private void UpdateFormulaBeforeSave()
    ////{
    ////    // No changes: preserve the exact original string.
    ////    if (_fpsrcEditor == _fpsrcEditorInitial)
    ////    {
    ////        draftPln.Fpsrc = _fpsrcOriginal;
    ////        return;
    ////    }

    ////    // Changes detected: convert presentation back to canonical format.
    ////    draftPln.Fpsrc =
    ////        FormulaTextConverter.ToCanonical(_fpsrcEditor);
    ////}
    ////public async Task ShowAsync(
    ////    string? formula,
    ////    bool canEdit,
    ////    string title,
    ////    Func<string, Task>? onAccept = null)
    ////{
    ////    _originalFormula = formula ?? string.Empty;

    ////    _editorText =
    ////        FormulaTextConverter.ToEditor(_originalFormula);

    ////    _canEdit = canEdit;
    ////    _title = title;
    ////    _onAccept = onAccept;

    ////    await _modal.ShowAsync();
    ////}

    ////private async Task Accept()
    ////{
    ////    string result;

    ////    // Preserve the exact original if nothing changed.
    ////    if (_editorText == FormulaTextConverter.ToEditor(_originalFormula))
    ////    {
    ////        result = _originalFormula;
    ////    }
    ////    else
    ////    {
    ////        result = FormulaTextConverter.ToCanonical(_editorText);
    ////    }

    ////    if (_onAccept is not null)
    ////        await _onAccept(result);

    ////    await _modal.HideAsync();
    ////}

    ////private async Task Dismiss()
    ////{
    ////    // No callback: nothing is modified.
    ////    await _modal.HideAsync();
    ////}
    //private Task ShowPlanFormula(PlngenDto plan) { curPlan = plan; return pForuModal.ShowAsync(); }
}
