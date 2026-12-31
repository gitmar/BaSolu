// Keep your existing namespace line here.
using System.Text.RegularExpressions;

using BlazorBootstrap;

using GxOdShared.GxCrudBase;
using GxOdShared.GxGuards;

using GxPilo.Components;
using GxPilo.Components.Ictvars;
using GxPilo.Components.IARubs;

using GxShared.GxDtos;
using GxShared.Helpers;
using GxShared.Others;
using GxShared.Sess;

using Microsoft.AspNetCore.Components;


namespace GxPilo.Components.Ictvars
{
    public partial class IctGrils : AdminCrudBase
    {
        public IctGrils(IPendingChangesGuard guard) : base(guard) { }

        [Parameter] public List<PlngenDto> orgPlns { get; set; } = new();

        //private int _lgcdu = 0;
        //private int IMyGpln = 3; //3Grille
        //private int IMyDom = 1; //1Saisie
                                // private int ItkDom = 6; //6Tiers7Mat
        private int IMyVue = 1; //1Reel2Virtuel
        //private int IMyPlan = 0; //plan en cours
        private int IMyRub = 0; //rubrique en cours

        private const int IMyGpln = 3; // grille
        private int IMyDom, IMyPlan, _lgcdu = 3;
        private bool CanOpenMGrid;
        private readonly CodeMode _mode = CodeMode.Numeric;

        private List<Gpfixe> LsFixes = new(), LsDoms = new();
        private List<Gplan> LsPlans = new();
        private PlngenDto? curPlan;
        private RubvarDto? curRub;
        private RubfmtDto? curFmat;

        //private OrgaSchem? myorgn;
        private Modal pForuModal = default!, rForuModal = default!, gForuModal = default!, pSchmModal = default!;

