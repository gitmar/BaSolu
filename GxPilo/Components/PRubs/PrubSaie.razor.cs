using GxOdShared.GxCrudBase;
using GxOdShared.GxGuards;

using GxPilo.Components.Uifrags;

using GxShared.GxDtos;
using GxShared.Helpers;
using System.Text.RegularExpressions;

using BlazorBootstrap;

using GxShared.Others;
using GxShared.Sess;

namespace GxPilo.Components.PRubs;

public partial class PrubSaie : PrubCrudBase
{
    public PrubSaie(IPendingChangesGuard guard) : base(guard) { }

    protected override int IMyGpln => 5;

    private List<Gpfixe> LsDoms = new();
    //private List<RubvarDto> ensRubs = new();
    private PrubGpe? myrgpe;
    //private int gIdorg;
    private Modal rForuModal = default!, gVariaModal = default!;

    protected override void OnParentData() =>
        LsDoms = LsFixes.Where(f => f.Gvars == 36 && f.Itb == 2 && f.Gp1 == 1 && f.Gp2 == 1 && f.Elea != 0).ToList();

    protected override void InitRub(RubvarDto rub)
    {
        rub.Vgpe = 1;           // activités
        rub.Dgpe = IMyDom;
    }

    private Task ShowRubFormula(RubvarDto rub) { curRubr = rub; return rForuModal.ShowAsync(); }

    private Task StartGpeSetup(PlngenDto plan)
    {
        curPlan = plan;
        //gIdorg = plan.Idorg;
        //ensRubs = plan.Rubvars;
        return gVariaModal.ShowAsync();
    }
}