// Keep your existing using directives at the top.
using BlazorBootstrap;

using GxOdShared.GxGuards;
using GxOdShared.GxCrudBase;

using GxShared.Cols;
using GxShared.Cols.Models;
using GxShared.GxDtos;
using GxShared.Helpers;
using GxShared.Sess;

using GxTie.Services;

using Microsoft.AspNetCore.Components;

// Keep your existing using directives at the top.
namespace GxTie.Components.Uifrags
{
    public sealed record EnrolCtx(int Idorg, int Ugpe, int Efrm, int Stat, string Sorga, string Sgpe);

    public abstract class EnrolCrudBase<TPer, TAff> : CompUICrudBase
        where TPer : class, IEnrolPerson<TAff>, new()
        where TAff : class, IEnrolAffiliate, new()
    {
        protected EnrolCrudBase(IPendingChangesGuard guard) : base(guard) { }

        [Inject] protected IClientMatriculeOrdreService MordService { get; set; } = default!;
        [Inject] protected IMessageService MessageService { get; set; } = default!;
        [Inject] protected ColumnFormValidator ColValidator { get; set; } = default!;
        [Inject] protected DocHost Docs { get; set; } = default!;

        // ================= What differs between the two table pairs =================
        protected abstract EntityLevel PLevel { get; }
        protected abstract EntityLevel CLevel { get; }
        protected abstract List<TPer> People { get; }
        protected abstract List<TAff> Affiliates { get; }
        protected abstract Dictionary<Guid, TPer> PersonOriginals { get; }
        protected abstract Dictionary<Guid, TAff> AffiliateOriginals { get; }
        protected abstract ColPrefContext PersonColumns(EnrolCtx c);
        protected abstract ColPrefContext AffiliateColumns(EnrolCtx c, TAff a);
        protected abstract GadocOwnerContext PersonDocCtx(TPer p);
        protected abstract GadocOwnerContext AffiliateDocCtx(TAff a);

        // ================= What each page supplies =================
        protected abstract EnrolCtx Ctx { get; }
        protected abstract IColumnPreferencesReader ColReader { get; }
        protected abstract List<GsgfixDto> DocGroupsAndRules { get; }
        protected abstract List<Gpfixe> DocStatuses { get; }

        // ================= Shared state =================
        protected TPer curTiw = new();
        protected TAff curWfl = new();
        protected AddEdtMode ConfState = AddEdtMode.None;
        protected string Imessage = "";
        public string ChldMatri = "";
        public GridMode GtieMode = GridMode.None;
        public GridMode GaflMode = GridMode.None;

        protected IEnumerable<TAff> WflShown(int group) =>
            Affiliates.Where(w => w.Prowguid == curTiw.Rowguid && (group == 0 || w.Tyafl == group));

        protected RowMode ModeOf(EntityLevel level, Guid rowguid) =>
            GetRowState(level, rowguid) switch
            {
                RowState.AddPending => RowMode.Adding,
                RowState.EditPending => RowMode.Editing,
                RowState.DeletePending => RowMode.Deleting,
                _ => RowMode.Idle
            };

        protected bool AnyDeleting =>
            People.Any(t => GetRowState(PLevel, t.Rowguid) == RowState.DeletePending)
            || Affiliates.Any(w => GetRowState(CLevel, w.Rowguid) == RowState.DeletePending);

        protected bool LockedFor(EntityLevel level, Guid rowguid) =>
            (RowOpen || AnyDeleting) && ModeOf(level, rowguid) == RowMode.Idle;

        protected bool IsBusy => IsLevelBusy(PLevel);
        protected bool ChildBusy => IsLevelBusy(CLevel);
        protected bool RowOpen => IsBusy || ChildBusy;
        protected bool HasStaged => Guard.HasPendingChanges();
        protected bool CanSaveAll => HasStaged && !RowOpen;
        protected virtual bool CanAddPerson => !RowOpen;

        protected bool IsPersonEditing(TPer t) =>
            GetRowState(PLevel, t.Rowguid) is RowState.AddPending or RowState.EditPending;
        protected bool IsAffiliateEditing(TAff w) =>
            GetRowState(CLevel, w.Rowguid) is RowState.AddPending or RowState.EditPending;

        protected bool PersonConfirmed =>
            curTiw.Rowguid != Guid.Empty
            && People.Any(t => t.Rowguid == curTiw.Rowguid)
            && !IsPersonEditing(curTiw);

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
        protected async Task BeginPersonAddAsync(TPer newTiw)
        {
            await StartRowAdd(PLevel, newTiw, People, d => SetDraft(PLevel, d));
            curTiw = newTiw;
            GtieMode = GridMode.TiersAdding;
            SetRowState(PLevel, newTiw.Rowguid, RowState.AddPending);
        }

        protected Task StartEditTiw(TPer item) =>
            StartRowEdit(PLevel, item, PersonOriginals, d => SetDraft(PLevel, d));

        protected virtual void BeforePersonConfirm(TPer person) { }

        protected async Task ConfirmPerson(TPer person)
        {
            if (ChildBusy)
            {
                Imessage = "Terminez ou annulez l'affilié en cours avant de valider la personne.";
                return;
            }
            Imessage = "";
            BeforePersonConfirm(person);

            if (GetEditState(PLevel).IsAdd)
            {
                await ConfirmAdd(PLevel, person, true);
                ConfState = AddEdtMode.AddPConfirmed;
            }
            else
            {
                await ConfirmEdit(PLevel, person, true);
                ConfState = AddEdtMode.EdtPConfirmed;
            }
            GtieMode = GaflMode = GridMode.None;
        }

        protected async Task CancelPerson(TPer person)
        {
            if (ChildBusy && GetDraft(CLevel) is TAff d
                && Affiliates.FirstOrDefault(w => w.Rowguid == d.Rowguid) is { } open)
                await CancelWfl(open);

            var wasAdd = GetEditState(PLevel).IsAdd;
            if (wasAdd) await CancelAdd(PLevel, person);
            else await CancelEdit(PLevel, person);

            if (wasAdd) Affiliates.RemoveAll(w => w.Prowguid == person.Rowguid && w.Id == 0);
            GtieMode = GaflMode = GridMode.None;
        }

        protected async Task ConfirmPersonDeleteAsync(TPer p)
        {
            foreach (var w in Affiliates.Where(w => w.Prowguid == p.Rowguid).ToList())
                await ConfirmRowDelete(w);
            if (p.Id == 0)                                   // never saved
            {
                await Guard.CancelTrackAsync(p.Rowguid, PendingOpType.Insert);
                RemoveByRowguid(PLevel, p.Rowguid);
                ResetRowState(PLevel, p.Rowguid);
            }
            else await ConfirmDelete(PLevel, p, true);

            if (curTiw.Rowguid == p.Rowguid)
                curTiw = People.FirstOrDefault() ?? new();
        }

        // ================= Affiliates =================
        protected virtual int AffiliateLimit(int group) => int.MaxValue;

        protected int AffiliateCount(int group) =>
            Affiliates.Count(w => w.Prowguid == curTiw.Rowguid && w.Tyafl == group);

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
            var newWfl = new TAff
            {
                Rowguid = Guid.NewGuid(),
                Prowguid = parent.Rowguid,
                ParentId = parent.Id,
                Tyafl = selectedGroup,
                Zmatri = ChldMatri,
                Irang = NextSeq(Affiliates.Where(w => w.Prowguid == parent.Rowguid), p => p.Iui),
                Nom = "",
                Pnom = "",
                Datc = DateTime.Now,
                Eta = 1
            };
            curWfl = newWfl;
            parent.Afls.Add(newWfl);

            GaflMode = GridMode.AflsAdding;
            await StartRowAdd(CLevel, newWfl, Affiliates, d => SetDraft(CLevel, d));
        }

