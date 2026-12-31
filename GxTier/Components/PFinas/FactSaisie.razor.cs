using GxOdShared.GxCrudBase;
using GxOdShared.GxGuards;

using GxShared.Finas;
using GxShared.GxDtos;
using GxShared.Helpers;
using GxShared.Others;
using GxShared.Sess;

using GxTie.Components.Uifrags;

using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

using Simple.OData.Client;

namespace GxTie.Components.Pfinas;

public partial class FactSaisie : CompUICrudBase
{
    public FactSaisie(IPendingChangesGuard guard) : base(guard) { }

    [Inject] private IJSRuntime JS { get; set; } = default!;
    [Parameter, EditorRequired] public GxorgaDto curOrga { get; set; } = new();
    [Parameter, EditorRequired] public IODataClient _InODaClient { get; set; } = default!;
    [Parameter] public List<PlngenDto> orgPlns { get; set; } = new();
    [Parameter] public List<TierspDto> Clients { get; set; } = new();
    [Parameter] public int Isess { get; set; }

    private List<PlngenDto> templates = new();
    private PlngenDto? plan;
    private int client;
    private DateTime date = DateTime.Today;
    private bool isLoading = true, saving, saved;
    private string Imessage = "";
    private string Zscdrub = "";

    private ActsaieDto header = new() { Rowguid = Guid.NewGuid() };
    private ActdetDto draftAdt => (_draftAdt as ActdetDto)!;
    private bool AnyOpen => IsLevelBusy(EntityLevel.Adt);

    private string ClientName =>
        Clients.FirstOrDefault(t => t.Id == client) is { } t ? $"{t.Nom} {t.Pnom}" : "";
    private RubvarDto? RubOf(ActdetDto d) => plan?.Rubvars.FirstOrDefault(r => r.Id == d.Irub);
    private RubfmtDto? FmtOf(ActdetDto d) => plan?.Rubvars
        .SelectMany(r => r.Rubfmts)
        .FirstOrDefault(f => f.Id == d.Ifmt);

    protected override async Task OnInitializedAsync()
    {
        try
        {
            templates = orgPlns.Where(p => p.Ptyp == FactMap.PlanType).ToList();
            if (templates.Count == 0)
                templates = (await _InODaClient
                    .For<PlngenDto>("Plngens")
                    .Filter($"Idorg eq {curOrga.Idorg} and Ptyp eq {FactMap.PlanType}")
                    .Expand("Rubvars/Rubfmts")
                    .FindEntriesAsync()).ToList();
        }
        catch (Exception ex) { Imessage = $"Erreur chargement: {ex.Message}"; }
        finally { isLoading = false; }
    }

    private void LoadTemplate(ChangeEventArgs e)
    {
        plan = int.TryParse(e.Value?.ToString(), out var id) ? templates.FirstOrDefault(p => p.Id == id) : null;
        header.Ipln = plan?.Id ?? 0;
        header.Actdets.Clear();
        _rowStates.Clear();
        _editStates.Clear();

        foreach (var rub in plan?.Rubvars.OrderBy(r => r.Iele) ?? Enumerable.Empty<RubvarDto>())
        {
            foreach (var fmt in rub.Rubfmts.OrderBy(f => f.Iele))
            {
                var line = FactMap.NewLine(rub, fmt);
                line.Ipln = header.Ipln;
                line.Prowguid = header.Rowguid;
                FactMap.Compute(line);
                header.Actdets.Add(line);
            }
        }
        saved = false;
        Imessage = "";
    }

    private async Task AddCustom()
    {
        var line = FactMap.NewLine(null, null);
        line.Ipln = header.Ipln;
        line.Prowguid = header.Rowguid;
        FactMap.Compute(line);
        await StartRowAdd<ActdetDto>(EntityLevel.Adt, line, header.Actdets, d => SetDraft(EntityLevel.Adt, d));
    }
    private Task EditLine(ActdetDto d) =>
        StartRowEdit<ActdetDto>(EntityLevel.Adt, d, _edAdtOriginals, dr =>
    {
            FactMap.Hydrate(dr, FmtOf(dr));
            SetDraft(EntityLevel.Adt, dr);
    });
    private async Task DeleteLine(ActdetDto d)
    {
        if (FactMap.Required(RubOf(d))) { Imessage = "Cette ligne est obligatoire."; return; }
        await StartRowDelete(EntityLevel.Adt, d.Rowguid);
    }
    private async Task ConfirmLine()
    {
        var draft = (_draftAct as ActdetDto)!;
        if (draft.Irub is null && string.IsNullOrWhiteSpace(draft.Obsv))
        {
            Imessage = "La désignation de la ligne libre est obligatoire.";
            return;
        }
        Imessage = "";
        if (GetEditState(EntityLevel.Adt).IsAdd) await ConfirmAdd(EntityLevel.Adt, draft, true);
        else await ConfirmEdit(EntityLevel.Adt, draft, true);
    }

    private Task CancelLine(ActdetDto d) => GetEditState(EntityLevel.Adt).IsAdd
        ? CancelAdd(EntityLevel.Adt, d)
        : CancelEdit(EntityLevel.Adt, d);

    private void ConfirmDeleteLine(ActdetDto d)
    {
        RemoveByRowguid(EntityLevel.Adt, d.Rowguid);
        ResetRowState(EntityLevel.Adt, d.Rowguid);
    }

    private RowMode ModeOf(Guid rowguid) => GetRowState(EntityLevel.Adt, rowguid) switch
    {
        RowState.AddPending => RowMode.Adding,
        RowState.EditPending => RowMode.Editing,
        RowState.DeletePending => RowMode.Deleting,
        _ => RowMode.Idle
    };

    // ================= Save / print =================
    private async Task SaveAsync()
    {
        if (client == 0 || header.Actdets.Count == 0) { Imessage = "Choisissez un client et au moins une ligne."; return; }
        if (string.IsNullOrWhiteSpace(Zscdrub)) { Imessage = "Numéro de facture manquant."; return; }

        saving = true;
        try
        {
            header.Idorg = curOrga.Idorg;
            header.Ipln = plan!.Id;
            header.Itie = client;
            header.Isess = Isess;
            header.Scdrub = Zscdrub;
            header.Dtent = date;
            header.Datc = DateTime.UtcNow;

            var n = 0;
            foreach (var d in header.Actdets)
            {
                d.Idorg = curOrga.Idorg;
                d.Ipln = plan.Id;
                d.Iele = ++n;

            }

            FactMap.ComputeHeaderTotals(header);

            await Guard.TrackInsert("Actsaies", header);   // Actdets travel inside
            await Guard.FlushAsync();
            saved = true;
            Imessage = "";
        }
        catch (Exception ex)
        {
            Imessage = $"Enregistrement échoué : {ex.Message}";
        }
        finally { saving = false; }
    }

    private async Task PrintAsync() => await JS.InvokeVoidAsync("print");

    protected override bool TrackOnItsOwn(EntityLevel level, object entity) => level != EntityLevel.Adt;

    protected override void OnLocalCollectionMutated(EntityLevel level, CollectionMutation mutation, object entity)
    {
        if (level != EntityLevel.Adt || mutation == CollectionMutation.Removed || entity is not ActdetDto d) return;
        FactMap.Hydrate(d, FmtOf(d));
        FactMap.Compute(d);
        FactMap.ComputeHeaderTotals(header);
    }

    protected override void SubscribeToGuard() { }
    protected override void ClearAddRow(EntityLevel level, Guid rowguid) { }
    protected override void ClearEditRow(EntityLevel level, Guid rowguid) { }
    protected override Task ReloadAsync() => Task.CompletedTask;
}