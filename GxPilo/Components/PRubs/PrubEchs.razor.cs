using BlazorBootstrap;

using GxOdShared.GxGuards;

using GxPilo.Components.Uifrags;

using GxShared.GxDtos;
using GxShared.Helpers;
using GxShared.Sess;

namespace GxPilo.Components.PRubs;

public partial class PrubEchs : PrubCrudBase
{
    public PrubEchs(IPendingChangesGuard guard) : base(guard)
    {
        IMyDom = 1;     // saisie
        IMyGtie = 0;    // set by the G.Tiers select, not a filter here
    }

    protected override int IMyGpln => 2;          // échéancier
    protected override bool UsesGtie => false;

    private List<Gpfixe> LsDoms = new(), LsAtrs = new();
    private List<Gpvar> LsGties = new();
    private int IMyAtr = 1;                       // 1 adm, 2 géo
    private bool isRubFilteringEnabled;
    private Modal pForuModal = default!, rForuModal = default!;

    //private bool inModM => draftRub?.Ecmode != 1;
    //private bool outModM => draftRub?.Ecmode == 1;
    // code-behind
    private bool inModM => (GenerationMode)(draftRub?.Ecmode ?? 0) != GenerationMode.ByMonths;  // shows amount per installment
    private bool outModM => (GenerationMode)(draftRub?.Ecmode ?? 0) == GenerationMode.ByMonths;  // shows number of installments
                                                                                     
    protected override void OnParentData()
    {
        LsDoms = LsFixes.Where(f => f.Gvars == 36 && f.Itb == 4 && f.Gp1 == 3 && f.Elea != 0).ToList();
        LsAtrs = LsFixes.Where(f => f.Gvars == 36 && f.Itb == 1 && f.Gp1 == 3 && f.Elea != 0).ToList();
    }

    protected override Task OuvreMGrid()
    {
        var gtib = IMyDom == 1 ? 6 : 7;
        LsGties = toChild.LsVars.Where(v => v.Gvars == 36 && v.Itb == gtib && v.Elea != 0 && v.Elea != 9).ToList();
        return base.OuvreMGrid();
    }

    protected override void RebuildPlans() =>
        PlanItems = orgPlns.Where(p => p.Ptyp == IMyGpln && p.Todom == IMyDom
                                    && p.Toatr == 0).ToList();

    protected override void InitRub(RubvarDto rub)
    {
        rub.Vgpe = 2;   // échéancier
        rub.Dgpe = 2;   // date and amount conditions
        rub.Ajstyp = FirstFix(2);
        rub.Ectype = FirstFix(1);
        rub.Ecmode = FirstFix(4);
        // in InitRub:
        rub.Ecfreq = (int)Frequency.Monthly;
    }

    private int FirstFix(int itb) =>
        LsFixes.Where(f => f.Gvars == 33 && f.Itb == itb && f.Elea != 0).Select(f => f.Elea).FirstOrDefault();
    private IEnumerable<Gpfixe> Fixes(int itb) => LsFixes.Where(f => f.Gvars == 33 && f.Itb == itb);
    private string? FixLabel(int itb, int? v) => Fixes(itb).FirstOrDefault(f => f.Elea == v)?.Liba;

    protected override async Task<string?> DeleteRefusalAsync(EntityLevel level, object entity)
    {
        const string refus = "REFUS, contient des sous-elements";
        switch (entity)
        {
            case PlngenDto p when p.Rubvars.Any(): return refus;
            case RubvarDto r when r.Rubfmts.Any(): return refus;
            case RubvarDto r when r.Id > 0:
                var used = (await _InODaClient.For<ActsaieDto>("Actsaies")
                    .Filter($"Vgpe eq 2 and Irub eq {r.Id}")
                    .FindEntriesAsync()).Any();
                return used ? "REFUS, rubrique utilisee dans des souscriptions" : null;
        }
        return null;
    }

    private void ToggleRubFiltering() => isRubFilteringEnabled = !isRubFilteringEnabled;
    private Task ShowPlanFormula(PlngenDto plan) { curPlan = plan; return pForuModal.ShowAsync(); }
    private Task ShowRubFormula(RubvarDto rub) { curRubr = rub; return rForuModal.ShowAsync(); }
}