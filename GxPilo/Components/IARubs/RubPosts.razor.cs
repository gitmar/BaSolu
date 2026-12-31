// Keep your existing namespace line here.
using BlazorBootstrap;

using GxOdShared.GxCrudBase;
using GxOdShared.GxGuards;

using GxPilo.Components;

using GxShared.GxDtos;
using GxShared.Helpers;
using GxShared.Others;
using GxShared.Sess;
using GxPilo.Components.Uifrags;

using Microsoft.AspNetCore.Components;

namespace GxPilo.Components.IARubs
{

    public partial class RubPosts : PrubCrudBase
    {
        public RubPosts(IPendingChangesGuard guard) : base(guard)
        {
            IMyDom = 0;
            IMyGtie = 0;
        }

        //[Parameter] public List<PlngenDto> orgPlns { get; set; } = new();
        //[Parameter] public List<Gtabl> ensTbls { get; set; } = new();

        //private const int IMyGpln = 4, IMyGtie = 0;     // organigramme
        //private int IMyDom, IMyVue = 1;
        private bool CanOpenMGrid;

        private List<Gpfixe> LsFixes = new(), LsDoms = new(), LsVues = new();
        private List<Gplan> LsPlans = new();
        private PlngenDto? curPlan;
        private PlngenDto? curSchm;
        private RubhieDto? curHie;
        private Modal rHieModal = default!, pSchmModal = default!;

        private PlngenDto draftPln => (_draftPln as PlngenDto)!;
        private RubhieDto draftHie => (_draftHie as RubhieDto)!;

        //private bool AnyOpen => IsLevelBusy(EntityLevel.Plan) || IsLevelBusy(EntityLevel.Hie);
        private IEnumerable<Gpfixe> Etats => LsFixes.Where(f => f.Gvars == 32 && f.Itb == 1 && f.Elea != 0);
        //private Orgaschem? myogch;
        private string? EtatLabel(int? v) => Etats.FirstOrDefault(f => f.Elea == v)?.Liba;
        private IEnumerable<Gplan> GeoPlans =>
            LsPlans.Where(p => p.Ptyp == IMyGpln && p.Todom == IMyDom && p.Styp == 2);
        // ======= implementation for PrubCrudBase

        // 1. plan type this page works on (Ech = 2)
        protected override int IMyGpln => 4;                 // replace with the Ptyp of your post plans

        // 2. page-specific lists, called once by the base OnInitializedAsync
        //    LsFixes, LsVues and _lgcdu are already filled by the base at this point
        protected override void OnParentData()
        {
            // example: LsDoms = LsFixes.Where(f => f.Gvars == 36 && f.Itb == 4 && f.Gp1 == 3 && f.Elea != 0).ToList();
        }

        // 3. defaults for a new rubrique, called by the base StartRubNew
        protected override void InitRub(RubvarDto rub)
        {
            rub.Vgpe = 4;                                    // replace with the Vgpe of posts
            rub.Dgpe = 4;                                    // replace with the Dgpe of posts
        }
        // ================= Lifecycle and lists =================
        protected override void OnInitialized()
        {
            isLoading = true;
            try
            {
                if (toChild is null || curOrga is null) { Imessage = "Données parent manquantes."; return; }
                if (!toChild.isAuthenticated) { Imessage = "CONNEXION, Utilisateur non authentifie"; return; }

                LsFixes = toChild.LsFixes;
                LsDoms = LsFixes.Where(f => f.Gvars == 36 && f.Itb == 2 && f.Gp1 == 4 && f.Elea != 0).ToList();
                LsVues = LsFixes.Where(f => f.Gvars == 36 && f.Itb == 4 && f.Gp1 == 4 && f.Elea != 0).ToList();
                LsPlans = toChild.LsPlans;
            }
            finally
            {
                isLoading = false;
            }
        }

