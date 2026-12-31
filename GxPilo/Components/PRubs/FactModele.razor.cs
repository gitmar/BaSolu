using BlazorBootstrap;

using GxOdShared.GxCrudBase;
using GxOdShared.GxGuards;

using GxPilo.Components.PRubs;
using GxPilo.Components.Uifrags;

using GxShared.Finas;
using GxShared.GxDtos;
using GxShared.Helpers;
using GxShared.Sess;

namespace GxPilo.Components.PRubs;

public partial class FactModele : PrubCrudBase
{
    public FactModele(IPendingChangesGuard guard) : base(guard)
    {
        IMyDom = 1;
    }

    //private List<Gpfixe> LsDoms = new();

    protected override int IMyGpln => FactMap.PlanType;

    protected override void OnParentData() { }

    protected override void InitRub(RubvarDto rub)
    {
        rub.Vgpe = FactMap.PlanType;
        rub.Aval = "1";
        rub.Ecmount = 0;
        rub.Da1 = 0;
        rub.Siv = false;
    }

    protected override bool CanConfirm(EntityLevel level, object draft)
    {
        var liba = draft switch
        {
            PlngenDto p => p.Liba,
            RubvarDto r => r.Liba,
            RubfmtDto f => f.Liba,
            _ => null
        };
        if (string.IsNullOrWhiteSpace(liba)) { Imessage = "La désignation est obligatoire."; return false; }
        return base.CanConfirm(level, draft);          // rubrique code rule
    }
}