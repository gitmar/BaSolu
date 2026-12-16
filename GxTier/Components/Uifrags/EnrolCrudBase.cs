using BlazorBootstrap;

using GxOdShared.GxGuards;

using GxShared.Cols;
using GxShared.Cols.Models;
using GxShared.GxDtos;
using GxShared.Helpers;
using GxShared.Sess;

using GxTie.Services;

using Microsoft.AspNetCore.Components;

namespace GxTie.Components.Uifrags
{
    public sealed record EnrolCtx(int Idorg, int Ugpe, int Efrm, int Stat, string Sorga, string Sgpe);

    public abstract class EnrolCrudBase : CompUICrudBase
    {
        protected EnrolCrudBase(IPendingChangesGuard guard) : base(guard) { }

        // ---- Services shared by both pages ----
        [Inject] protected IClientMatriculeOrdreService MordService { get; set; } = default!;
        [Inject] protected IMessageService MessageService { get; set; } = default!;
        [Inject] protected ColumnFormValidator ColValidator { get; set; } = default!;
        // ---- What each page must supply ----
        protected abstract EnrolCtx Ctx { get; }
        protected abstract IColumnPreferencesReader ColReader { get; }

        // ---- Shared state ----
        protected TiewelDto curTiw = new();
        protected TiwaflDto curWfl = new();
        protected AddEdtMode ConfState = AddEdtMode.None;
        protected string Imessage = "";
        public string ChldMatri = "";

        //public enum RowMode { Idle, Adding, Editing, Deleting }

        // EnrolCrudBase
        protected RowMode ModeOf(EntityLevel level, Guid rowguid) =>
            GetRowState(level, rowguid) switch
            {
                RowState.AddPending => RowMode.Adding,
                RowState.EditPending => RowMode.Editing,
                RowState.DeletePending => RowMode.Deleting,
                _ => RowMode.Idle
            };

        protected bool AnyDeleting =>
            TiwItems.Any(t => GetRowState(EntityLevel.Tiw, t.Rowguid) == RowState.DeletePending)
            || WflItems.Any(w => GetRowState(EntityLevel.Wfl, w.Rowguid) == RowState.DeletePending);

        protected bool LockedFor(EntityLevel level, Guid rowguid) =>
            (RowOpen || AnyDeleting) && ModeOf(level, rowguid) == RowMode.Idle;

        public GridMode GtieMode = GridMode.None;
        public GridMode GaflMode = GridMode.None;

        protected bool IsBusy => IsLevelBusy(EntityLevel.Tiw);
        protected bool ChildBusy => IsLevelBusy(EntityLevel.Wfl);   // an affiliate row is being added or edited
        protected bool IsTiwEditing(TiewelDto t) =>
            GetRowState(EntityLevel.Tiw, t.Rowguid) is RowState.AddPending or RowState.EditPending;
        protected bool IsWflEditing(TiwaflDto w) =>
            GetRowState(EntityLevel.Wfl, w.Rowguid) is RowState.AddPending or RowState.EditPending;

        // ---- Matricules ----
        protected static string SgpeCode(int ugpe) => ugpe switch
        {
            1 => "1CB",
            2 => "2OP",
            3 => "3CL",
            4 => "4FN",
            5 => "5PA",
            _ => "1CB"
        };

        private static readonly string[] AfiliaLetters = { "T", "T", "C", "P", "E", "G", "F" };

        protected static string AfiliaLetter(int group) =>
            group is >= 1 and <= 6 ? AfiliaLetters[group] : "T";

        protected async Task<string> GenerateMatriculeAsync(string letter)
        {
            var c = Ctx;
            var order = await MordService.GenerateOrdreAsync(
                c.Sorga, c.Ugpe, c.Sgpe, letter, MatriculeGenerationMode.Local, default);
            return $"PV-{c.Sorga}-{c.Sgpe}-{order}{letter}";
        }

        // ---- Person ----
        protected async Task BeginPersonAddAsync(TiewelDto newTiw)
        {
            await StartRowAdd(EntityLevel.Tiw, newTiw, TiwItems, d => SetDraft(EntityLevel.Tiw, d));
            curTiw = newTiw;
            GtieMode = GridMode.TiersAdding;
            SetRowState(EntityLevel.Tiw, newTiw.Rowguid, RowState.AddPending);
        }

        protected Task StartEditTiw(TiewelDto item) =>
            StartRowEdit(EntityLevel.Tiw, item, _edTiwOriginals, d => SetDraft(EntityLevel.Tiw, d));

        // lets a page adjust the person right before it is confirmed (e.g. OlneInsc sets Ihie)
        protected virtual void BeforePersonConfirm(TiewelDto person) { }

