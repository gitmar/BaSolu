using GxShared.GxDtos;
using GxShared.Helpers;

using GxOdShared.GxGuards;
using GxOdShared.GxCrudBase;

using GxPilo.Components.Uifrags;

namespace GxPilo.Components.Atabls
{
    public partial class GadocSelector : CompUICrudBase
    {
        public GadocSelector(IPendingChangesGuard guard) : base(guard)
        {
        }

        protected override void SubscribeToGuard()
        {
        }
        protected override void OnEntitySaved(EntityLevel level, object entity)
        {
            switch (level)
            {
                case EntityLevel.Gfx:
                    {
                        var src = (GsgfixDto)entity;
                        var target = MyDaGfxs.FirstOrDefault(x => x.Rowguid == src.Rowguid);
                        if (target != null) CommitGfxDraft(target, src);
                        break;
                    }
                case EntityLevel.Gf2:
                    {
                        var src = (GsgfixDto)entity;
                        var target = MyDaGf2s.FirstOrDefault(x => x.Rowguid == src.Rowguid);
                        if (target != null) CommitGf2Draft(target, src);
                        break;
                    }
            }
        }

        protected override void ClearAddRow(EntityLevel level, Guid rowguid)
        {
            switch (level)
            {
                case EntityLevel.Gfx:
                    draftGfx = null;
                    break;

                case EntityLevel.Gf2:
                    draftGf2 = null;
                    break;
            }
        }
        protected override void ClearEditRow(EntityLevel level, Guid rowguid)
        {
            switch (level)
            {
                case EntityLevel.Gfx:
                    var idxp = GfxItems.FindIndex(x => x.Rowguid == rowguid);
                    if (idxp >= 0)
                        GfxItems[idxp] = DeepClone(_edGfxOriginals[rowguid]);
                    draftGfx = null;
                    break;
                case EntityLevel.Gf2:
                    var idxr = Gf2Items.FindIndex(x => x.Rowguid == rowguid);
                    if (idxr >= 0)
                        Gf2Items[idxr] = DeepClone(_edGf2Originals[rowguid]);
                    draftGf2 = null;
                    break;
            }
        }

        public async Task ReloadFromServerAsync()
        {
            await ReloadAsync();
            StateHasChanged();
        }

        protected override async Task ReloadAsync()
        {
            //try
            //{
            //    var fresh = await _InODaClient
            //        .For<PlngenDto>("Plngens")
            //        .Filter($"Idorg eq {curOrga.Idorg} and Ptyp eq {IMyGpln}")
            //        .Expand("Rubvars/Rubfmts")
            //        .FindEntriesAsync();

            //    // orgPlns is shared: only replace the part this page owns
            //    foreach (var f in fresh)
            //        if (orgPlns.FirstOrDefault(p => p.Id == f.Id) is { } plan)
            //            plan.Rubvars = f.Rubvars;

            //    _rowStates.Clear();
            //    _editStates.Clear();
            //    _rowOpInfoByRow.Clear();
            //    _rowPendingOpTypeByRow.Clear();
            //    await OuvreMGrid();
            //    BumpRenderKey(EntityLevel.Rub);
            //}
            //catch (Exception ex)
            //{
            //    Imessage = $"Relecture impossible : {ex.Message}";
            //}
        }
    }
}
