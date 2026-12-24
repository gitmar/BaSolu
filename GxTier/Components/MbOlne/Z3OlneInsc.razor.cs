using GxOdShared.GxGuards;

using GxShared.Cols;
using GxShared.GxDtos;
using GxShared.Helpers;
using GxShared.Sess;

using GxTie.Components.Uifrags;

namespace GxTie.Components.MbOlne
{
    public partial class Z3OlneInsc : EnrolCrudBase
    {
        public Z3OlneInsc(IPendingChangesGuard guard) : base(guard)
        {
        }

        protected override EnrolCtx Ctx =>
            new(olnOrga?.Idorg ?? 0, Ugpe, FormEfrm, InStat, Sorga, Sgpe);

        protected override IColumnPreferencesReader ColReader => _prefReader;

        protected override void SubscribeToGuard() { }

        protected override string GetEntitySetName(EntityLevel level)
            => base.GetEntitySetName(level);   // the empty switch added nothing

        protected override void OnEntitySaved(EntityLevel level, object entity) { }

        protected override void ClearAddRow(EntityLevel level, Guid rowguid) { }

        protected override void ClearEditRow(EntityLevel level, Guid rowguid) { }

        protected override void ReloadAsync()
        {
            throw new NotImplementedException();
        }

    }


    //public partial class OlneInsc : EnrolCrudBase
    //    {
    //        public OlneInsc(IPendingChangesGuard guard) : base(guard) { }

    //        protected override EnrolCtx Ctx =>
    //            new(InIdorg, Ugpe, FormEfrm, InStat, Sorga, Sgpe);

    //        protected override IColumnPreferencesReader ColReader => _prefReader;

    //        protected override void SubscribeToGuard() { }

    //        protected override string GetEntitySetName(EntityLevel level)
    //            => base.GetEntitySetName(level);   // the empty switch added nothing

    //        protected override void OnEntitySaved(EntityLevel level, object entity) { }

    //        protected override void ClearAddRow(EntityLevel level, Guid rowguid) { }

    //        protected override void ClearEditRow(EntityLevel level, Guid rowguid) { }

    //    protected override void ReloadAsync()
    //    {
    //        throw new NotImplementedException();
    //    }

    //    //protected override GadocOwnerContext DocOwner(GadocDestination dest, TiwaflDto? w)
    //    //{
    //    //    var isAfl = dest == GadocDestination.CandidateAffiliate && w is not null;

    //    //    return new GadocOwnerContext
    //    //    {
    //    //        Destination = dest,
    //    //        InIdorg = olnOrga.Idorg,
    //    //        OwnerId = isAfl ? w!.Id : curTiw.Id,
    //    //        OwnerRowguid = isAfl ? w!.Rowguid : curTiw.Rowguid,
    //    //        AffiliateType = isAfl ? (w!.Tyafl ?? 0) : 0,
    //    //        DocStyps = DocStyps,
    //    //        LsEtas = LsEtas
    //    //    };
    //    //}
    //}



        //protected override string GetEntitySetName(EntityLevel level)
        //{
        //    switch (level)
        //    {

        //    }
        //    return base.GetEntitySetName(level);
        //}
        //protected override void OnEntitySaved(EntityLevel level, object entity)
        //{
        //}

        //protected override void ClearAddRow(EntityLevel level, Guid rowguid)
        //{
        //    switch (level)
        //    {

        //    }
        //}
        //protected override void ClearEditRow(EntityLevel level, Guid rowguid)
        //{
        //    switch (level)
        //    {

        //    }
        //}
    //}
}