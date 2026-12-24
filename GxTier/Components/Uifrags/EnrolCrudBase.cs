using System.Security.Cryptography;

using BlazorBootstrap;

using GxOdShared.GxGuards;

using GxShared.Cols;
using GxShared.Cols.Models;
using GxShared.GxDtos;
using GxShared.Helpers;
using GxShared.Helpers.CrudHelpers;
using GxShared.Sess;

using GxTie.Services;

using Microsoft.AspNetCore.Components;

namespace GxTie.Components.Uifrags
{
    public sealed record EnrolCtx(int Idorg, int Ugpe, int Efrm, int Stat, string Sorga, string Sgpe);

    public abstract class EnrolCrudBase : CompUICrudBase
    {
        protected EnrolCrudBase(IPendingChangesGuard guard) : base(guard) { }

        // ================= Services =================
        [Inject] protected IClientMatriculeOrdreService MordService { get; set; } = default!;
        [Inject] protected IMessageService MessageService { get; set; } = default!;
        [Inject] protected ColumnFormValidator ColValidator { get; set; } = default!;
        [Inject] protected DocHost Docs { get; set; } = default!;

        // ================= What each page must supply =================
        protected abstract EnrolCtx Ctx { get; }
        //protected abstract void ReloadAsync();
        protected abstract IColumnPreferencesReader ColReader { get; }
        protected abstract List<GsgfixDto> DocGroupsAndRules { get; }   // groups (Gvars 3) + rules (Gvars 8)
        protected abstract List<Gpfixe> DocStatuses { get; }

        // ================= Shared state =================
        protected TiewelDto curTiw = new();
        protected TiwaflDto curWfl = new();
        protected AddEdtMode ConfState = AddEdtMode.None;
        protected string Imessage = "";
        public string ChldMatri = "";

        public GridMode GtieMode = GridMode.None;
        public GridMode GaflMode = GridMode.None;

        protected IEnumerable<TiwaflDto> WflShown(int group) =>
            WflItems.Where(w => w.Prowguid == curTiw.Rowguid && (group == 0 || w.Tyafl == group));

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

        protected bool IsBusy => IsLevelBusy(EntityLevel.Tiw);
        protected bool ChildBusy => IsLevelBusy(EntityLevel.Wfl);
        protected bool RowOpen => IsBusy || ChildBusy;
        protected bool HasStaged => Guard.HasPendingChanges();
        protected bool CanSaveAll => HasStaged && !RowOpen;
        protected virtual bool CanAddPerson => !RowOpen;

        protected bool IsTiwEditing(TiewelDto t) =>
            GetRowState(EntityLevel.Tiw, t.Rowguid) is RowState.AddPending or RowState.EditPending;
        protected bool IsWflEditing(TiwaflDto w) =>
            GetRowState(EntityLevel.Wfl, w.Rowguid) is RowState.AddPending or RowState.EditPending;

        // A person can receive affiliates only once confirmed (it has a stable key)
        protected bool PersonConfirmed =>
            curTiw.Rowguid != Guid.Empty
            && TiwItems.Any(t => t.Rowguid == curTiw.Rowguid)
            && !IsTiwEditing(curTiw);

        // ================= Matricules =================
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

        // ================= Person =================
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

        protected async Task CancelPerson(TiewelDto person)
        {
            if (ChildBusy && GetDraft(EntityLevel.Wfl) is TiwaflDto d
                && WflItems.FirstOrDefault(w => w.Rowguid == d.Rowguid) is { } open)
                await CancelWfl(open);                              // its draft belongs to this person

            var wasAdd = GetEditState(EntityLevel.Tiw).IsAdd;
            if (wasAdd) await CancelAdd(EntityLevel.Tiw, person);
            else await CancelEdit(EntityLevel.Tiw, person);

            if (wasAdd) WflItems.RemoveAll(w => w.Prowguid == person.Rowguid && w.Id == 0);
            GtieMode = GaflMode = GridMode.None;
        }

        // ================= Affiliates =================
        // Limit per affiliate type; each page overrides it from its Gpvar data
        protected virtual int AffiliateLimit(int group) => int.MaxValue;

        protected int AffiliateCount(int group) =>
            WflItems.Count(w => w.Prowguid == curTiw.Rowguid && w.Tyafl == group);

