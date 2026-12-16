using GxOdShared.GxGuards;

using GxShared.Cols;
using GxShared.Helpers;

using GxTie.Components.Uifrags;

namespace GxTie.Components.MbOlne
{
        public partial class OlneInsc : EnrolCrudBase
        {
            public OlneInsc(IPendingChangesGuard guard) : base(guard) { }

            protected override EnrolCtx Ctx =>
                new(InIdorg, Ugpe, FormEfrm, InStat, Sorga, Sgpe);

            protected override IColumnPreferencesReader ColReader => _prefReader;

            protected override void SubscribeToGuard() { }

            protected override string GetEntitySetName(EntityLevel level)
                => base.GetEntitySetName(level);   // the empty switch added nothing

            protected override void OnEntitySaved(EntityLevel level, object entity) { }

            protected override void ClearAddRow(EntityLevel level, Guid rowguid) { }

            protected override void ClearEditRow(EntityLevel level, Guid rowguid) { }
        }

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