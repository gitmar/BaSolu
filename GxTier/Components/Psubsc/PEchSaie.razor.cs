using GxOdShared.Echeancier;
using GxOdShared.GxGuards;

using GxShared.GxDtos;
using Microsoft.AspNetCore.Components;   // [Inject]

using Simple.OData.Client;               // IODataClient

using GxTie.Components.Uifrags;

namespace GxTie.Components.Psubsc;

public partial class PEchSaie : SaieCrudBase
{
    public PEchSaie(IPendingChangesGuard guard) : base(guard) { }

    [Inject] private IODataClient _InODaClient { get; set; } = default!;
    [Parameter] public GxorgaDto curOrga { get; set; } = default!;   // skip if CompUICrudBase already has it

    protected override int Idorg => curOrga.Idorg;

    private readonly Dictionary<int, PlngenDto> _cache = new();

    //protected async Task OnPlanChanged(ChangeEventArgs e)
    //{
    //    if (Guard.HasPendingChanges())
    //    { SetMsg("Enregistrez ou annulez avant de changer de plan."); return; }

    //    SelPlan = int.TryParse(e.Value?.ToString(), out var id) ? id : 0;
    //    PlanTemplates = new();
    //    if (SelPlan == 0) return;

    //    if (!_cache.TryGetValue(SelPlan, out var plan))
    //    {
    //        plan = await _InODaClient.For<PlngenDto>("Plngens")
    //            .Filter($"Idorg eq {Idorg} and Id eq {SelPlan}")
    //            .Expand("Rubvars").FindEntryAsync();
    //        if (plan != null) _cache[SelPlan] = plan;
    //    }
    //    if (plan != null) PlanTemplates = new() { plan };
    //}
    protected async Task<PlngenDto?> LoadPlanAsync(int id)
    {
        if (!_cache.TryGetValue(id, out var plan))
        {
            plan = await _InODaClient.For<PlngenDto>("Plngens")
                .Filter($"Idorg eq {Idorg} and Id eq {id}")
                .Expand("Rubvars").FindEntryAsync();
            if (plan != null) _cache[id] = plan;
        }
        return plan;
    }
    protected override async Task<HashSet<int>> AlreadySubscribedAsync(int irub) =>
        (await _InODaClient.For<ActsaieDto>("Actsaies")
            .Filter($"Idorg eq {Idorg} and Irub eq {irub} and Ityp eq 3")
            .Select("Itie").FindEntriesAsync())
        .Select(a => Convert.ToInt32(a.Itie)).ToHashSet();
}
