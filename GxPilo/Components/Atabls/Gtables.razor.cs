using BlazorBootstrap;

using GxOdShared.GxCrudBase;
using GxOdShared.GxGuards;

using GxPilo.Components.Uifrags;

using GxShared.GxDtos;
using GxShared.Helpers;
using GxShared.Others;
using GxShared.Sess;

using Simple.OData.Client;

namespace GxPilo.Components.Atabls;

public partial class Gtables : AdminCrudBase
{
    public Gtables(IPendingChangesGuard guard) : base(guard)
    {
    }

    private bool isAuthenticated = true;
    private bool CanOpenMGrid;
    private bool AllowMultipleEdits => false;
    private bool isFiltre => false;
    private const int IMyDom = 1;          // Otyp
    private int IMyGtbl, IMyBas, IMyGtie;

    private List<Gpfixe> LsFixes = new();
    private List<Gpfixe> LsDoms = new();
    private List<Gpfixe> LsGties = new();
    private GstablDto? curGtb;

    private List<GstablDto> MyDaGtbs => GtbItems;
    private List<GstablDto> MyDaGt2s => Gt2Items;
    private GstablDto draftGtb => (_draftGtb as GstablDto)!;
    private GstablDto draftGt2 => (_draftGt2 as GstablDto)!;

    protected override void OnInitialized()
    {
        try
        {
            if (toChild is null || curOrga is null)
            {
                Imessage = "Données parent manquantes.";
                return;
            }
            isAuthenticated = toChild.isAuthenticated;
            if (!isAuthenticated)
            {
                Imessage = "CONNEXION, Utilisateur non authentifie";
                return;
            }
            LsFixes = toChild.LsFixes;
            LsDoms = LsFixes.Where(f => f.Gvars == 36 && f.Itb == 4 && f.Gp1 == 3 && f.Elea != 0).ToList();
            LsGties = LsFixes.Where(f => f.Gvars == 36 && f.Itb == 6 && f.Elea != 0 && f.Elea != 9).ToList();
            RebuildLists();
        }
        finally
        {
            isLoading = false;
        }
    }

    // The menu owns the "save before leaving?" question: avoid asking twice
    protected override void OnAfterRender(bool firstRender) { }

    // ================= Lists =================
    private void RebuildLists()
    {
        var all = curOrga.Gstabls ?? new();

        GtbItems = all.Where(x => x.Otyp == IMyDom && x.Tenr == 1
                               && (!CanOpenMGrid || (x.Gtyp == IMyGtbl && x.Ktyp == IMyBas)))
                      .ToList();
        curGtb = GtbItems.FirstOrDefault(x => x.Rowguid == curGtb?.Rowguid) ?? GtbItems.FirstOrDefault();

        var tgpe = IMyGtbl == 3 ? IMyGtie : 0;
        Gt2Items = all.Where(x => x.Otyp == IMyDom && x.Tenr == 2 && x.Tgpe == tgpe).ToList();
    }

    private Task OuvreMGrid()
    {
        CanOpenMGrid = IMyGtbl != 0 && IMyBas != 0;
        RebuildLists();
        return Task.CompletedTask;
    }

    private Task OuvreTbGroup()
    {
        RebuildLists();
        return Task.CompletedTask;
    }

    private Task OnGtbRowClick(GridRowEventArgs<GstablDto> args)
    {
        curGtb = args.Item;
        return Task.CompletedTask;
    }

    // ================= Add / edit / delete =================
    private GstablDto NewRow(int tenr, int? pid, int tgpe, int iui) => new()
    {
        Rowguid = Guid.NewGuid(),
        Idorg = curOrga.Idorg,
        Otyp = IMyDom,
        Gtyp = IMyGtbl,
        Ktyp = IMyBas,
        Tgpe = tgpe,
        Tenr = tenr,
        Iui = iui,
        Pid = pid ?? 0,
        Iele = 0,
        Xdpd = 0,
        Ydpd = 0,
        Jacc = 0,
        Jenr = 0,
        Liba = "",
        Abg = "",
        Eta = 1,
        Xadd1 = -1,
        Xedt1 = 0,
        Xdel1 = 0
    };

