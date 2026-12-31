using BlazorBootstrap;

using GxOdShared.GxGuards;

using GxPilo.Components.Uifrags;

using GxShared.GxDtos;
using GxShared.Sess;

namespace GxPilo.Components.PVents;

public partial class PrubVent : PrubCrudBase
{
    public PrubVent(IPendingChangesGuard guard) : base(guard)
    {
        IMyDom = 6;   // cumuls
    }

    protected override int IMyGpln => 5;
    protected override int VueGp1 => 6;

    private List<Gpfixe> LsDoms = new(), LsAtrs = new();
    private int IMyAtr;
    private Modal pForuModal = default!, rForuModal = default!;

    protected override void OnParentData()
    {
        LsDoms = LsFixes.Where(f => f.Gvars == 36 && f.Itb == 2 && f.Gp1 == 3 && f.Elea != 0).ToList();
        LsAtrs = LsFixes.Where(f => f.Gvars == 36 && f.Itb == 4 && f.Gp1 == 3 && f.Elea != 0).ToList();
    }

    protected override void InitRub(RubvarDto rub) => rub.Vgpe = IMyDom;

    protected override void RebuildPlans() =>
        PlanItems = orgPlns.Where(p => p.Ptyp == IMyGpln && p.Todom == IMyDom
                                    && p.Toatr == 0).ToList();

    private IEnumerable<PlngenDto> CtPlans => PlansOfType(5).Where(p => p.Id > 0);

    private IEnumerable<RubvarDto> CtRubs(int? planId) =>
        orgPlns.FirstOrDefault(p => p.Id > 0 && p.Id == planId)?.Rubvars.Where(r => r.Id > 0)
        ?? Enumerable.Empty<RubvarDto>();

    private Task ShowPlanFormula(PlngenDto plan) { curPlan = plan; return pForuModal.ShowAsync(); }
    private Task ShowRubFormula(RubvarDto rub) { curRubr = rub; return rForuModal.ShowAsync(); }
}