        protected async Task StartEditWfl(TAff item)
        {
            await StartRowEdit(CLevel, item, AffiliateOriginals, d => SetDraft(CLevel, d));
            curWfl = item;
        }

        protected async Task ConfirmWfl(TAff item)
        {
            var draft = GetDraft(CLevel) as TAff ?? item;

            if (string.IsNullOrWhiteSpace(draft.Nom))
            {
                MessageService.Show("Le nom de l'affilié est obligatoire.", ToastType.Warning);
                return;
            }

            if (GetEditState(CLevel).IsAdd) await ConfirmAdd(CLevel, draft, true);
            else await ConfirmEdit(CLevel, draft, true);
        }

        protected async Task CancelWfl(TAff item)
        {
            if (GetEditState(CLevel).IsAdd)
            {
                await CancelAdd(CLevel, item);
                // the base rollback does not tell us, so detach the cancelled affiliate here
                foreach (var p in People.Where(p => p.Rowguid == item.Prowguid))
                    p.Afls.RemoveAll(a => a.Rowguid == item.Rowguid);
            }
            else await CancelEdit(CLevel, item);
        }

        protected bool IsRowDeleting(EntityLevel level, Guid rowguid) =>
            GetEditState(level).DeleteRowguid == rowguid;

        protected Task CancelRowDelete(TAff a) => CancelDelete(CLevel, a);

