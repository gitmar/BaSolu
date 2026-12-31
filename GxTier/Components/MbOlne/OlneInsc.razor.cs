using GxOdShared.GxGuards;

using GxShared.Cols;
using GxShared.Cols.Models;
using GxShared.GxDtos;
using GxShared.Sess;

using GxTie.Components.Uifrags;


using GxShared.Helpers;

namespace GxTie.Components.MbOlne
{
    // Keep your existing namespace and using lines at the top.
    public partial class OlneInsc : EnrolCrudBase<TiewelDto, TiwaflDto>
    {
        public OlneInsc(IPendingChangesGuard guard) : base(guard) { }

        protected override EnrolCtx Ctx =>
            new(olnOrga?.Idorg ?? 0, Ugpe, FormEfrm, InStat, Sorga, Sgpe);
        protected override IColumnPreferencesReader ColReader => _prefReader;

        protected override EntityLevel PLevel => EntityLevel.Tiw;
        protected override EntityLevel CLevel => EntityLevel.Wfl;
        protected override List<TiewelDto> People => TiwItems;
        protected override List<TiwaflDto> Affiliates => WflItems;
        protected override Dictionary<Guid, TiewelDto> PersonOriginals => _edTiwOriginals;
        protected override Dictionary<Guid, TiwaflDto> AffiliateOriginals => _edWflOriginals;
        protected override ColPrefContext PersonColumns(EnrolCtx c) =>
            ColumnContexts.Person(c.Ugpe, c.Efrm, c.Stat);
        protected override ColPrefContext AffiliateColumns(EnrolCtx c, TiwaflDto a) =>
            ColumnContexts.Affiliate(c.Ugpe, a.Tyafl, c.Efrm);
        protected override GadocOwnerContext PersonDocCtx(TiewelDto p) =>
            Docs.OwnerCtx(GadocDestination.CandidatePerson, p);
        protected override GadocOwnerContext AffiliateDocCtx(TiwaflDto a) =>
            Docs.OwnerCtx(GadocDestination.CandidateAffiliate, a);
        // ---- doc requirement check
        //public GadocDestination Destination { get; init; }
        //public int InIdorg { get; set; }
        //public int OwnerId { get; init; }
        //public int AffiliateType { get; init; }
        //public Guid OwnerRowguid { get; set; }
        //public List<GsgfixDto> DocStyps { get; set; }
        //public List<Gpfixe> LsEtas { get; set; }
        protected override IEnumerable<GsgfixDto> OwnerRules(GadocOwnerContext owner) =>
    DocStyps.Where(r => r.Ktyp == 1 &&  
    /* r applies to this owner (person vs affiliate group) */ true);
        
        protected override bool IsRequired(GsgfixDto rule) => rule.Ktyp == 1;

        protected override GsgfixDto? RuleOf(GadocDto d) =>
            DocStyps.FirstOrDefault(r => /* r.Id == d.<rule id> */ false);

        protected override bool HasFile(GadocDto d) =>
            /* !string.IsNullOrWhiteSpace(d.<file field>) */ false;

        protected override IEnumerable<GadocDto> LiveDocs(Guid ownerRowguid) =>
            DocItems.Where(d =>
                /* d.<owner rowguid> == ownerRowguid */ false
                && d.Xdel1 != -1
                && GetRowState(EntityLevel.Doc, d.Rowguid) is not (RowState.AddPending or RowState.DeletePending)
                && GetOpInfo(EntityLevel.Doc, d.Rowguid)?.OpType != PendingOpType.Delete);
        // ----

        protected override void SubscribeToGuard() { }
        protected override void OnEntitySaved(EntityLevel level, object entity) { }
        protected override void ClearAddRow(EntityLevel level, Guid rowguid) { }
        protected override void ClearEditRow(EntityLevel level, Guid rowguid) { }
        protected override Task ReloadAsync() => Task.CompletedTask;   // anonymous: nothing to re-read
    }
}
