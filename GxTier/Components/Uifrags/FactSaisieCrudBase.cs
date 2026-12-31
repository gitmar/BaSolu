using AutoMapper.Features;

using GxOdShared.GxCrudBase;
using GxOdShared.GxGuards;

using GxShared.Helpers;

using Microsoft.AspNetCore.Components;

namespace GxTie.Components.Uifrags
{
    public abstract class FactSaisieCrudBase<TFact> : CompUICrudBase
    where TFact : class, IFactureEntity, new()
    {
        protected FactSaisieCrudBase(IPendingChangesGuard guard) : base(guard) { }

        [Inject] protected IClientFactureNumeroService NumeroService { get; set; } = default!;
        // ... other injects mirroring EnrolCrudBase's pattern

        protected List<TFact> Factures { get; }
        protected Dictionary<Guid, TFact> FactureOriginals { get; }

        protected async Task BeginFactureAddAsync(TFact newFact)
        {
            await StartRowAdd(EntityLevel.Act, newFact, Factures, d => SetDraft(EntityLevel.Act, d));
            curFact = newFact;
            SetRowState(EntityLevel.Act, newFact.Rowguid, RowState.AddPending);
        }

        protected Task StartEditFact(TFact item) =>
            StartRowEdit(EntityLevel.Act, item, FactureOriginals, d => SetDraft(EntityLevel.Act, d));

        protected async Task ConfirmFacture(TFact fact)
        {
            if (GetEditState(EntityLevel.Act).IsAdd)
                await ConfirmAdd(EntityLevel.Act, fact, true);
            else
                await ConfirmEdit(EntityLevel.Act, fact, true);
        }

        protected Task CancelFacture(TFact fact) =>
            GetEditState(EntityLevel.Act).IsAdd ? CancelAdd(EntityLevel.Act, fact) : CancelEdit(EntityLevel.Act, fact);
    }
}