        protected async Task ConfirmRowDelete(TAff a)
        {
            if (a.Id == 0)                                   // never saved
            {
                RemoveFromLocalCollection(CLevel, a);        // also detaches it from the parent
                await Guard.CancelTrackAsync(a.Rowguid, PendingOpType.Insert);
                ResetRowState(CLevel, a.Rowguid);
                return;
            }
            await ConfirmDelete(CLevel, a, true);
        }

        // ================= Guard hooks =================
        protected override Task OnBundledWithParentAsync(EntityLevel level, object entity, bool isNew)
        {
            if (level != CLevel || entity is not TAff aff || curTiw.Rowguid != aff.Prowguid)
                return Task.CompletedTask;

            // replace the blank placeholder of this affiliate, keep the others
            curTiw.Afls.RemoveAll(a => a.Rowguid == aff.Rowguid);
            curTiw.Afls.Add(aff);
            Guard.NotifyChanged();
            return Task.CompletedTask;
        }

        protected override bool TrackOnItsOwn(EntityLevel level, object entity)
        {
            if (entity is not TAff aff) return true;
            var parent = People.FirstOrDefault(t => t.Rowguid == aff.Prowguid);
            return parent is null || parent.Id > 0;
        }

        protected override void OnLocalCollectionMutated(
            EntityLevel level, CollectionMutation mutation, object entity)
        {
            if (level != CLevel || entity is not TAff wfl) return;
            var parent = People.FirstOrDefault(t => t.Rowguid == wfl.Prowguid) ?? curTiw;
            if (parent.Id > 0) return;

            if (mutation == CollectionMutation.Added && !parent.Afls.Any(x => x.Rowguid == wfl.Rowguid))
                parent.Afls.Add(wfl);
            else if (mutation == CollectionMutation.Removed)
                parent.Afls.RemoveAll(x => x.Rowguid == wfl.Rowguid);
        }

        // Cancel must restore the saved original, not the draft
        protected override void RestoreOriginalGridItem(EntityLevel level, object entity)
        {
            if (level == PLevel && entity is TPer p && PersonOriginals.TryGetValue(p.Rowguid, out var po))
                CopyPropertiesWithRules(p, po);
            else if (level == CLevel && entity is TAff a && AffiliateOriginals.TryGetValue(a.Rowguid, out var ao))
                CopyPropertiesWithRules(a, ao);
            else if (level != PLevel && level != CLevel)
                base.RestoreOriginalGridItem(level, entity);
        }

