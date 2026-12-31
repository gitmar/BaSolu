using BlazorBootstrap;

using GxOdShared.GxGuards;

using GxPilo.Components.Uifrags;

using GxShared.GxDtos;
using GxShared.Helpers;
using GxShared.Sess;

using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;

namespace GxPilo.Components.PRubs;

public partial class PrubGpe : AdminCrudBase
{
    public PrubGpe(IPendingChangesGuard guard) : base(guard) { }

    [CascadingParameter] private Task<AuthenticationState>? AuthState { get; set; }
    [Parameter] public PlngenDto curPlan { get; set; } = new();

    private bool isAuthenticated;
    private List<Gpfixe> LsFixes = new();
    private List<GstablDto> orgTbls = new();
    private GstablDto? draftGtb, draftGt2, curGtb;
    private readonly Dictionary<Guid, GstablDto> _edGtbOriginals = new(), _edGt2Originals = new();
    private int IMyGtbl = 0, IMyBas = 0;     // as before: never set by the UI

    // ---- lookups ----
    private IEnumerable<Gpfixe> Etats => LsFixes.Where(f => f.Gvars == 32 && f.Itb == 1 && f.Elea != 0);
    private IEnumerable<Gpfixe> Periodes => LsFixes.Where(f => f.Gvars == 41 && f.Itb == 5 && f.Elea != 0);
    private string? EtatLabel(int? v) => Etats.FirstOrDefault(f => f.Elea == v)?.Liba;
    private string? PeriodeLabel(int? v) => Periodes.FirstOrDefault(f => f.Elea == v)?.Liba;
    private string? RubLabel(string? code) => curPlan.Rubvars.FirstOrDefault(r => r.Scdrub == code)?.Liba;

    // ---- data ----
    private List<GstablDto> GtbItems =>
        orgTbls.Where(x => x.Otyp == 7 && x.Tenr == 1 && x.Pid == curPlan.Id).ToList();
    private List<GstablDto> Gt2Of(GstablDto p) =>
        orgTbls.Where(x => x.Otyp == 7 && x.Tenr == 2 && x.Pid == p.Id).ToList();
    private bool AnyOpen => IsLevelBusy(EntityLevel.Gtb) || IsLevelBusy(EntityLevel.Gt2);

    protected override async Task OnInitializedAsync()
    {
        try
        {
            var user = AuthState is null ? null : (await AuthState).User;
            isAuthenticated = user?.Identity?.IsAuthenticated == true;
            if (!isAuthenticated) { Imessage = "CONNEXION, Utilisateur non authentifie"; return; }
            if (toChild is null || curOrga is null) { Imessage = "Données parent manquantes."; return; }

            LsFixes = toChild.LsFixes;
            orgTbls = (await _InODaClient.For<GstablDto>("Gstabls")
                .Filter(f => f.Idorg == curOrga.Idorg && f.Otyp == 7)
                .FindEntriesAsync()).ToList();
        }
        catch (Exception ex) { Imessage = $"Erreur chargement: {ex.Message}"; }
        finally { isLoading = false; }
    }

    protected override string GetEntitySetName(EntityLevel level) => level switch
    {
        EntityLevel.Gtb or EntityLevel.Gt2 => "Gstabls",
        _ => base.GetEntitySetName(level)
    };

    // ---- add ----
    private Task OnGtbRowClick(GridRowEventArgs<GstablDto> a) { curGtb = a.Item; return Task.CompletedTask; }

    private async Task StartGtbNew()
    {
        if (IsLevelBusy(EntityLevel.Gtb)) return;
        if (curPlan.Id <= 0) { Imessage = "Enregistrez d'abord le plan."; return; }
        var row = NewTbl(1, curPlan.Id, GtbItems);
        draftGtb = DeepClone(row);
        SetRowState(EntityLevel.Gtb, row.Rowguid, RowState.AddPending);
        BeginAdd(EntityLevel.Gtb, row.Rowguid, draftGtb);
        await InvokeAsync(StateHasChanged);
    }

