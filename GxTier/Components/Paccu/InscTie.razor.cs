using GxOdShared.GxGuards;

using GxShared.Cols;
using GxShared.Cols.Models;
using GxShared.GxDtos;
using GxShared.Sess;

using GxTie.Components.Uifrags;
using GxShared.Helpers;

namespace GxTie.Components.Paccu
{
    // Use the same namespace and using lines as InscTiw.razor.cs.
    public partial class InscTie : EnrolCrudBase<TierspDto, TieaflDto>
    {
        public InscTie(IPendingChangesGuard guard) : base(guard) { }

        protected override EnrolCtx Ctx =>
            new(curOrga?.Idorg ?? 0, Ugpe, FormEfrm, IMyStat, Sorga, Sgpe);
        protected override IColumnPreferencesReader ColReader => _prefReader;

        protected override EntityLevel PLevel => EntityLevel.Tie;
        protected override EntityLevel CLevel => EntityLevel.Afl;
        protected override List<TierspDto> People => TieItems;
        protected override List<TieaflDto> Affiliates => AflItems;
        protected override Dictionary<Guid, TierspDto> PersonOriginals => _edTieOriginals;
        protected override Dictionary<Guid, TieaflDto> AffiliateOriginals => _edAflOriginals;
        protected override ColPrefContext PersonColumns(EnrolCtx c) =>
            ColumnContexts.Person(c.Ugpe, c.Efrm, c.Stat);
        protected override ColPrefContext AffiliateColumns(EnrolCtx c, TieaflDto a) =>
            ColumnContexts.Affiliate(c.Ugpe, a.Tyafl, c.Efrm);
        protected override GadocOwnerContext PersonDocCtx(TierspDto p) =>
            Docs.OwnerCtx(GadocDestination.EnrolledPerson, p);
        protected override GadocOwnerContext AffiliateDocCtx(TieaflDto a) =>
            Docs.OwnerCtx(GadocDestination.EnrolledAffiliate, a);

        protected override void SubscribeToGuard() { }
        protected override void OnEntitySaved(EntityLevel level, object entity) { }
        protected override void ClearAddRow(EntityLevel level, Guid rowguid) { }
        protected override void ClearEditRow(EntityLevel level, Guid rowguid) { }

        // Re-read after save so new rows get their server Id
        protected override async Task ReloadAsync()
        {
            try
            {
                var current = curTiw.Rowguid;
                var people = (await _InODaClient
                    .For<TierspDto>("Tiersps")
                    .Filter($"Idorg eq {curOrga.Idorg} and Utyp eq {Ugpe}")
                    .Expand("Tieafls", "Tiejatrs")
                    .FindEntriesAsync()).ToList();

                LoadPeople(people);
                curTiw = TieItems.FirstOrDefault(t => t.Rowguid == current) ?? curTiw;
            }
            catch (Exception ex)
            {
                // the save itself succeeded: report the reload problem only
                Imessage = $"Relecture impossible : {ex.Message}";
            }
        }

        private void LoadPeople(IEnumerable<TierspDto> people)
        {
            TieItems.Clear();
            AflItems.Clear();
            foreach (var t in people)
            {
                TieItems.Add(t);
                if (t.Tieafls is not null) AflItems.AddRange(t.Tieafls);
            }
        }
    }
}
