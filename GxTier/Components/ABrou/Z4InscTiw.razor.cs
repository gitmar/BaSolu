using GxOdShared.GxGuards;

using GxShared.Cols;
using GxShared.GxDtos;
using GxShared.Helpers;
using GxShared.Interfaces;
using GxShared.Sess;

using GxTie.Components.MbOlne;
using GxTie.Components.Uifrags;

namespace GxTie.Components.Paccu
{
    public partial class Z4InscTiw : EnrolCrudBase
    {
        public Z4InscTiw(IPendingChangesGuard guard) : base(guard)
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

        protected override void ReloadAsync()
        {
            throw new NotImplementedException();
        }

    }
}