        protected async Task ConfirmPerson(TiewelDto person)
        {
            if (ChildBusy)
            {
                Imessage = "Terminez ou annulez l'affilié en cours avant de valider la personne.";
                return;
            }
            Imessage = "";
            BeforePersonConfirm(person);

            if (GetEditState(EntityLevel.Tiw).IsAdd)
            {
                await ConfirmAdd(EntityLevel.Tiw, person, true);
                ConfState = AddEdtMode.AddPConfirmed;
            }
            else
            {
                await ConfirmEdit(EntityLevel.Tiw, person, true);
                ConfState = AddEdtMode.EdtPConfirmed;
            }
            GtieMode = GaflMode = GridMode.None;
        }


        // A person can receive affiliates only once confirmed (it has a stable key)
        protected bool PersonConfirmed =>
            curTiw.Rowguid != Guid.Empty
            && TiwItems.Any(t => t.Rowguid == curTiw.Rowguid)
            && !IsTiwEditing(curTiw);

        protected bool HasStaged => Guard.HasPendingChanges();
        protected bool RowOpen => IsBusy || ChildBusy;     // a row is being added or edited

        // Limit per affiliate type; each page overrides it from its Gpvar data
        protected virtual int AffiliateLimit(int group) => int.MaxValue;

        protected int AffiliateCount(int group) =>
            curTiw.Tiwafls.Count(w => w.Tyafl == group);

        protected bool CanAddAffiliate(int group) =>
            PersonConfirmed && !ChildBusy && AffiliateCount(group) < AffiliateLimit(group);
        // EnrolCrudBase
        protected virtual bool CanAddPerson => !RowOpen; // && TiwItems.Count == 0;   // adjust if several people are allowed
        protected bool CanSaveAll => HasStaged && !RowOpen;
        protected async Task CancelPerson(TiewelDto person)
        {
            if (ChildBusy && GetDraft(EntityLevel.Wfl) is TiwaflDto d
                && WflItems.FirstOrDefault(w => w.Rowguid == d.Rowguid) is { } open)
                await CancelWfl(open);                                 // its draft belongs to this person

            var wasAdd = GetEditState(EntityLevel.Tiw).IsAdd;
            if (wasAdd) await CancelAdd(EntityLevel.Tiw, person);
            else await CancelEdit(EntityLevel.Tiw, person);

            if (wasAdd) WflItems.RemoveAll(w => w.Prowguid == person.Rowguid && w.Id == 0);
            GtieMode = GaflMode = GridMode.None;
        }

        // ---- Affiliates ----
        protected async Task AddChild(int selectedGroup)
        {
            if (selectedGroup < 1) return;
            if (string.IsNullOrEmpty(curTiw.Zmatri))
            {
                Imessage = "Matricule tiers obligatoire";
                return;
            }

            try
            {
                ChldMatri = await GenerateMatriculeAsync(AfiliaLetter(selectedGroup));
            }
            catch (Exception ex)
            {
                ChldMatri = "";
                Imessage = $"Génération du matricule affilié impossible: {ex.Message}";
                return;
            }

            var parent = curTiw;
            var newWfl = new TiwaflDto
            {
                Rowguid = Guid.NewGuid(),
                Prowguid = parent.Rowguid,
                Itiw = parent.Id,                                      // 0 while the person is new
                Tyafl = selectedGroup,
                Zmatri = ChldMatri,
                Irang = NextSeq(WflItems.Where(w => w.Prowguid == parent.Rowguid), p => p.Iui),
                Nom = "",
                Pnom = "",
                Datc = DateTime.Now,
                Eta = 1
            };
            curWfl = newWfl;
            GaflMode = GridMode.AflsAdding;
            await StartRowAdd(EntityLevel.Wfl, newWfl, WflItems, d => SetDraft(EntityLevel.Wfl, d));
            // no curTiw.Tiwafls.Add here: OnLocalCollectionMutated adds it for a new person
        }

        protected async Task StartEditWfl(TiwaflDto item)
        {
            await StartRowEdit(EntityLevel.Wfl, item, _edWflOriginals, d => SetDraft(EntityLevel.Wfl, d));
            curWfl = item;
        }

        protected async Task ConfirmWfl(TiwaflDto item)
        {
            if (GetEditState(EntityLevel.Wfl).IsAdd) await ConfirmAdd(EntityLevel.Wfl, item, true);
            else await ConfirmEdit(EntityLevel.Wfl, item, true);
        }

        protected async Task CancelWfl(TiwaflDto item)
        {
            if (GetEditState(EntityLevel.Wfl).IsAdd) await CancelAdd(EntityLevel.Wfl, item);
            else await CancelEdit(EntityLevel.Wfl, item);
        }

        // ---- Delete (StartRowDelete comes from CompUICrudBase) ----
        // Remove IsRowDeleting if CompUICrudBase already defines it.
        protected bool IsRowDeleting(EntityLevel level, Guid rowguid) =>
            GetEditState(level).DeleteRowguid == rowguid;

        protected Task CancelRowDelete(TiwaflDto a) => CancelDelete(EntityLevel.Wfl, a);

