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
    public partial class IctPosts : AdminCrudBase
    {
        public IctPosts(IPendingChangesGuard guard) : base(guard) { }

        [Parameter] public List<PlngenDto> orgPlns { get; set; } = new();

        private const int IMyGpln = 4;                 // organigramme
        private int IMyDom, IMyPlan, _lgcdu = 3;
        private bool CanOpenMGrid;
        private readonly CodeMode _mode = CodeMode.Numeric;

        private List<Gpfixe> LsFixes = new(), LsDoms = new();
        private List<Gplan> LsPlans = new();
        private PlngenDto? curPlan;
        private RubhieDto? curHie;

        private Modal rHieModal = default!, rForuModal = default!, pSchmModal = default!;

        private RubpstDto draftPst => (_draftPst as RubpstDto)!;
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
                var len = toChild.LsVars.FirstOrDefault(v => v.Idhie == 0 && v.Gvars == 21 && v.Itb == 1 && v.Elea == 4);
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
            HieItems = curPlan?.Rubhies.ToList() ?? new();
            CanOpenMGrid = curPlan is not null;
            curHie = null;
            return Task.CompletedTask;
        }

        private RubhieDto? ParentOf(RubpstDto pst)
        {
            var hies = orgPlns.SelectMany(p => p.Rubhies).ToList();
            return hies.FirstOrDefault(h => h.Rubpsts.Any(x => x.Rowguid == pst.Rowguid))
                   ?? hies.FirstOrDefault(h => h.Rowguid == pst.Prowguid);
        }

        // The base list must hold the row we act on
        private void Focus(RubhieDto hie)
        {
            curHie = hie;
            PstItems = hie.Rubpsts.ToList();
        }

        private Task On(RubhieDto hie, Func<Task> action) { Focus(hie); return action(); }

        private Task OnHieRowClick(GridRowEventArgs<RubhieDto> a) { curHie = a.Item; return Task.CompletedTask; }

        // ================= Postes =================
        private async Task StartPstNew(RubhieDto hie)
        {
            if (IsLevelBusy(EntityLevel.Pst)) return;
            if (hie.Id <= 0) { Imessage = "Enregistrez d'abord la division."; return; }

            var seq = NextSeq(hie.Rubpsts, p => p.Iui);
            var row = new RubpstDto
            {
                Rowguid = Guid.NewGuid(),
                Prowguid = hie.Rowguid,
                Ihie = hie.Id,
                Vgpe = 4,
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
            hie.Rubpsts.Insert(0, row);
            Focus(hie);
            Jmessage = "";
            BeginAdd(EntityLevel.Pst, row.Rowguid, DeepClone(row));
            BumpRenderKey(EntityLevel.Pst);
            await InvokeAsync(StateHasChanged);
        }

        private async Task StartPstEdit(RubpstDto item)
        {
            if (item.Id == 0) { Imessage = "Enregistrez d'abord le poste."; return; }
            Jmessage = "";
            await StartRowEdit(EntityLevel.Pst, item, _edPstOriginals, d =>
            {
                d.Xedt1 = -1;                       // on the draft, so Cancel stays clean
                if (d.Iele is int n && n != 0) d.Iui = n;
                SetDraft(EntityLevel.Pst, d);
            });
        }

        // ================= Code (Padres) =================
        private void OnPadresInput(ChangeEventArgs e)
        {
            var raw = e.Value?.ToString() ?? "";
            var filtered = _mode switch
            {
                CodeMode.Numeric => new string(raw.Where(char.IsDigit).ToArray()),
                CodeMode.AlphaNumeric => new string(raw.Where(char.IsLetterOrDigit).ToArray()),
                CodeMode.Custom => Regex.Replace(raw, @"[^a-zA-Z0-9_\-\/\\|{}]", ""),
                _ => raw
            };
            draftPst.Padres = filtered.Length > _lgcdu ? filtered[.._lgcdu] : filtered;
        }

        private bool CheckCode(RubhieDto? hie, RubpstDto pst)
        {
            var code = pst.Padres?.Trim() ?? "";
            Jmessage =
                code.Length == 0 ? "Le code est requis."
                : code.Length != _lgcdu ? $"Le code doit contenir exactement {_lgcdu} caractères."
                : hie?.Rubpsts.Any(x => x.Rowguid != pst.Rowguid && x.Padres == code) == true
                    ? "Ce code adresse existe déjà."
                : "";
            return Jmessage.Length == 0;
        }

        protected override bool CanConfirm(EntityLevel level, object draft) =>
            level != EntityLevel.Pst || CheckCode(ParentOf((RubpstDto)draft), (RubpstDto)draft);

        protected override void OnLocalCollectionMutated(EntityLevel level, CollectionMutation mutation, object entity)
        {
            if (level == EntityLevel.Pst && entity is RubpstDto pst && (ParentOf(pst) ?? curHie) is { } hie)
                SyncList(hie.Rubpsts, pst, mutation);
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
                    .Expand("Rubhies/Rubpsts")
                    .FindEntriesAsync();

                // orgPlns is shared: only replace the part this page owns
                foreach (var f in fresh)
                    if (orgPlns.FirstOrDefault(p => p.Id == f.Id) is { } plan)
                        plan.Rubhies = f.Rubhies;

                _rowStates.Clear();
                _editStates.Clear();
                _rowOpInfoByRow.Clear();
                _rowPendingOpTypeByRow.Clear();
                await OuvreMGrid();
                BumpRenderKey(EntityLevel.Hie);
            }
            catch (Exception ex)
            {
                Imessage = $"Relecture impossible : {ex.Message}";
            }
        }

        // ================= Read-only windows =================
        private Task ShowHieDetails(RubhieDto hie) { curHie = hie; return rHieModal.ShowAsync(); }
        private Task ShowFormula(RubhieDto hie) { curHie = hie; return rForuModal.ShowAsync(); }
        private Task ShowSchema() => pSchmModal.ShowAsync();
    }
}
