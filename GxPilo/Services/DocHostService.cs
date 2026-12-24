using GxShared.GxDtos;
using GxShared.Sess;

using Simple.OData.Client;

namespace GxPilo.Services
{
    public class DocHostService : IGadocLoader
    {
        private readonly IODataClient _client;
        public DocHostService(IODataClient client) => _client = client;

        public async Task<List<GadocDto>> LoadAsync(GadocDestination dest, int ownerId)
        {
            var q = _client.For<GadocDto>("Gadocs");
            q = dest switch
            {
                GadocDestination.Institution => q.Filter(f => f.Idorg == ownerId),
                GadocDestination.EnrolledPerson => q.Filter(f => f.Itie == ownerId),
                GadocDestination.CandidatePerson => q.Filter(f => f.Itiw == ownerId),
                GadocDestination.EnrolledAffiliate => q.Filter(f => f.Iafl == ownerId),
                GadocDestination.CandidateAffiliate => q.Filter(f => f.Iwfl == ownerId),
                _ => q.Filter(f => false)
            };
            return (await q.FindEntriesAsync()).ToList();
        }
    }
}
