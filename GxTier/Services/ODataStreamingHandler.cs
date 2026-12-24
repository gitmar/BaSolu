using System.Net.Http.Headers;

namespace GxTie.Services
{
    /// <summary>
    /// HTTP message handler that removes OData streaming metadata from responses.
    /// This prevents "TypeError: network error" in Blazor WASM when the backend
    /// sends "odata.streaming=true" in the Content-Type header.
    /// 
    /// OData streaming is incompatible with Blazor WebAssembly streaming response handling.
    /// </summary>
    public class ODataStreamingHandler : DelegatingHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            var response = await base.SendAsync(request, cancellationToken);

            // Remove odata.streaming parameter from Content-Type header
            if (response.Content?.Headers.ContentType != null)
            {
                var contentType = response.Content.Headers.ContentType;

                // Check if this is an OData JSON response with streaming
                if (contentType.MediaType == "application/json" && 
                    contentType.Parameters.Any(p => p.Name == "odata.streaming"))
                {
                    // Remove the odata.streaming parameter
                    var parametersToRemove = contentType.Parameters
                        .Where(p => p.Name == "odata.streaming")
                        .ToList();

                    foreach (var param in parametersToRemove)
                    {
                        contentType.Parameters.Remove(param);
                    }
                }
            }

            return response;
        }
    }
}