    private async Task StartGt2New(GstablDto parent)
    {
        if (IsLevelBusy(EntityLevel.Gt2)) return;
        if (parent.Id <= 0) { Imessage = "Enregistrez d'abord la table."; return; }
        curGtb = parent;
        var row = NewTbl(2, parent.Id, Gt2Of(parent));
        draftGt2 = DeepClone(row);
        SetRowState(EntityLevel.Gt2, row.Rowguid, RowState.AddPending);
        BeginAdd(EntityLevel.Gt2, row.Rowguid, draftGt2);
        await InvokeAsync(StateHasChanged);
    }

    private GstablDto NewTbl(int tenr, int pid, IEnumerable<GstablDto> siblings)
    {
        var row = new GstablDto
        {
            Rowguid = Guid.NewGuid(),
            Idorg = curOrga.Idorg,
            Otyp = 7,
            Pid = pid,
            Gtyp = IMyGtbl,
            Ktyp = IMyBas,
            Tenr = tenr,
            Tcol = tenr == 1 ? 5 : 0,                 // 5 = monthly period, Gtb only
            Iui = NextSeq(siblings, p => p.Iui),
            Liba = "",
            Abg = "",
            Eta = 1,
            Xadd1 = -1
        };
        orgTbls.Add(row);
        return row;
    }

    // ---- edit / delete ----
    private Task StartEdit(EntityLevel level, GstablDto item) =>
    item.Id == 0
        ? Task.CompletedTask
        : StartRowEdit(level, item,
            level == EntityLevel.Gtb ? _edGtbOriginals : _edGt2Originals,
            d =>
            {
                d.Xedt1 = -1;
                if (d.Iele is int n && n != 0) d.Iui = n;
                if (level == EntityLevel.Gtb) draftGtb = d; else draftGt2 = d;
            });
    //private void StartEdit(EntityLevel level, GstablDto item)
    //{
    //    if (item.Id == 0) { Imessage = "Enregistrez d'abord la ligne."; return; }
    //    if (IsLevelBusy(level)) return;
    //    var d = DeepClone(item);                      // edit the draft, never the row
    //    d.Xedt1 = -1;
    //    if (d.Iele is int n && n != 0) d.Iui = n;
    //    if (level == EntityLevel.Gtb) { _edGtbOriginals[item.Rowguid] = DeepClone(item); draftGtb = d; }
    //    else { _edGt2Originals[item.Rowguid] = DeepClone(item); draftGt2 = d; }
    //    SetRowState(level, item.Rowguid, RowState.EditPending);
    //    BeginEdit(level, item.Rowguid, d);
    //    _rowPendingOpTypeByRow[item.Rowguid] = PendingOpType.Update;
    //}

    private async Task StartDelete(EntityLevel level, GstablDto item)
    {
        string? refus = level == EntityLevel.Gtb && Gt2Of(item).Any() ? "REFUS, contient des sous-elements"
                      : item.Eaut == 9 ? "REFUS, element protege"
                      : null;
        if (refus is not null) { Imessage = refus; return; }
        await StartRowDelete(level, item.Rowguid);
    }

    // ---- hooks ----
    protected override void OnEntitySaved(EntityLevel level, object entity)
    {
        if (entity is not GstablDto src) return;
        var target = orgTbls.FirstOrDefault(x => x.Rowguid == src.Rowguid);
        if (target is null) return;
        if (level == EntityLevel.Gtb) CommitGtbDraft(target, src);
        else if (level == EntityLevel.Gt2) CommitGt2Draft(target, src);
    }

    protected override void ClearAddRow(EntityLevel level, Guid rowguid)
    {
        if (level == EntityLevel.Gtb) draftGtb = null;
        else if (level == EntityLevel.Gt2) draftGt2 = null;
    }

    protected override void ClearEditRow(EntityLevel level, Guid rowguid)
    {
        if (level == EntityLevel.Gtb) { _edGtbOriginals.Remove(rowguid); draftGtb = null; }
        else if (level == EntityLevel.Gt2) { _edGt2Originals.Remove(rowguid); draftGt2 = null; }
    }

    protected override void OnLocalCollectionMutated(EntityLevel level, CollectionMutation m, object entity)
    {
        if (entity is GstablDto g && level is EntityLevel.Gtb or EntityLevel.Gt2)
            SyncList(orgTbls, g, m);
    }

    protected override Task ReloadAsync() => OnInitializedAsync();
}