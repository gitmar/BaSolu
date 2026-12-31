using GxOdShared.GxGuards;
using GxOdShared.GxCrudBase;

using GxPilo.Components.Uifrags;

using GxShared.GxDtos;
using GxShared.Helpers;

namespace GxPilo.Components.Atabls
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
            // ================= Reload (also called by the menu) =================
        public async Task ReloadFromServerAsync()
        {
            await ReloadAsync();
            StateHasChanged();
        }

        protected override async Task ReloadAsync()
        {
            try
            {
                //var fresh = await _InODaClient
                //    .For<PlngenDto>("Plngens")
                //    .Filter($"Idorg eq {curOrga.Idorg} and Ptyp eq {IMyGpln}")
                //    .Expand("Rubvars/Rubfmts")
                //    .FindEntriesAsync();

                //// orgPlns is shared: only replace the part this page owns
                //foreach (var f in fresh)
                //    if (orgPlns.FirstOrDefault(p => p.Id == f.Id) is { } plan)
                //        plan.Rubvars = f.Rubvars;

                //_rowStates.Clear();
                //_editStates.Clear();
                //_rowOpInfoByRow.Clear();
                //_rowPendingOpTypeByRow.Clear();
                //await OuvreMGrid();
                //BumpRenderKey(EntityLevel.Rub);
            }
            catch (Exception ex)
            {
                Imessage = $"Relecture impossible : {ex.Message}";
            }
        }
    }
}