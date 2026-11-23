namespace GxPilo.Components.GxTools
{
    using Microsoft.JSInterop;

    public class AppVersionService
    {
        private readonly IJSRuntime _js;

        public string AppVersion { get; private set; } = "??";
        public string SchemaVersion { get; private set; } = "??";

        public AppVersionService(IJSRuntime js)
        {
            _js = js;
        }

        public async Task LoadAsync()
        {
            try
            {
                AppVersion = await _js.InvokeAsync<string?>(
                    "localStorage.getItem", "appVersion") ?? "??";

                SchemaVersion = await _js.InvokeAsync<string?>(
                    "localStorage.getItem", "schemaVersion") ?? "??";
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Version loading error: {ex.Message}");
            }
        }
    }
}
