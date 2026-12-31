using GxShared.GxDtos;
using GxShared.Helpers;
using GxShared.Sess;

using GxOdShared.GxGuards;
using GxOdShared.GxCrudBase;

using BlazorBootstrap;

using GxPilo.Components.Uifrags;

namespace GxPilo.Components.IARubs;

public partial class RubGrils : PrubCrudBase
{
    public RubGrils(IPendingChangesGuard guard) : base(guard)
    {
        IMyDom = 1;
        IMyGtie = 0;     // not a filter on this page
    }

    protected override int IMyGpln => 3;          // set to the plan type of the grille
    protected override bool UsesGtie => false;    // OuvreMGrid only needed Dom and Vue

    private List<Gpfixe> LsDoms = new(), LsAtrs = new();
    private List<Gpvar> LsGties = new();
    private int IMyAtr = 1;
    private bool isPlnFilteringEnabled, isRubFilteringEnabled;
    private Modal pForuModal = default!, rForuModal = default!;

    protected override void OnInitialized()
    {
        isLoading = true;
        try
        {
            if (toChild is null || curOrga is null) { Imessage = "Données parent manquantes."; return; }
            if (!toChild.isAuthenticated) { Imessage = "CONNEXION, Utilisateur non authentifie"; return; }

            LsFixes = toChild.LsFixes;
            //LsDoms = LsFixes.Where(f => f.Gvars == 36 && f.Itb == 2 && f.Gp1 == 4 && f.Elea != 0).ToList();
            //LsVues = LsFixes.Where(f => f.Gvars == 36 && f.Itb == 4 && f.Gp1 == 4 && f.Elea != 0).ToList();
            //LsPlans = toChild.LsPlans;
        }
        finally
        {
            isLoading = false;
        }
        StateHasChanged();
    }
    protected override void OnParentData()
    {
        LsDoms = LsFixes.Where(f => f.Gvars == 36 && f.Itb == 4 && f.Gp1 == 4 && f.Elea != 0).ToList();
        LsAtrs = LsFixes.Where(f => f.Gvars == 36 && f.Itb == 1 && f.Gp1 == 3 && f.Elea != 0).ToList();
        LsGties = toChild.LsVars.Where(v => v.Gvars == 5 && v.Itb == 5 && v.Ityp == 1 && v.Elea != 0).ToList();
        // LsVues comes from the base: Gvars 36, Itb 4, Gp1 == VueGp1 (4 by default, same as before)
    }

    protected override void RebuildPlans() =>
        PlanItems = orgPlns.Where(p => p.Ptyp == IMyGpln && p.Todom == IMyDom
                                    && p.Toatr == 0).ToList();

    protected override void InitRub(RubvarDto rub)
    {
        rub.Vgpe = 3;   // grille
        rub.Dgpe = 4;   // always
    }

    protected override async Task<string?> DeleteRefusalAsync(EntityLevel level, object entity)
    {
        const string refus = "REFUS, contient des sous-elements";
        return entity switch
        {
            PlngenDto p when p.Rubvars.Any() => refus,
            RubvarDto r when r.Rubfmts.Any() => refus,
            _ => await base.DeleteRefusalAsync(level, entity)
        };
    }

    private void TogglePlnFiltering() => isPlnFilteringEnabled = !isPlnFilteringEnabled;
    private void ToggleRubFiltering() => isRubFilteringEnabled = !isRubFilteringEnabled;
    private Task ShowPlanFormula(PlngenDto plan) { curPlan = plan; return pForuModal.ShowAsync(); }
    private Task ShowRubFormula(RubvarDto rub) { curRubr = rub; return rForuModal.ShowAsync(); }
    // ShowFmtFormula + gForuModal are already in PrubCrudBase
}