        private void RebuildPlans() =>
            PlanItems = orgPlns.Where(p => p.Ptyp == IMyGpln && p.Todom == IMyDom
                                        && p.Toatr == 0).ToList();

        private Task OuvreMGrid()
        {
            CanOpenMGrid = IMyDom != 0;
            if (CanOpenMGrid) RebuildPlans();
            return Task.CompletedTask;
        }

        private PlngenDto? ParentOf(RubhieDto h) =>
            orgPlns.FirstOrDefault(p => p.Rubhies.Any(x => x.Rowguid == h.Rowguid))
            ?? orgPlns.FirstOrDefault(p => p.Rowguid == h.Prowguid);

        // The base list must hold the row we act on
        private void Focus(RubhieDto h)
        {
            curPlan = ParentOf(h) ?? curPlan;
            curHie = h;
            HieItems = curPlan?.Rubhies.ToList() ?? new();
        }

        private Task On(RubhieDto h, Func<Task> action) { Focus(h); return action(); }

        private Task OnPlnRowClick(GridRowEventArgs<PlngenDto> a) { curPlan = a.Item; return Task.CompletedTask; }
        private Task OnHieRowClick(GridRowEventArgs<RubhieDto> a) { curHie = a.Item; return Task.CompletedTask; }

        // ================= Add =================
        private async Task BeginNewAsync(EntityLevel level, Guid rowguid, object draft)
        {
            BeginAdd(level, rowguid, draft);
            BumpRenderKey(level);
            await InvokeAsync(StateHasChanged);
        }

        private async Task StartPlnNew()
        {
            if (IsLevelBusy(EntityLevel.Plan)) return;
            var row = new PlngenDto
            {
                Rowguid = Guid.NewGuid(),
                Idorg = curOrga.Idorg,
                Iui = NextSeq(PlanItems, p => p.Iui),
                Ptyp = IMyGpln,
                Todom = IMyDom,
                Totyp = IMyGtie,
                Toatr = 0,
                Liba = "",
                Abg = "",
                Fpsrc = "",
                Fpexe = "",
                Fpisrc = 0,
                Styp = 0,
                Eta = 1,
                Xadd1 = -1,
                Xedt1 = 0
            };
            orgPlns.Add(row);
            RebuildPlans();
            curPlan = row;
            await BeginNewAsync(EntityLevel.Plan, row.Rowguid, DeepClone(row));
        }

        private async Task StartHieNew(PlngenDto plan)
        {
            if (IsLevelBusy(EntityLevel.Hie)) return;
            if (IsRowPending(EntityLevel.Plan, plan.Rowguid)) { Imessage = "Validez d'abord le plan."; return; }

            var row = new RubhieDto
            {
                Rowguid = Guid.NewGuid(),
                Prowguid = plan.Rowguid,
                Idorg = plan.Idorg,
                Ipln = plan.Id,
                Vgpe = 5,
                //Dgpe = IRubDom, //1session2toujours4ouvert
                Scdrub = "",
                Iui = NextSeq(plan.Rubhies, h => h.Iui),
                Torub = 0,
                Utyp = 2,
                Ustyp = 0,
                Liba = "",
                Abg = "",
                Frsrc = "",
                Frexe = "",
                Frisrc = 0,
                Eaut = 0,
                Atyp = 3,
                Eta = 1,
                Xadd1 = -1,
                Xedt1 = 0
            };
            plan.Rubhies.Add(row);
            Focus(row);
            await BeginNewAsync(EntityLevel.Hie, row.Rowguid, DeepClone(row));
        }

        // ================= Edit =================
        private Task StartPlnEdit(PlngenDto item) => item.Id == 0
            ? Task.CompletedTask
            : StartRowEdit(EntityLevel.Plan, item, _edPlnOriginals, d => SetDraft(EntityLevel.Plan, d));