        private RubfmtDto draftFmt => (_draftFmt as RubfmtDto)!;
        private IEnumerable<Gpfixe> Etats => LsFixes.Where(f => f.Gvars == 32 && f.Itb == 1 && f.Elea != 0);
        private string? EtatLabel(int? v) => Etats.FirstOrDefault(f => f.Elea == v)?.Liba;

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
                LsPlans = toChild.LsPlans.Where(p => p.Ptyp == IMyGpln).ToList();
                var len = toChild.LsVars.FirstOrDefault(v => v.Idhie == 0 && v.Gvars == 21 && v.Itb == 1 && v.Elea == 3);
                if (len is not null) _lgcdu = len.Ivala;
            }
            finally
            {
                isLoading = false;
            }
        }

        private Task OnDomChanged()
        {
            IMyPlan = 0;
            return OuvreMGrid();
        }

        private Task OuvreMGrid()
        {
            curPlan = IMyDom != 0 && IMyPlan != 0 ? orgPlns.FirstOrDefault(p => p.Id == IMyPlan) : null;
            RubItems = curPlan?.Rubvars.ToList() ?? new();
            CanOpenMGrid = curPlan is not null;
            curRub = null;
            return Task.CompletedTask;
        }

        private RubvarDto? ParentOf(RubfmtDto fmt)
        {
            var rubs = orgPlns.SelectMany(p => p.Rubvars).ToList();
            return rubs.FirstOrDefault(r => r.Rubfmts.Any(x => x.Rowguid == fmt.Rowguid))
                   ?? rubs.FirstOrDefault(r => r.Rowguid == fmt.Prowguid);
        }

        // The base list must hold the row we act on
        private void Focus(RubvarDto rub)
        {
            curRub = rub;
            FmtItems = rub.Rubfmts.ToList();
        }

        private Task On(RubvarDto rub, Func<Task> action) { Focus(rub); return action(); }

        private Task OnRubRowClick(GridRowEventArgs<RubvarDto> a) { curRub = a.Item; return Task.CompletedTask; }

        // ================= Lignes =================
        private async Task StartFmtNew(RubvarDto rub)
        {
            if (IsLevelBusy(EntityLevel.Fmt)) return;
            if (rub.Id <= 0) { Imessage = "Enregistrez d'abord la division."; return; }

            var seq = NextSeq(rub.Rubfmts, p => p.Iui);
            var row = new RubfmtDto
            {
                Rowguid = Guid.NewGuid(),
                Prowguid = rub.Rowguid,
                Irub = rub.Id,
                Vgpe = 3,
                Iui = seq,
                Idzon = seq,
                Zcdrub = seq.ToString(),
                Ftsrc = "",
                Liba = "",
                Abg = "",
                Tperi = 1,
                Col = 1,
                Lne = 1,
                Ztyp = 4,
                Eint = 0,
                Eta = 1,
                Xadd1 = -1,
                Xedt1 = 0
            };
            rub.Rubfmts.Insert(0, row);
            Focus(rub);
            Jmessage = "";
            BeginAdd(EntityLevel.Fmt, row.Rowguid, DeepClone(row));
            BumpRenderKey(EntityLevel.Fmt);
            await InvokeAsync(StateHasChanged);
        }

        private async Task StartFmtEdit(RubfmtDto item)
        {
            if (item.Id == 0) { Imessage = "Enregistrez d'abord le poste."; return; }
            Jmessage = "";
            await StartRowEdit(EntityLevel.Fmt, item, _edFmtOriginals, d =>
            {
                d.Xedt1 = -1;                       // on the draft, so Cancel stays clean
                if (d.Iele is int n && n != 0) d.Iui = n;
                SetDraft(EntityLevel.Fmt, d);
            });
        }

        // ================= Code (Padres) =================
        private void OnScdrubInput(ChangeEventArgs e)
        {
            var raw = e.Value?.ToString() ?? "";
            var filtered = _mode switch
            {
                CodeMode.Numeric => new string(raw.Where(char.IsDigit).ToArray()),
                CodeMode.AlphaNumeric => new string(raw.Where(char.IsLetterOrDigit).ToArray()),
                CodeMode.Custom => Regex.Replace(raw, @"[^a-zA-Z0-9_\-\/\\|{}]", ""),
                _ => raw
            };
            draftFmt.Gcdrub = filtered.Length > _lgcdu ? filtered[.._lgcdu] : filtered;
        }

        private bool CheckCode(RubvarDto? rub, RubfmtDto fmt)
        {
            var code = fmt.Gcdrub?.Trim() ?? "";
            Jmessage =
                code.Length == 0 ? "Le code est requis."
                : code.Length != _lgcdu ? $"Le code doit contenir exactement {_lgcdu} caractères."
                : rub?.Rubfmts.Any(x => x.Rowguid != fmt.Rowguid && x.Gcdrub == code) == true
                    ? "Ce code adresse existe déjà."
                : "";
            return Jmessage.Length == 0;
        }

        protected override bool CanConfirm(EntityLevel level, object draft) =>
            level != EntityLevel.Fmt || CheckCode(ParentOf((RubfmtDto)draft), (RubfmtDto)draft);

        protected override void OnLocalCollectionMutated(EntityLevel level, CollectionMutation mutation, object entity)
        {
            if (level == EntityLevel.Fmt && entity is RubfmtDto fmt && (ParentOf(fmt) ?? curRub) is { } rub)
                SyncList(rub.Rubfmts, fmt, mutation);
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
                var fresh = await _InODaClient
                    .For<PlngenDto>("Plngens")
                    .Filter($"Idorg eq {curOrga.Idorg} and Ptyp eq {IMyGpln}")
                    .Expand("Rubvars/Rubfmts")
                    .FindEntriesAsync();

                // orgPlns is shared: only replace the part this page owns
                foreach (var f in fresh)
                    if (orgPlns.FirstOrDefault(p => p.Id == f.Id) is { } plan)
                        plan.Rubvars = f.Rubvars;

                _rowStates.Clear();
                _editStates.Clear();
                _rowOpInfoByRow.Clear();
                _rowPendingOpTypeByRow.Clear();
                await OuvreMGrid();
                BumpRenderKey(EntityLevel.Rub);
            }
            catch (Exception ex)
            {
                Imessage = $"Relecture impossible : {ex.Message}";
            }
        }

        // ================= Read-only windows =================
       // private Task ShowRubDetails(RubvarDto rub) { curRub = rub; return rRubModal.ShowAsync(); }
        private Task ShowFormula(RubvarDto rub) { curRub = rub; return rForuModal.ShowAsync(); }
        private Task ShowSchema() => pSchmModal.ShowAsync();
    }
}
