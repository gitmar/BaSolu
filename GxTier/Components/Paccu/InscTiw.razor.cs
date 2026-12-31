using GxOdShared.GxGuards;

using GxShared.Cols;
using GxShared.Cols.Models;
using GxShared.GxDtos;
using GxShared.Helpers;
using GxShared.Interfaces;
using GxShared.Sess;

using GxTie.Components.MbOlne;
using GxTie.Components.Uifrags;

namespace GxTie.Components.Paccu
{
    public partial class InscTiw : EnrolCrudBase<TiewelDto, TiwaflDto>
    {
        public InscTiw(IPendingChangesGuard guard) : base(guard) { }

        protected override EnrolCtx Ctx =>
            new(curOrga?.Idorg ?? 0, Ugpe, FormEfrm, IMyStat, Sorga, Sgpe);
        protected override IColumnPreferencesReader ColReader => _prefReader;

        protected override EntityLevel PLevel => EntityLevel.Tiw;
        protected override EntityLevel CLevel => EntityLevel.Wfl;
        protected override List<TiewelDto> People => TiwItems;
        protected override List<TiwaflDto> Affiliates => WflItems;
        protected override Dictionary<Guid, TiewelDto> PersonOriginals => _edTiwOriginals;
        protected override Dictionary<Guid, TiwaflDto> AffiliateOriginals => _edWflOriginals;
        protected override ColPrefContext PersonColumns(EnrolCtx c) =>
            ColumnContexts.Person(c.Ugpe, c.Efrm, c.Stat);
        protected override ColPrefContext AffiliateColumns(EnrolCtx c, TiwaflDto a) =>
            ColumnContexts.Affiliate(c.Ugpe, a.Tyafl, c.Efrm);
        protected override GadocOwnerContext PersonDocCtx(TiewelDto p) =>
            Docs.OwnerCtx(GadocDestination.CandidatePerson, p);
        protected override GadocOwnerContext AffiliateDocCtx(TiwaflDto a) =>
            Docs.OwnerCtx(GadocDestination.CandidateAffiliate, a);

        protected override void SubscribeToGuard() { }
        protected override void OnEntitySaved(EntityLevel level, object entity) { }
        protected override void ClearAddRow(EntityLevel level, Guid rowguid) { }
        protected override void ClearEditRow(EntityLevel level, Guid rowguid) { }
        protected override Task ReloadAsync() => Task.CompletedTask;   // anonymous: nothing to re-read
    }

    //public partial class InscTiw : EnrolCrudBase<TiewelDto, TiwaflDto>
    //{
    //    public InscTiw(IPendingChangesGuard guard) : base(guard)
    //    {
    //    }

    //    protected override EnrolCtx Ctx =>
    //        new(curOrga?.Idorg ?? 0, Ugpe, FormEfrm, IMyStat, Sorga, Sgpe);

    //    protected override IColumnPreferencesReader ColReader => _prefReader;

    //    protected override void SubscribeToGuard() { }

    //    protected override string GetEntitySetName(EntityLevel level)
    //        => base.GetEntitySetName(level);   // the empty switch added nothing

    //    protected override void OnEntitySaved(EntityLevel level, object entity) { }

    //    protected override void ClearAddRow(EntityLevel level, Guid rowguid) { }

    //    protected override void ClearEditRow(EntityLevel level, Guid rowguid) { }

    //    protected override void ReloadAsync()
    //    {
    //        throw new NotImplementedException();
    //    }

    //}
}