        protected async Task ConfirmRowDelete(TiwaflDto a)
        {
            if (a.Id == 0)                                  // never saved: nothing on the server
            {
                RemoveByRowguid(EntityLevel.Wfl, a.Rowguid);   // also fires OnLocalCollectionMutated
                ResetRowState(EntityLevel.Wfl, a.Rowguid);
                return;
            }
            await ConfirmDelete(EntityLevel.Wfl, a, true);
        }

        // ---- Guard hooks ----
        // Affiliates of a saved person are tracked on their own; those of a new person ride in its insert.
        protected override bool TrackOnItsOwn(EntityLevel level, object entity)
        {
            if (level != EntityLevel.Wfl || entity is not TiwaflDto w) return true;
            var parent = TiwItems.FirstOrDefault(t => t.Rowguid == w.Prowguid) ?? curTiw;
            return parent.Id > 0;
        }

        // Keep curTiw.Tiwafls in step, but only for a new person (the payload needs it; display uses WflItems)
        protected override void OnLocalCollectionMutated(
            EntityLevel level, CollectionMutation mutation, object entity)
        {
            if (level != EntityLevel.Wfl || entity is not TiwaflDto wfl) return;
            var parent = TiwItems.FirstOrDefault(t => t.Rowguid == wfl.Prowguid) ?? curTiw;
            if (parent.Id > 0) return;

            if (mutation == CollectionMutation.Added && !parent.Tiwafls.Any(x => x.Rowguid == wfl.Rowguid))
                parent.Tiwafls.Add(wfl);
            else if (mutation == CollectionMutation.Removed)
                parent.Tiwafls.RemoveAll(x => x.Rowguid == wfl.Rowguid);
        }

        // ---- Validation ----
        private sealed record ValidationItem(EntityLevel Level, ColPrefContext Ctx, object Model, string Title);

        private static string Who(string? nom, string? pnom, string fallback)
        {
            var name = $"{nom} {pnom}".Trim();
            return name.Length == 0 ? fallback : name;
        }

        // Only inserts and updates need checking; a pending delete must not be blocked.
        private bool NeedsCheck(EntityLevel level, Guid rowguid) =>
            GetOpInfo(level, rowguid)?.OpType is PendingOpType.Insert or PendingOpType.Update;

        private bool ShouldValidate(EntityLevel level, object entity, Guid rowguid) =>
            !TrackOnItsOwn(level, entity) || NeedsCheck(level, rowguid);

        private IEnumerable<ValidationItem> BuildValidationItems()
        {
            var c = Ctx;

            foreach (var tiw in TiwItems.Where(t => ShouldValidate(EntityLevel.Tiw, t, t.Rowguid)))
                yield return new(EntityLevel.Tiw,
                    ColumnContexts.Person(c.Ugpe, c.Efrm, c.Stat),
                    EditTarget(EntityLevel.Tiw, tiw),
                    Who(tiw.Nom, tiw.Pnom, "Personne"));

            foreach (var wfl in WflItems.Where(w => ShouldValidate(EntityLevel.Wfl, w, w.Rowguid)))
                yield return new(EntityLevel.Wfl,
                    ColumnContexts.Affiliate(c.Ugpe, wfl.Tyafl, c.Efrm),
                    EditTarget(EntityLevel.Wfl, wfl),
                    $"Affilié {Who(wfl.Nom, wfl.Pnom, "")}".Trim());
        }

        public async Task<List<string>> ValidateForSaveAsync()
        {
            var items = BuildValidationItems().ToList();

            // Required columns, from the saved column preferences
            var problems = await ColValidator.ValidateManyAsync(
                ColReader, Ctx.Idorg,
                items.Select(i => (i.Ctx, i.Model, i.Title)));

            // Business rules (minimum lengths...). Skipped if Validate(level, entity) isn't overridden.
            foreach (var i in items)
                if (!Validate(i.Level, i.Model))
                    problems.Add($"{i.Title} : {Imessage}");

            return problems;
        }

        // ---- Save / cancel everything (OlneInsc calls these; EnrolMenu drives InscTiw) ----
        protected async Task<bool> SaveAllAsync()
        {
            var problems = await ValidateForSaveAsync();
            if (problems.Count > 0)
            {
                MessageService.Show("Enregistrement refusé — " + string.Join(" ; ", problems), ToastType.Warning);
                return false;
            }

            await Guard.FlushAsync();
            MessageService.Show("✅ Saved successfully", ToastType.Success);
            ResetModes();
            return true;
        }

        protected async Task CancelAllAsync()
        {
            await Guard.CancelChanges();
            MessageService.Show("✅ CancelAllChanges successfully", ToastType.Success);
            ResetModes();
        }

        public void ResetModes()
        {
            GtieMode = GaflMode = GridMode.None;
            ConfState = AddEdtMode.None;
            InvokeAsync(StateHasChanged);
        }
    }
}
