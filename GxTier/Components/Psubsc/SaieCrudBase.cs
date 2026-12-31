using GxOdShared.Echeancier;
using GxOdShared.GxCrudBase;
using GxOdShared.GxGuards;

using GxShared.GxDtos;
using GxShared.Helpers;
using GxShared.Sess;

using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;

namespace GxTie.Components.Psubsc
{
    
    public abstract class SaieCrudBase : CompUICrudBase
    {
        protected SaieCrudBase(IPendingChangesGuard guard) : base(guard) { }

        // required by CompUICrudBase
        protected override void SubscribeToGuard() { }
        protected override void OnEntitySaved(EntityLevel level, object entity) { }
        protected override void ClearAddRow(EntityLevel level, Guid rowguid) { }
        protected override void ClearEditRow(EntityLevel level, Guid rowguid) { }
        protected override Task ReloadAsync() { SelIds.Clear(); Drafts.Cancel(); return Task.CompletedTask; }

        // data from the menu
        [Parameter] public List<TierspDto> Tiers { get; set; } = new();
        [Parameter] public List<Gplan> Plans { get; set; } = new();
        protected List<PlngenDto> PlanTemplates = new();
        protected int SelPlan;
        //[Parameter] public List<PlngenDto> Templates { get; set; } = new();

        // what each page supplies
        protected abstract int Idorg { get; }
        protected abstract Task<HashSet<int>> AlreadySubscribedAsync(int irub);

        // state used by the razor
        protected bool Loading = false;
        protected string Msg = "";
        protected SubscriptionDrafts Drafts = default!;
        protected HashSet<int> SelIds = new();
        protected string Search = "";

        protected IEnumerable<TierspDto> Filtered => string.IsNullOrWhiteSpace(Search) ? Tiers
            : Tiers.Where(t => $"{t.Nom} {t.Pnom}".Contains(Search, StringComparison.OrdinalIgnoreCase));
        protected List<TierspDto> Selected => Tiers.Where(t => SelIds.Contains(t.Id)).ToList();

        protected void SetMsg(string m) => Msg = m;
        protected void Toggle(int id, bool on) { if (on) SelIds.Add(id); else SelIds.Remove(id); }
        protected void SelectFiltered() { foreach (var t in Filtered) SelIds.Add(t.Id); }
        protected void ClearSel() => SelIds.Clear();

        protected override void OnInitialized()
        {
            base.OnInitialized();
            Drafts = new SubscriptionDrafts(Guard, AlreadySubscribedAsync);
        }
    }
}