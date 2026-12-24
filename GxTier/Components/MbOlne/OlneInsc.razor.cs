using GxOdShared.GxGuards;

using GxShared.Helpers;

using GxShared.Cols;

using GxTie.Components.Uifrags;

namespace GxTie.Components.MbOlne
{
    public partial class OlneInsc : EnrolCrudBase
    {
        public OlneInsc(IPendingChangesGuard guard) : base(guard)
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
}