    private async Task BeginNewRowAsync(EntityLevel level, GstablDto row)
    {
        if (IsLevelBusy(level)) return;
        curOrga.Gstabls ??= new();
        curOrga.Gstabls.Add(row);
        BeginAdd(level, row.Rowguid, DeepClone(row));
        RebuildLists();
        await InvokeAsync(StateHasChanged);
    }

    private Task StartGtbNew() =>
        BeginNewRowAsync(EntityLevel.Gtb, NewRow(1, 0, 0, NextSeq(MyDaGtbs, p => p.Iui)));

    private async Task StartGt2New(GstablDto parent)
    {
        if (parent.Id <= 0)
        {
            Imessage = "Enregistrez d'abord la table.";
            return;
        }
        curGtb = parent;
        var iui = NextSeq(MyDaGt2s.Where(x => x.Pid == parent.Id), p => p.Iui);
        await BeginNewRowAsync(EntityLevel.Gt2, NewRow(2, parent.Id, IMyGtie, iui));
    }

    private Task StartGtbEdit(GstablDto item) => item.Id == 0
        ? Task.CompletedTask
        : StartRowEdit(EntityLevel.Gtb, item, _edGtbOriginals, d => SetDraft(EntityLevel.Gtb, d));

    private async Task StartGt2Edit(GstablDto item)
    {
        if (item.Id == 0)
        {
            Imessage = "Enregistrez d'abord la ligne.";
            return;
        }
        await StartRowEdit(EntityLevel.Gt2, item, _edGt2Originals, d =>
        {
            d.Xedt1 = -1;                       // on the draft, so Cancel stays clean
            if (d.Iele is int iele && iele != 0) d.Iui = iele;
            SetDraft(EntityLevel.Gt2, d);
        });
    }

    private bool GroupValueOk(GstablDto draft)
    {
        if (IMyGtbl != 3 || decimal.TryParse(draft.Aval, out _)) return true;
        Imessage = "Les valeurs de groupe doivent être numériques.";
        return false;
    }

    private async Task PreConfirmAdd(EntityLevel level, GstablDto draft, bool isConfirm)
    {
        if (GroupValueOk(draft)) await ConfirmAdd(level, draft, isConfirm);
    }

    private async Task PreConfirmEdit(EntityLevel level, GstablDto draft, bool isConfirm)
    {
        if (GroupValueOk(draft)) await ConfirmEdit(level, draft, isConfirm);
    }

    // ================= Keep curOrga.Gstabls in step =================
    protected override void OnLocalCollectionMutated(EntityLevel level, CollectionMutation mutation, object entity)
    {
        if (level is not (EntityLevel.Gtb or EntityLevel.Gt2) || entity is not GstablDto row) return;
        SyncList(curOrga.Gstabls, row, mutation);

        // a new list instance makes the grid refresh
        if (level == EntityLevel.Gtb) GtbItems = GtbItems.ToList();
        else Gt2Items = Gt2Items.ToList();
    }

    // ================= Reload (called by the menu after Save / Cancel) =================
    public async Task ReloadFromServerAsync()
    {
        await ReloadAsync();
        StateHasChanged();
    }

    protected override async Task ReloadAsync()
    {
        try
        {
            var fresh = await _InODaClient
                .For<GxorgaDto>("Gxorgas")
                .Key(curOrga.Idorg)
                .Expand(o => o.Gstabls)
                .FindEntryAsync();

            curOrga.Gstabls = fresh.Gstabls;
            _rowStates.Clear();
            _editStates.Clear();
            _rowOpInfoByRow.Clear();
            _rowPendingOpTypeByRow.Clear();
            RebuildLists();
        }
        catch (Exception ex)
        {
            Imessage = $"Relecture impossible : {ex.Message}";
        }
    }
}