        // ================= Documents =================
        protected bool DocReady(TAff? w) =>
            PersonConfirmed && (w is null || (Affiliates.Any(x => x.Rowguid == w.Rowguid) && !IsAffiliateEditing(w)));
        protected bool DocCanAdd(TAff? w) => !RowOpen && DocReady(w);

        protected virtual void InitDocs()
        {
            Docs.Init(Ctx.Idorg, DocGroupsAndRules, DocStatuses);
            Docs.ReadyFn = w => DocReady((TAff?)w);
            Docs.CanAddFn = w => DocCanAdd((TAff?)w);
        }

        protected override void OnParametersSet()
        {
            base.OnParametersSet();
            InitDocs();
        }

        protected GadocOwnerContext InstitutionDocCtx() =>
            Docs.OwnerCtx(GadocDestination.Institution, Ctx.Idorg);

        protected bool InstitutionDocCanAdd => Docs.CanAddOrg(Ctx.Idorg);

        protected Task AddDoc(GadocDto newDoc) =>
            StartRowAdd(EntityLevel.Doc, newDoc, DocItems, d => SetDraft(EntityLevel.Doc, d));

        protected Task StartEditDoc(GadocDto item) =>
            StartRowEdit(EntityLevel.Doc, item, _edDocOriginals, d => SetDraft(EntityLevel.Doc, d));

        // null = accepted; otherwise the reason the document is refused
        protected virtual string? DocRefusal(GadocDto draft) => null;
        // doc required
        // ================= Required documents =================
        // rules that must be satisfied for this owner (default: none, so other pages are unchanged)
        protected virtual IEnumerable<GsgfixDto> RequiredDocRules(GadocOwnerContext owner) =>
            Enumerable.Empty<GsgfixDto>();

        // true when a staged or saved, non-deleted document of this rule exists for the owner
        protected virtual bool OwnerHasDoc(GadocOwnerContext owner, GsgfixDto rule) => true;

        // only brand-new people are checked: saved ones may not have their documents loaded
        protected virtual bool RequireDocsFor(EntityLevel level, Guid rowguid) =>
            GetOpInfo(level, rowguid)?.OpType == PendingOpType.Insert;

        protected async Task ConfirmDoc(GadocDto item)
        {
            var draft = GetDraft(EntityLevel.Doc) as GadocDto ?? item;

            if (DocRefusal(draft) is { } refus)
            {
                Imessage = refus;
                MessageService.Show(refus, ToastType.Warning);
                return;                                   // row stays pending, the user can fix it
            }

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
            if (item.Id == 0)
            {
                RemoveByRowguid(EntityLevel.Doc, item.Rowguid);
                await Guard.CancelTrackAsync(item.Rowguid, PendingOpType.Insert);
                ResetRowState(EntityLevel.Doc, item.Rowguid);
                return;
            }
            await ConfirmDelete(EntityLevel.Doc, item, true);
        }

        protected Task CancelDocDelete(GadocDto item) => CancelDelete(EntityLevel.Doc, item);

        // ================= Validation =================
        private sealed record ValidationItem(EntityLevel Level, ColPrefContext Ctx, object Model, string Title);

        private static string Who(string? nom, string? pnom, string fallback)
        {
            var name = $"{nom} {pnom}".Trim();
            return name.Length == 0 ? fallback : name;
        }

        private bool NeedsCheck(EntityLevel level, Guid rowguid) =>
            GetOpInfo(level, rowguid)?.OpType is PendingOpType.Insert or PendingOpType.Update;

        private bool ShouldValidate(EntityLevel level, object entity, Guid rowguid) =>
            !TrackOnItsOwn(level, entity) || NeedsCheck(level, rowguid);

