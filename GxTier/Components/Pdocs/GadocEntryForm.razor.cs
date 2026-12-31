using GxOdShared.GxGuards;
using GxOdShared.GxCrudBase;

using GxTie.Components.Uifrags;

using GxShared.GxDtos;
using GxShared.Helpers;

namespace GxTie.Components.PDocs
{
    public partial class GadocEntryForm : CompUICrudBase
    {
        public GadocEntryForm(IPendingChangesGuard guard) : base(guard)
        {
        }

        protected override void SubscribeToGuard()
        {
        }
        protected override void OnEntitySaved(EntityLevel level, object entity)
        {
            switch (level)
            {
                case EntityLevel.Doc:
                    var src = (GadocDto)entity;
                    var target = CurrentDocuments.FirstOrDefault(x => x.Rowguid == src.Rowguid);
                    if (target != null) CommitDocDraft(target, src);
                    break;
                    //case EntityLevel.Gf2:
                    //    {
                    //        var src = (GsgfixDto)entity;
                    //        var target = MyDaGt2s.FirstOrDefault(x => x.Rowguid == src.Rowguid);
                    //            if (target != null) CommitGt2Draft(target, src);
                    //        break;
                    //    }
            }
        }

        protected override void ClearAddRow(EntityLevel level, Guid rowguid)
        {
            switch (level)
            {
                case EntityLevel.Doc:
                    draftDoc = null;
                    break;

                    //case EntityLevel.Gt2:
                    //    draftGt2 = null;
                    //    break;
            }
        }
        protected override void ClearEditRow(EntityLevel level, Guid rowguid)
        {
            switch (level)
            {
                case EntityLevel.Doc:
                    var idxp = CurrentDocuments.FindIndex(x => x.Rowguid == rowguid);
                    if (idxp >= 0)
                        CurrentDocuments[idxp] = DeepClone(_edDocOriginals[rowguid]);
                    draftDoc = null;
                    break;
                    //case EntityLevel.Gt2:
                    //    var idxr = Gt2Items.FindIndex(x => x.Rowguid == rowguid);
                    //    if (idxr >= 0)
                    //        Gt2Items[idxr] = DeepClone(_edGt2Originals[rowguid]);
                    //    draftGt2 = null;
                    //    break;
            }
        }
        protected override Task ReloadAsync() => Task.CompletedTask;   // anonymous: nothing to re-read
    }
}