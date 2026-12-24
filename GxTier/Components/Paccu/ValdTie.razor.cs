using GxOdShared.GxGuards;

using GxShared.Cols;
using GxShared.GxDtos;
using GxShared.Helpers;
using GxShared.Sess;

using GxTie.Components.Uifrags;

namespace GxTie.Components.Paccu
{
    public partial class ValdTie : EnrolCrudBase
    {
        public ValdTie(IPendingChangesGuard guard) : base(guard)
        {
        }

        protected override EnrolCtx Ctx =>
            new(curOrga?.Idorg ?? 0, Ugpe, FormEfrm, IMyStat, Sorga, Sgpe);

        protected override IColumnPreferencesReader ColReader => _prefReader;

        protected override void SubscribeToGuard() { }

        protected override string GetEntitySetName(EntityLevel level)
            => base.GetEntitySetName(level);   // the empty switch added nothing

        protected override void OnEntitySaved(EntityLevel level, object entity) { }

        protected override void ClearAddRow(EntityLevel level, Guid rowguid) { }

        protected override void ClearEditRow(EntityLevel level, Guid rowguid) { }

        protected override GadocOwnerContext DocOwner(GadocDestination dest, TiwaflDto? w)
        {
            var isAfl = dest == GadocDestination.CandidateAffiliate && w is not null;

            return new GadocOwnerContext
            {
                Destination = dest,
                InIdorg = curOrga.Idorg,
                OwnerId = isAfl ? w!.Id : curTie.Id,
                OwnerRowguid = isAfl ? w!.Rowguid : curTie.Rowguid,
                AffiliateType = isAfl ? (w!.Tyafl ?? 0) : 0,
                DocStyps = DocStyps,
                LsEtas = LsEtas
            };
        }

        //protected override string GetEntitySetName(EntityLevel level)
        //{
        //    return base.GetEntitySetName(level);
        //}
        //protected override void ClearAddRow(EntityLevel level, Guid rowguid)
        //{
        //    //switch (level)
        //    //{
        //    //    case EntityLevel.Doc:
        //    //        draftDoc = null;
        //    //        break;

        //    //        //case EntityLevel.Gt2:
        //    //        //    draftGt2 = null;
        //    //        //    break;
        //    //}
        //}
        //protected override void ClearEditRow(EntityLevel level, Guid rowguid)
        //{
        //    //switch (level)
        //    //{
        //    //    case EntityLevel.Doc:
        //    //        var idxp = MyGaDocs.FindIndex(x => x.Rowguid == rowguid);
        //    //        if (idxp >= 0)
        //    //            MyGaDocs[idxp] = DeepClone(_edDocOriginals[rowguid]);
        //    //        draftDoc = null;
        //    //        break;
        //    //        //case EntityLevel.Gt2:
        //    //        //    var idxr = Gt2Items.FindIndex(x => x.Rowguid == rowguid);
        //    //        //    if (idxr >= 0)
        //    //        //        Gt2Items[idxr] = DeepClone(_edGt2Originals[rowguid]);
        //    //        //    draftGt2 = null;
        //    //        //    break;
        //    //}
        //}
        //private void curPlanVue(int xvue)
        //{

        //}
        //private void curPlanFor(int xvue)
        //{

        //}
        //private void curPlanTier(int xtie)
        //{
        //    if (IMyDom != 0 && IMyVue != 0)
        //        InvokeAsync(StateHasChanged);
        //}
        //protected override void OnEntitySaved(EntityLevel level, object entity)
        //{
        //switch (level)
        //{
        //    case EntityLevel.Tiw:
        //        {
        //            var src = (TiewelDto)entity;
        //            var target = MyDaTiws.FirstOrDefault(x => x.Rowguid == src.Rowguid);
        //            if (target != null) CommitTiwDraft(target, src);
        //            break;
        //        }
        //    case EntityLevel.Afl:
        //        {
        //            var src = (TieaflDto)entity;
        //            var target = MyDaAfls.FirstOrDefault(x => x.Rowguid == src.Rowguid);
        //            if (target != null) CommitAflDraft(target, src);
        //            break;
        //        }
        //    case EntityLevel.Wfl:
        //        {
        //            var src = (TiwaflDto)entity;
        //            var target = MyDaWfls.FirstOrDefault(x => x.Rowguid == src.Rowguid);
        //            if (target != null) CommitWflDraft(target, src);
        //            break;
        //        }
        //}
        //}
    }
}