        private IEnumerable<ValidationItem> BuildValidationItems()
        {
            var c = Ctx;

            foreach (var tiw in People.Where(t => ShouldValidate(PLevel, t, t.Rowguid)))
                yield return new(PLevel, PersonColumns(c), EditTarget(PLevel, tiw),
                    Who(tiw.Nom, tiw.Pnom, "Personne"));

            foreach (var wfl in Affiliates.Where(w => ShouldValidate(CLevel, w, w.Rowguid)))
                yield return new(CLevel, AffiliateColumns(c, wfl), EditTarget(CLevel, wfl),
                    $"Affilié {Who(wfl.Nom, wfl.Pnom, "")}".Trim());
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

            problems.AddRange(MissingRequiredDocs());
            return problems;
        }
        // every rule that can apply to this owner, required or not
        protected virtual IEnumerable<GsgfixDto> OwnerRules(GadocOwnerContext owner) => Enumerable.Empty<GsgfixDto>();
        protected virtual bool IsRequired(GsgfixDto rule) => false;
        protected virtual IEnumerable<GadocDto> LiveDocs(Guid ownerRowguid) => Enumerable.Empty<GadocDto>();
        protected virtual GsgfixDto? RuleOf(GadocDto doc) => null;
        protected virtual bool HasFile(GadocDto doc) => true;

        private void CheckOwnerDocs(GadocOwnerContext ctx, Guid rowguid, string who, List<string> problems)
        {
            var rules = OwnerRules(ctx).ToList();
            var docs = LiveDocs(rowguid).ToList();

            foreach (var rule in rules.Where(IsRequired))                     // must have it
            {
                var mine = docs.Where(d => RuleOf(d)?.Xseq == rule.Xseq).ToList();
                if (mine.Count == 0)
                    problems.Add($"{who} : document « {rule.Liba} » manquant");
                else if (rule.Jtyp == 1 && !mine.Any(HasFile))
                    problems.Add($"{who} : fichier manquant pour « {rule.Liba} »");
            }
            foreach (var d in docs) // must not have it
            {
                var r = RuleOf(d);

                if (r is null || !IsRequired(r))
                    problems.Add($"{who} : document « {r?.Liba ?? "?"} » non requis");
            }
            //foreach (var d in docs)                                           // must not have it
            //    if (RuleOf(d) is not { } r || !IsRequired(r))
            //        problems.Add($"{who} : document « {r?.Liba ?? "?"} » non requis");
        }

        public List<string> MissingRequiredDocs()
        {
            var problems = new List<string>();
            foreach (var p in People.Where(p => RequireDocsFor(PLevel, p.Rowguid)))
            {
                CheckOwnerDocs(PersonDocCtx(p), p.Rowguid, Who(p.Nom, p.Pnom, "Personne"), problems);
                foreach (var a in Affiliates.Where(w => w.Prowguid == p.Rowguid))
                    CheckOwnerDocs(AffiliateDocCtx(a), a.Rowguid,
                        $"Affilié {Who(a.Nom, a.Pnom, "")} ({Who(p.Nom, p.Pnom, "")})", problems);
            }
            return problems;
        }

        //public List<string> MissingRequiredDocs()
        //{
        //    var missing = new List<string>();

        //    foreach (var p in People.Where(p => RequireDocsFor(PLevel, p.Rowguid)))
        //    {
        //        var pctx = PersonDocCtx(p);
        //        foreach (var rule in RequiredDocRules(pctx).Where(r => !OwnerHasDoc(pctx, r)))
        //            missing.Add($"{Who(p.Nom, p.Pnom, "Personne")} : document « {rule.Liba} » manquant");

        //        foreach (var a in Affiliates.Where(w => w.Prowguid == p.Rowguid))
        //        {
        //            var actx = AffiliateDocCtx(a);
        //            foreach (var rule in RequiredDocRules(actx).Where(r => !OwnerHasDoc(actx, r)))
        //                missing.Add($"Affilié {Who(a.Nom, a.Pnom, "")} ({Who(p.Nom, p.Pnom, "")}) : document « {rule.Liba} » manquant");
        //        }
        //    }
        //    return missing;
        //}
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
                await ReloadAsync();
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