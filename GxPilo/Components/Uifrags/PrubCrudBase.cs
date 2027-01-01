using System.Text.RegularExpressions;

using BlazorBootstrap;

using GxOdShared.GxCrudBase;
using GxOdShared.GxGuards;

using GxShared.GxDtos;
using GxShared.Helpers;
using GxShared.Helpers.CrudHelpers;
using GxShared.Others;
using GxShared.Sess;

using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;

namespace GxPilo.Components.Uifrags;

// Plan -> Rubrique -> Format logic shared by PrubSaie and PrubCalc
public abstract class PrubCrudBase : AdminCrudBase
{
    protected PrubCrudBase(IPendingChangesGuard guard) : base(guard) { }

    [CascadingParameter] private Task<AuthenticationState>? AuthState { get; set; }
    [Parameter] public List<PlngenDto> orgPlns { get; set; } = new();
    [Parameter] public List<Gtabl> ensTbls { get; set; } = new();

    protected bool isAuthenticated;
    // ---- what differs between the pages ----
    protected abstract int IMyGpln { get; }               // plan type
    protected abstract void InitRub(RubvarDto rub);
    protected abstract void OnParentData();               // page lists

    protected int IMyDom = 1, IMyGtie = 1, _lgcdu = 3;
    // Vue list uses Gp1 == 4 in Calc, 6 in Vent
    protected virtual int VueGp1 => 4;

    // Vent's plan filter has no Totyp and requires Toatr ==
    protected virtual void RebuildPlans()
    {
        PlanItems = orgPlns.Where(p => p.Ptyp == IMyGpln && p.Todom == IMyDom
                                    && p.Totyp == IMyGtie).ToList();
    }

    //protected virtual void RebuildPlans() =>
    //    PlanItems = orgPlns.Where(p => p.Ptyp == IMyGpln && p.Todom == IMyDom
    //                                && p.Totyp == IMyGtie && p.Tovue == IMyVue).ToList();
    protected bool CanOpenMGrid, yaPgLink;
    protected List<Gpfixe> LsFixes = new(), LsVues = new();
    protected PlngenDto? curPlan;
    protected RubvarDto? curRubr;
    protected RubfmtDto? curFmat;
    protected Modal gForuModal = default!;

    protected PlngenDto draftPln => (_draftPln as PlngenDto)!;
    protected RubvarDto draftRub => (_draftRub as RubvarDto)!;
    protected RubfmtDto draftFmt => (_draftFmt as RubfmtDto)!;

    protected bool AnyOpen => IsLevelBusy(EntityLevel.Plan) || IsLevelBusy(EntityLevel.Rub)
                              || IsLevelBusy(EntityLevel.Fmt);

    protected void SeReConnecter() => _navManager.NavigateTo("authentication/login", forceLoad: true);

    // ================= Lookups =================
    protected IEnumerable<Gpfixe> Etats => LsFixes.Where(f => f.Gvars == 32 && f.Itb == 1 && f.Elea != 0);
    protected IEnumerable<Gpfixe> Types => LsFixes.Where(f => f.Gvars == 32 && f.Itb == 2 && f.Elea != 0);
    protected string? EtatLabel(int? v) => Etats.FirstOrDefault(f => f.Elea == v)?.Liba;
    protected string? TypeLabel(int? v) => Types.FirstOrDefault(f => f.Elea == v)?.Liba;
    protected IEnumerable<PlngenDto> PlansOfType(int ptyp) => orgPlns.Where(p => p.Ptyp == ptyp);
    protected string PlanLabel(int? id) =>
        orgPlns.FirstOrDefault(p => p.Id > 0 && p.Id == id) is { } p ? $"{p.Abg}-{p.Liba}" : "";

    // ---- Echeancier
    // pages with no G.Tiers filter (RubEchs, and Vent if you want) turn this off
    protected virtual bool UsesGtie => true;

    protected virtual Task OuvreMGrid()
    {
        CanOpenMGrid = (!UsesGtie || IMyGtie != 0) && IMyDom != 0;
        if (CanOpenMGrid) RebuildPlans();
        return Task.CompletedTask;
    }

