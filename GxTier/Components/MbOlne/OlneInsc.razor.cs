using GxOdShared.GxGuards;

using GxShared.Helpers;

using GxTie.Components.Uifrags;

namespace GxTie.Components.MbOlne
{
    public partial class OlneInsc : CompUICrudBase
    {
        public OlneInsc(IPendingChangesGuard guard) : base(guard)
        {
        }

        protected override void SubscribeToGuard()
        {
        }

        protected override string GetEntitySetName(EntityLevel level)
        {
            switch (level)
            {

            }
            return base.GetEntitySetName(level);
        }
        protected override void OnEntitySaved(EntityLevel level, object entity)
        {
        }

        protected override void ClearAddRow(EntityLevel level, Guid rowguid)
        {
            switch (level)
            {

            }
        }
        protected override void ClearEditRow(EntityLevel level, Guid rowguid)
        {
            switch (level)
            {

            }
        }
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
    }
}
