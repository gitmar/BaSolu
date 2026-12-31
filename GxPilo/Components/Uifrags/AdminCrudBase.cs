using BlazorBootstrap;

using GxOdShared.GxCrudBase;
using GxOdShared.GxGuards;

using GxPilo.Services;

using GxShared.GxDtos;
using GxShared.Helpers;
using GxShared.Helpers.CrudHelpers;
using GxShared.Others;
using GxShared.Sess;

using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;
using Microsoft.JSInterop;

using Simple.OData.Client;

namespace GxPilo.Components;   // adjust to your folder

public abstract class AdminCrudBase : CompUICrudBase, IDisposable
{
    protected AdminCrudBase(IPendingChangesGuard guard) : base(guard) { }

    [Inject] protected NavigationManager _navManager { get; set; } = default!;
    [Inject] protected IJSRuntime _JsRUN { get; set; } = default!;

    // ---- given by the menu ----
    [Parameter] public RenderFragment? ChildContent { get; set; }
    [Parameter] public IODataClient _InODaClient { get; set; } = default!;
    [Parameter] public GxorgaDto curOrga { get; set; } = new();
    [Parameter] public ChildVars toChild { get; set; } = default!;
    [Parameter] public int toMenu { get; set; }
    [Parameter] public EventCallback<PendingState> OnPendingStateChanged { get; set; }
    [Parameter] public int NbChanges { get; set; }
    [Parameter] public EventCallback<int> NbChangesChanged { get; set; }

    // ---- shared state ----
    protected bool isLoading = true;
    protected string Imessage = "", Jmessage = "", Kmessage = "";

    private IDisposable? _locationHandler;
    private bool _subscribed;

    protected override void SubscribeToGuard()
    {
        if (_subscribed) return;              // OnParametersSet runs many times
        _subscribed = true;
        Guard.OnChanges += OnGuardChanged;    // adjust if your event has another delegate type
    }

    private async void OnGuardChanged() => await InvokeAsync(async () =>
    {
        NbChanges = Guard.GetPendingChangesCount();
        await NbChangesChanged.InvokeAsync(NbChanges);
        StateHasChanged();
    });

    protected override void OnAfterRender(bool firstRender)
    {
        if (firstRender)
            _locationHandler = _navManager.RegisterLocationChangingHandler(OnLocationChangingAsync);
    }

    private async ValueTask OnLocationChangingAsync(LocationChangingContext context)
    {
        if (!Guard.HasPendingChanges()) return;

        // OK saves then leaves; Cancel stays on the page
        if (!await _JsRUN.InvokeAsync<bool>("confirm", "Save changes before leaving?"))
        {
            context.PreventNavigation();
            return;
        }
        try
        {
            await SaveAllChanges();
        }
        catch (Exception ex)
        {
            context.PreventNavigation();
            Imessage = $"Enregistrement échoué : {ex.Message}";
        }
    }

    protected async Task CancelAllChanges()
    {
        await Guard.CancelChanges();
        _rowStates.Clear();
        _editStates.Clear();
        _rowOpInfoByRow.Clear();
        _rowPendingOpTypeByRow.Clear();
        await ReloadAsync();
        StateHasChanged();
    }

    // the base now reports the removal, so the page syncs its source list by itself
    protected Task StartCancelAdd(EntityLevel level, object entity) => CancelAdd(level, entity);

    protected static void SyncList<T>(List<T> list, T entity, CollectionMutation mutation) where T : class
    {
        var rowguid = MLEntityKeyHelper.GetRowguidAsGuid(entity);
        var idx = list.FindIndex(x => MLEntityKeyHelper.GetRowguidAsGuid(x) == rowguid);
        if (mutation == CollectionMutation.Removed)
        {
            if (idx >= 0) list.RemoveAt(idx);
        }
        else if (idx >= 0) list[idx] = entity;
        else list.Add(entity);
    }

    // ---- row helpers, same idea as in EnrolCrudBase ----
    protected bool IsRowPending(EntityLevel level, Guid rowguid) =>
        GetRowState(level, rowguid) is RowState.AddPending or RowState.EditPending;

    protected bool IsRowDeleting(EntityLevel level, Guid rowguid) =>
        GetRowState(level, rowguid) == RowState.DeletePending;

    // AdminCrudBase.cs

    // page rule checked before a row is confirmed
    protected virtual bool CanConfirm(EntityLevel level, object draft) => true;

    protected async Task ConfirmRowAsync(EntityLevel level)
    {
        var draft = GetDraft(level);                 // what the user typed
        if (draft is null || !CanConfirm(level, draft)) return;
        Imessage = "";

        if (GetEditState(level).IsAdd) await ConfirmAdd(level, draft, true);
        else await ConfirmEdit(level, draft, true);
    }

    protected Task CancelRowAsync(EntityLevel level, object item) =>
        GetEditState(level).IsAdd
            ? CancelAdd(level, item)                 // removes the new row
            : CancelEdit(level, item);               // restores the saved values
    protected async Task ConfirmRowDelete(EntityLevel level, object item)
    {
        var rowguid = MLEntityKeyHelper.GetRowguidAsGuid(item);
        if (GetKey(item, level) is 0)               // never saved: nothing on the server
        {
            await Guard.CancelTrackAsync(rowguid, PendingOpType.Insert);
            RemoveByRowguid(level, rowguid);
        }
        else await ConfirmDelete(level, item, true);
        ResetRowState(level, rowguid);
    }

    protected void SeReConnecter() => _navManager.NavigateTo("/login");

    protected override void ClearAddRow(EntityLevel level, Guid rowguid) { }
    protected override void ClearEditRow(EntityLevel level, Guid rowguid) { }

    public virtual void Dispose()
    {
        _locationHandler?.Dispose();
        if (_subscribed) Guard.OnChanges -= OnGuardChanged;
    }
}