    // deletion rules: null means allowed
    protected virtual Task<string?> DeleteRefusalAsync(EntityLevel level, object entity) =>
        Task.FromResult<string?>(null);

    protected async Task StartDelete(EntityLevel level, object entity)
    {
        if (await DeleteRefusalAsync(level, entity) is { } msg) { Imessage = msg; return; }
        await StartRowDelete(level, MLEntityKeyHelper.GetRowguidAsGuid(entity));
    }
    // ================= Lifecycle and lists =================
    protected override async Task OnInitializedAsync()
    {
        isLoading = true;
        try
        {
            var user = AuthState is null ? null : (await AuthState).User;
            isAuthenticated = user?.Identity?.IsAuthenticated == true;
            if (!isAuthenticated) { Imessage = "CONNEXION, Utilisateur non authentifie"; return; }
            if (toChild is null || curOrga is null) { Imessage = "Données parent manquantes."; return; }

            LsFixes = toChild.LsFixes;
            LsVues = LsFixes.Where(f => f.Gvars == 36 && f.Itb == 4 && f.Gp1 == VueGp1 && f.Elea != 0).ToList();
            var len = toChild.LsVars.FirstOrDefault(v => v.Idhie == 0 && v.Gvars == 21 && v.Itb == 1 && v.Elea == 1);
            if (len is not null) _lgcdu = len.Ivala;
            OnParentData();
            await OuvreMGrid();
        }
        catch (Exception ex)
        {
            Imessage = $"Erreur chargement: {ex.Message}";
        }
        finally
        {
            isLoading = false;
        }
    }

    //protected void RebuildPlans() =>
    //    PlanItems = orgPlns.Where(p => p.Ptyp == IMyGpln && p.Todom == IMyDom
    //                            && p.Totyp == IMyGtie && p.Tovue == IMyVue).ToList();

    //protected Task OuvreMGrid()
    //{
    //    CanOpenMGrid = IMyGtie != 0 && IMyDom != 0 && IMyVue != 0;
    //    if (CanOpenMGrid) RebuildPlans();
    //    return Task.CompletedTask;
    //}

    protected PlngenDto? ParentOf(RubvarDto r) =>
        orgPlns.FirstOrDefault(p => p.Rubvars.Any(x => x.Rowguid == r.Rowguid))
        ?? orgPlns.FirstOrDefault(p => p.Rowguid == r.Prowguid);

    protected RubvarDto? ParentOf(RubfmtDto f)
    {
        var rubs = orgPlns.SelectMany(p => p.Rubvars).ToList();
        return rubs.FirstOrDefault(r => r.Rubfmts.Any(x => x.Rowguid == f.Rowguid))
               ?? rubs.FirstOrDefault(r => r.Rowguid == f.Prowguid);
    }

    // The base lists must hold the row we act on
    protected void Focus(RubvarDto r)
    {
        curPlan = ParentOf(r) ?? curPlan;
        curRubr = r;
        RubItems = curPlan?.Rubvars.ToList() ?? new();
    }

    protected void Focus(RubfmtDto f)
    {
        curRubr = ParentOf(f) ?? curRubr;
        curFmat = f;
        FmtItems = curRubr?.Rubfmts.ToList() ?? new();
    }

    protected Task On(RubvarDto r, Func<Task> action) { Focus(r); return action(); }
    protected Task On(RubfmtDto f, Func<Task> action) { Focus(f); return action(); }

    protected Task OnPlnRowClick(GridRowEventArgs<PlngenDto> a) { curPlan = a.Item; return Task.CompletedTask; }
    protected Task OnRubRowClick(GridRowEventArgs<RubvarDto> a) { curRubr = a.Item; return Task.CompletedTask; }
    protected Task OnFmtRowClick(GridRowEventArgs<RubfmtDto> a) { curFmat = a.Item; return Task.CompletedTask; }

    // ================= Add =================
    private async Task BeginNewAsync(EntityLevel level, Guid rowguid, object draft)
    {
        BeginAdd(level, rowguid, draft);
        BumpRenderKey(level);
        await InvokeAsync(StateHasChanged);
    }