        protected bool CanAddAffiliate(int group) =>
            PersonConfirmed && !ChildBusy && AffiliateCount(group) < AffiliateLimit(group);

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
                Itiw = parent.Id,                                   // 0 while the person is new
                Tyafl = selectedGroup,
                Zmatri = ChldMatri,
                Irang = NextSeq(WflItems.Where(w => w.Prowguid == parent.Rowguid), p => p.Iui),
                Nom = "",
                Pnom = "",
                Datc = DateTime.Now,
                //Istep = 1,
                Eta = 1
            };
            curWfl = newWfl;
            curTiw.Tiwafls.Add(curWfl);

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
            var draft = GetDraft(EntityLevel.Wfl) as TiwaflDto ?? item;

            if (string.IsNullOrWhiteSpace(draft.Nom))
            {
                MessageService.Show("Le nom de l'affilié est obligatoire.", ToastType.Warning);
                return;
            }

            if (GetEditState(EntityLevel.Wfl).IsAdd) await ConfirmAdd(EntityLevel.Wfl, draft, true);
            else await ConfirmEdit(EntityLevel.Wfl, draft, true);
        }

        protected async Task CancelWfl(TiwaflDto item)
        {
            if (GetEditState(EntityLevel.Wfl).IsAdd) await CancelAdd(EntityLevel.Wfl, item);
            else await CancelEdit(EntityLevel.Wfl, item);
        }

        // ---- Delete (StartRowDelete comes from CompUICrudBase) ----
        protected bool IsRowDeleting(EntityLevel level, Guid rowguid) =>
            GetEditState(level).DeleteRowguid == rowguid;

        protected Task CancelRowDelete(TiwaflDto a) => CancelDelete(EntityLevel.Wfl, a);

        protected async Task ConfirmRowDelete(TiwaflDto a)
        {
            if (a.Id == 0)                                          // never saved: nothing on the server
            {
                RemoveByRowguid(EntityLevel.Wfl, a.Rowguid);        // also fires OnLocalCollectionMutated
                await Guard.CancelTrackAsync(a.Rowguid, PendingOpType.Insert);   // item.Rowguid for row
                ResetRowState(EntityLevel.Wfl, a.Rowguid);
                return;
            }
            await ConfirmDelete(EntityLevel.Wfl, a, true);
        }

        // ================= Guard hooks // EnrolCrudBase : CompUICrudBase
        // EnrolCrudBase : CompUICrudBase
        // EnrolCrudBase
        protected override async Task OnBundledWithParentAsync(EntityLevel level, object entity, bool isNew)
        {
            if (level != EntityLevel.Wfl) return;

            var aff = (TiwaflDto)entity;
            if (curTiw is null || curTiw.Rowguid != aff.Prowguid) return;   // not the current person
            curTiw.Tiwafls.Clear();        // drop the blank placeholder
            curTiw.Tiwafls.Add(aff);       // the affiliate with the user's values
            Guard.NotifyChanged();
            var key = MLEntityKeyHelper.GetKey(curTiw, EntityLevel.Tiw);
            //await Guard.TrackUpdate("Tiewel", key, curTiw);
        }
        //protected override bool TrackOnItsOwn(EntityLevel level, object entity)
        //{
        //    if (level != EntityLevel.Wfl) return true;

        //    var personGuid = ((TiwaflDto)entity).Prowguid;
        //    if (personGuid == Guid.Empty) return true;   // no parent known: track on its own

        //    var r = GetPendingOpType(EntityLevel.Tiw, personGuid ?? Guid.Empty) != PendingOpType.Insert;
        //    Console.WriteLine($"Track {level} parent={personGuid} => {r}");
        //    return r;
        //}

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

        // ================= Documents =================
        // Rules the DocHost applies (the host itself lives in GxShared.Sess)
        protected bool DocReady(TiwaflDto? w) =>
            PersonConfirmed && (w is null || (WflItems.Any(x => x.Rowguid == w.Rowguid) && !IsWflEditing(w)));
        protected bool DocCanAdd(TiwaflDto? w) => !RowOpen && DocReady(w);

        //protected void InitDocs()
        //{
        //    Docs.Init(Ctx.Idorg, DocGroupsAndRules, DocStatuses);
        //    Docs.ReadyFn = DocReady;
        //    Docs.CanAddFn = DocCanAdd;
        //}
        protected virtual void InitDocs()
        {
            Docs.Init(Ctx.Idorg, DocGroupsAndRules, DocStatuses);
            Docs.ReadyFn = DocReady;
            Docs.CanAddFn = DocCanAdd;
        }
        protected override void OnParametersSet()
        {
            base.OnParametersSet();
            InitDocs();
        }

        // ---- Owner contexts: the destination is fixed here, pages never choose it ----
        // Institution: the owner is the organization itself (Isoc = Ctx.Idorg)
        protected GadocOwnerContext InstitutionDocCtx() =>
            Docs.OwnerCtx(GadocDestination.Institution, Ctx.Idorg);

        // Candidate person (Itiw)
        protected GadocOwnerContext PersonDocCtx(TiewelDto p) =>
            Docs.OwnerCtx(GadocDestination.CandidatePerson, p);

        // Candidate affiliate (Iwfl)
        protected GadocOwnerContext AffiliateDocCtx(TiwaflDto w) =>
            Docs.OwnerCtx(GadocDestination.CandidateAffiliate, w);

        // An institution document only needs the organization, not a confirmed person
        protected bool InstitutionDocCanAdd => Docs.CanAddOrg(Ctx.Idorg);

        // Row lifecycle (kept: delete only after a compile check shows nothing uses them)
        private readonly Dictionary<Guid, GadocDto> _edDocOriginals = new();

        protected Task AddDoc(GadocDto newDoc) =>
            StartRowAdd(EntityLevel.Doc, newDoc, DocItems, d => SetDraft(EntityLevel.Doc, d));

        protected Task StartEditDoc(GadocDto item) =>
            StartRowEdit(EntityLevel.Doc, item, _edDocOriginals, d => SetDraft(EntityLevel.Doc, d));

        protected async Task ConfirmDoc(GadocDto item)
        {
            var draft = GetDraft(EntityLevel.Doc) as GadocDto ?? item;

            if (GetEditState(EntityLevel.Doc).IsAdd)
            {
                draft.Xadd1 = 0;
                await ConfirmAdd(EntityLevel.Doc, draft, true);
            }
            else
            {
                draft.Xedt1 = 1;
                await ConfirmEdit(EntityLevel.Doc, draft, true);
            }
        }

        protected async Task CancelDoc(GadocDto item)
        {
            if (GetEditState(EntityLevel.Doc).IsAdd)
            {
                await CancelAdd(EntityLevel.Doc, item);
                DocItems.RemoveAll(d => d.Rowguid == item.Rowguid && d.Id == 0);
            }
            else await CancelEdit(EntityLevel.Doc, item);
        }

        protected Task StartDocDelete(GadocDto item) =>
            StartRowDelete(EntityLevel.Doc, item.Rowguid);

        protected async Task ConfirmDocDelete(GadocDto item)
        {
            if (item.Id == 0)                                       // never saved: nothing on the server
            {
                RemoveByRowguid(EntityLevel.Doc, item.Rowguid);
                await Guard.CancelTrackAsync(item.Rowguid, PendingOpType.Insert);   // item.Rowguid for docs
                ResetRowState(EntityLevel.Doc, item.Rowguid);
                return;
            }
            await ConfirmDelete(EntityLevel.Doc, item, true);
        }

        protected Task CancelDocDelete(GadocDto item) =>
            CancelDelete(EntityLevel.Doc, item);

        // ================= Validation =================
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
        protected override bool TrackOnItsOwn(EntityLevel level, object entity)
        {
            if (entity is not TiwaflDto aff) return true;
            var parent = TiwItems.FirstOrDefault(t => t.Rowguid == aff.Prowguid);
            var own = parent is null || parent.Id > 0;
            Console.WriteLine($"Wfl {aff.Rowguid}: parentFound={parent is not null}, parentId={parent?.Id}, own={own}");
            return own;
        }
        public async Task<List<string>> ValidateForSaveAsync()
        {
            var items = BuildValidationItems().ToList();

            var problems = await ColValidator.ValidateManyAsync(
                ColReader, Ctx.Idorg,
                items.Select(i => (i.Ctx, i.Model, i.Title)));

            foreach (var i in items)
                if (!Validate(i.Level, i.Model))
                    problems.Add($"{i.Title} : {Imessage}");

            return problems;
        }

        // ================= Save / cancel everything =================
        protected async Task<bool> SaveAllAsync()
        {
            var problems = await ValidateForSaveAsync();
            try
            {
                if (problems.Count > 0)
                {
                    MessageService.Show("Enregistrement refusé — " + string.Join(" ; ", problems), ToastType.Warning);
                    return false;
                }

                await Guard.FlushAsync();
                _rowOpInfoByRow.Clear();
                _rowPendingOpTypeByRow.Clear();
                ReloadAsync();   // protected abstract Task: each page re-reads its lists
                                 //await Guard.FlushAsync();
                MessageService.Show("✅ Saved successfully", ToastType.Success);
                ResetModes();
                return true;
            }
            catch (Exception ex)
            {
                MessageService.Show($"Enregistrement échoué : {ex.Message}", ToastType.Warning);
                return false;
            }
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
