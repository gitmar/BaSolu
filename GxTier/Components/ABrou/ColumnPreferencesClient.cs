using System.Net.Http.Json;

using GxShared.Cols.Models;

namespace GxTie.Components.Cols
{
    // Client/Services/ColumnPreferencesClient.cs
    public class ColumnPreferencesClient
    {
        private readonly HttpClient _dftClient;


        public ColumnPreferencesClient(IHttpClientFactory httpClientFactory)
        {
            _dftClient = httpClientFactory.CreateClient("AuthClient");
        }

        public async Task<List<LSelCol>> LoadAsync(
            int idorg,
            ColPrefContext context,
            CancellationToken cancellationToken = default)
        {
            var url = BuildContextUrl(idorg, context);

            return await _dftClient.GetFromJsonAsync<List<LSelCol>>(
                       url,
                       cancellationToken)
                   ?? [];
        }

        public async Task<bool> SaveAsync(
            int idorg,
            ColPrefContext context,
            List<LSelCol> selection,
            CancellationToken cancellationToken = default)
        {
            var url = BuildContextUrl(idorg, context);

            using var response = await _dftClient.PutAsJsonAsync(
                url,
                selection,
                cancellationToken);

            return response.IsSuccessStatusCode;
        }

        public async Task ResetAsync(
            int idorg,
            ColPrefContext context,
            CancellationToken cancellationToken = default)
        {
            var url = $"{BuildPath(idorg)}/reset{BuildQueryString(context)}";

            using var response = await _dftClient.PostAsync(
                url,
                content: null,
                cancellationToken);

            response.EnsureSuccessStatusCode();
        }

        public async Task<ColumnSyncPreviewDto> PreviewSynchronizationAsync(
            int idorg,
            ColPrefContext context,
            CancellationToken cancellationToken = default)
        {
            var url =
                $"{BuildPath(idorg)}/synchronize/preview" +
                BuildQueryString(context);

            using var response = await _dftClient.PostAsync(
                url,
                content: null,
                cancellationToken);

            response.EnsureSuccessStatusCode();

            return await response.Content.ReadFromJsonAsync<ColumnSyncPreviewDto>(
                       cancellationToken: cancellationToken)
                   ?? new ColumnSyncPreviewDto();
        }

        public async Task<ColumnSyncResultDto> SynchronizeAsync(
            int idorg,
            ColPrefContext context,
            CancellationToken cancellationToken = default)
        {
            var url =
                $"{BuildPath(idorg)}/synchronize" +
                BuildQueryString(context);

            using var response = await _dftClient.PostAsync(
                url,
                content: null,
                cancellationToken);

            response.EnsureSuccessStatusCode();

            return await response.Content.ReadFromJsonAsync<ColumnSyncResultDto>(
                       cancellationToken: cancellationToken)
                   ?? new ColumnSyncResultDto();
        }

        public async Task<ColumnSyncAllResultDto> SynchronizeAllAsync(
            int idorg,
            CancellationToken cancellationToken = default)
        {
            var url = $"{BuildPath(idorg)}/synchronize-all";

            using var response = await _dftClient.PostAsync(
                url,
                content: null,
                cancellationToken);

            response.EnsureSuccessStatusCode();

            return await response.Content.ReadFromJsonAsync<ColumnSyncAllResultDto>(
                       cancellationToken: cancellationToken)
                   ?? new ColumnSyncAllResultDto();
        }

        private static string BuildPath(int idorg)
            => $"Colprefs/{idorg}";

        private static string BuildQueryString(ColPrefContext context)
            => $"?Totyp={context.Totyp}" +
               $"&Efrm={context.Efrm}" +
               $"&Styp={context.Styp}" +
               $"&Stat={context.Stat}";

        private static string BuildContextUrl(int idorg, ColPrefContext context)
            => $"{BuildPath(idorg)}{BuildQueryString(context)}";
    }
    ////public sealed class ColumnPreferencesClient : IColumnPreferencesReader
    ////{
    ////    private readonly HttpClient _dftClient;

    ////    public ColumnPreferencesClient(IHttpClientFactory httpClientFactory)
    ////    {
    ////        _dftClient = httpClientFactory.CreateClient("AuthClient");
    ////    }

    ////    public async Task<List<LSelCol>?> LoadAsync(int idorg, ColPrefContext ctx, CancellationToken cancellationToken)
    ////    {
    ////        return await  _dftClient.GetFromJsonAsync<List<LSelCol>>(
    ////            $"Colprefs/{idorg}{Qs(ctx)}", cancellationToken) ?? new List<LSelCol>();
    ////    }
    ////    private static string Qs(ColPrefContext ctx) => $"?Totyp={ctx.Totyp}&Efrm={ctx.Efrm}&Styp={ctx.Styp}&Stat={ctx.Stat}";
    ////    public async Task<bool> SaveAsync(int idorg, ColPrefContext ctx, List<LSelCol> selection)
    ////    {
    ////        var resp = await _dftClient.PostAsJsonAsync($"Colprefs/{idorg}{Qs(ctx)}", selection);
    ////        return resp.IsSuccessStatusCode;
    ////    }

    ////    // SeedAsync removed — org rows are override-only now; no per-org seeding action exists server-side.

    ////    public async Task<bool> ResetAsync(int idorg, ColPrefContext ctx)
    ////    {
    ////        var resp = await _dftClient.PostAsync($"Colprefs/{idorg}/reset{Qs(ctx)}", null);
    ////        return resp.IsSuccessStatusCode;
    ////    }

    ////    public async Task<int> SeedCatalogAsync()
    ////    {
    ////        var resp = await _dftClient.PostAsync("Colprefs/catalog/seed", null);
    ////        resp.EnsureSuccessStatusCode();
    ////        return await resp.Content.ReadFromJsonAsync<int>();
    ////    }
    ////}
}