    protected async Task StartPlnNew()
    {
        if (IsLevelBusy(EntityLevel.Plan)) return;
        var row = new PlngenDto
        {
            Rowguid = Guid.NewGuid(),
            Idorg = curOrga.Idorg,
            Iui = NextSeq(PlanItems, p => p.Iui),
            Ptyp = IMyGpln,
            Todom = IMyDom,
            Totyp = IMyGtie,
            Toatr = 0,
            Liba = "",
            Abg = "",
            Fpsrc = "",
            Fpexe = "",
            Fpisrc = 0,
            Styp = 0,
            Eta = 1,
            Xadd1 = -1,
            Xedt1 = 0
        };
        orgPlns.Add(row);
        RebuildPlans();
        curPlan = row;
        await BeginNewAsync(EntityLevel.Plan, row.Rowguid, DeepClone(row));
    }

    protected async Task StartRubNew(PlngenDto plan)
    {
        if (IsLevelBusy(EntityLevel.Rub)) return;
        if (IsRowPending(EntityLevel.Plan, plan.Rowguid)) { Imessage = "Validez d'abord le plan."; return; }
        var row = new RubvarDto
        {
            Rowguid = Guid.NewGuid(),
            Prowguid = plan.Rowguid,
            Idorg = plan.Idorg,
            Ipln = plan.Id,
            Scdrub = "",
            Iui = NextSeq(plan.Rubvars, r => r.Iui),
            Torub = 0,
            Utyp = 2,
            Ustyp = 0,
            Dtperi = 0,
            Liba = "",
            Abg = "",
            Frsrc = "",
            Frexe = "",
            Frisrc = 0,
            Ecmount = 0,
            Ecannu = 0,
            Nbech = 0,
            Ddval = 0,
            Dfval = 0,
            Eaut = 0,
            Atyp = 3,
            Eint = 0,
            Eta = 1,
            Xadd1 = -1,
            Xedt1 = 0
        };
        InitRub(row);
        plan.Rubvars.Add(row);
        Focus(row);
        await BeginNewAsync(EntityLevel.Rub, row.Rowguid, DeepClone(row));
    }

    protected async Task StartFmtNew(RubvarDto rub)
    {
        if (IsLevelBusy(EntityLevel.Fmt)) return;
        if (IsRowPending(EntityLevel.Rub, rub.Rowguid)) { Imessage = "Validez d'abord la rubrique."; return; }
        var seq = NextSeq(rub.Rubfmts, f => f.Iui);
        var row = new RubfmtDto
        {
            Rowguid = Guid.NewGuid(),
            Prowguid = rub.Rowguid,
            Irub = rub.Id,
            Vgpe = rub.Vgpe,
            Iui = seq,
            Idzon = seq,
            Zcdrub = seq.ToString(),
            Ftsrc = "",
            Liba = "",
            Abg = "",
            Tperi = 1,
            Col = 1,
            Lne = 1,
            Ztyp = 4,
            Eint = 0,
            Eta = 1,
            Xadd1 = -1,
            Xedt1 = 0
        };
        rub.Rubfmts.Add(row);
        Focus(row);
        await BeginNewAsync(EntityLevel.Fmt, row.Rowguid, DeepClone(row));
    }

    // ================= Edit =================
    protected Task StartPlnEdit(PlngenDto item) => item.Id == 0
        ? Task.CompletedTask
        : StartRowEdit(EntityLevel.Plan, item, _edPlnOriginals, d => SetDraft(EntityLevel.Plan, d));

    protected async Task StartRubEdit(RubvarDto item)
    {
        if (item.Id == 0) { Imessage = "Enregistrez d'abord la rubrique."; return; }
        await StartRowEdit(EntityLevel.Rub, item, _edRubOriginals, d =>
        {
            d.Xedt1 = -1;                              // on the draft, so Cancel stays clean
            if (d.Iele is int n && n != 0) d.Iui = n;
            SetDraft(EntityLevel.Rub, d);
        });
    }

    protected async Task StartFmtEdit(RubfmtDto item)
    {
        if (item.Id == 0) { Imessage = "Enregistrez d'abord le format."; return; }
        await StartRowEdit(EntityLevel.Fmt, item, _edFmtOriginals, d =>
        {
            d.Xedt1 = -1;
            if (d.Iele is int n && n != 0) d.Iui = n;
            SetDraft(EntityLevel.Fmt, d);
        });
    }