        private async Task StartHieEdit(RubhieDto item)
        {
            if (item.Id == 0) { Imessage = "Enregistrez d'abord la division."; return; }
            await StartRowEdit(EntityLevel.Hie, item, _edHieOriginals, d =>
            {
                d.Xedt1 = -1;                       // on the draft, so Cancel stays clean
                if (d.Iele is int n && n != 0) d.Iui = n;
                SetDraft(EntityLevel.Hie, d);
            });
        }

        // Edit the division in the window, then confirm or cancel on the row
        private async Task ShowHieDetails(RubhieDto item)
        {
            var open = IsRowPending(EntityLevel.Hie, item.Rowguid);
            if (item.Id == 0 && !open) { Imessage = "La division doit être enregistrée au préalable."; return; }
            Focus(item);
            if (!open) await StartHieEdit(item);
            await rHieModal.ShowAsync();
        }

        private Task ShowSchema(PlngenDto plan) 
        { 
            curSchm = plan; 
            return pSchmModal.ShowAsync(); 
        }
        // ================= Parent keys =================
        // Plan not saved yet: the division travels inside the plan's payload
        protected override bool TrackOnItsOwn(EntityLevel level, object entity) =>
            entity is not RubhieDto h || ParentOf(h) is not { Id: 0 };

        protected override Task OnBundledWithParentAsync(EntityLevel level, object entity, bool isNew)
        {
            Guard.NotifyChanged();
            return Task.CompletedTask;
        }

        protected override void OnLocalCollectionMutated(EntityLevel level, CollectionMutation mutation, object entity)
        {
            switch (level)
            {
                case EntityLevel.Plan when entity is PlngenDto plan:
                    if (mutation == CollectionMutation.Replaced
                        && orgPlns.FirstOrDefault(x => x.Rowguid == plan.Rowguid) is { } oldPlan)
                    {
                        plan.Rubhies = oldPlan.Rubhies;     // keep the live children
                        plan.Rubvars = oldPlan.Rubvars;
                    }
                    SyncList(orgPlns, plan, mutation);
                    if (curPlan?.Rowguid == plan.Rowguid) curPlan = plan;
                    RebuildPlans();
                    break;

                case EntityLevel.Hie when entity is RubhieDto hie && (ParentOf(hie) ?? curPlan) is { } owner:
                    if (mutation == CollectionMutation.Replaced
                        && owner.Rubhies.FirstOrDefault(x => x.Rowguid == hie.Rowguid) is { } oldHie)
                        hie.Rubpsts = oldHie.Rubpsts;
                    SyncList(owner.Rubhies, hie, mutation);
                    if (curHie?.Rowguid == hie.Rowguid) curHie = hie;
                    break;
            }
        }

        // ================= Reload (also called by the menu) =================
        public async Task ReloadFromServerAsync()
        {
            await ReloadAsync();
            StateHasChanged();
        }

        protected override async Task ReloadAsync()
        {
            try
            {
                var fresh = (await _InODaClient
                    .For<PlngenDto>("Plngens")
                    .Filter($"Idorg eq {curOrga.Idorg}")
                    .Expand("Rubhies/Rubpsts", "Rubvars/Rubfmts")   // orgPlns is shared
                    .FindEntriesAsync()).ToList();

                orgPlns.Clear();
                orgPlns.AddRange(fresh);
                _rowStates.Clear();
                _editStates.Clear();
                _rowOpInfoByRow.Clear();
                _rowPendingOpTypeByRow.Clear();
                curPlan = null;
                curHie = null;
                RebuildPlans();
                BumpRenderKey(EntityLevel.Plan);
            }
            catch (Exception ex)
            {
                Imessage = $"Relecture impossible : {ex.Message}";
            }
        }
        // ================= Read-only windows =================
        //private Task ShowSchema() => pSchmModal.ShowAsync();

        //private Task ShowFormula(RubhieDto hie) { curHie = hie; return rForuModal.ShowAsync(); }
        //private Task ShowSchema() => pSchmModal.ShowAsync();
    }
}