    // ================= Rules =================
    protected override bool CanConfirm(EntityLevel level, object draft) =>
        level != EntityLevel.Rub || CheckCode(ParentOf((RubvarDto)draft), (RubvarDto)draft);

    protected bool CheckCode(PlngenDto? plan, RubvarDto rub)
    {
        var code = rub.Scdrub?.Trim() ?? "";
        Jmessage =
            code.Length == 0 ? "Le code est requis."
            : code.Length != _lgcdu ? $"Le code doit contenir exactement {_lgcdu} chiffres."
            : !Regex.IsMatch(code, "^[0-9]+$") ? "Le code ne doit contenir que des chiffres."
            : plan?.Rubvars.Any(r => r.Rowguid != rub.Rowguid && r.Scdrub == code) == true
                ? "Ce code rubrique existe déjà."
            : "";
        return Jmessage.Length == 0;
    }

    // ================= Parent keys =================
    // Parent not saved yet: the child travels inside the parent's payload
    protected override bool TrackOnItsOwn(EntityLevel level, object entity) => entity switch
    {
        RubvarDto r => ParentOf(r) is not { Id: 0 },
        RubfmtDto f => ParentOf(f) is not { Id: 0 },
        _ => true
    };

    protected override Task OnBundledWithParentAsync(EntityLevel level, object entity, bool isNew)
    {
        Guard.NotifyChanged();
        return Task.CompletedTask;
    }

    protected override void OnLocalCollectionMutated(EntityLevel level, CollectionMutation mutation, object entity)
    {
        switch (level)
        {
            case EntityLevel.Plan when entity is PlngenDto plan:
                if (mutation == CollectionMutation.Replaced
                    && orgPlns.FirstOrDefault(x => x.Rowguid == plan.Rowguid) is { } oldPlan)
                {
                    plan.Rubvars = oldPlan.Rubvars;       // keep the live children
                    plan.Rubhies = oldPlan.Rubhies;
                }
                SyncList(orgPlns, plan, mutation);
                if (curPlan?.Rowguid == plan.Rowguid) curPlan = plan;
                RebuildPlans();
                break;

            case EntityLevel.Rub when entity is RubvarDto rub && (ParentOf(rub) ?? curPlan) is { } owner:
                if (mutation == CollectionMutation.Replaced
                    && owner.Rubvars.FirstOrDefault(x => x.Rowguid == rub.Rowguid) is { } oldRub)
                    rub.Rubfmts = oldRub.Rubfmts;
                SyncList(owner.Rubvars, rub, mutation);
                if (curRubr?.Rowguid == rub.Rowguid) curRubr = rub;
                break;

            case EntityLevel.Fmt when entity is RubfmtDto fmt && (ParentOf(fmt) ?? curRubr) is { } parent:
                SyncList(parent.Rubfmts, fmt, mutation);
                break;
        }
    }

    // ================= Reload (also called by the menu) =================
    public async Task ReloadFromServerAsync()
    {
        await ReloadAsync();
        StateHasChanged();
    }

    protected override async Task ReloadAsync()
    {
        try
        {
            var fresh = (await _InODaClient
                .For<PlngenDto>("Plngens")
                .Filter($"Idorg eq {curOrga.Idorg}")
                .Expand("Rubvars/Rubfmts", "Rubhies/Rubpsts")   // orgPlns is shared
                .FindEntriesAsync()).ToList();

            orgPlns.Clear();
            orgPlns.AddRange(fresh);
            _rowStates.Clear();
            _editStates.Clear();
            _rowOpInfoByRow.Clear();
            _rowPendingOpTypeByRow.Clear();
            curPlan = null;
            curRubr = null;
            RebuildPlans();
            BumpRenderKey(EntityLevel.Plan);
        }
        catch (Exception ex)
        {
            Imessage = $"Relecture impossible : {ex.Message}";
        }
    }

    protected Task ShowFmtFormula(RubfmtDto fmt) 
    { 
        curFmat = fmt; 
        return gForuModal.ShowAsync(); 
    }
}
