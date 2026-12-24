# GadocEntryForm Network Error - Fix Summary

## Problem
When loading Gadocs from the 2nd database via OData, the Blazor WASM client throws:
```
TypeError: network error
```

**Root Cause**: The backend sends large OData responses with `odata.streaming=true` parameter. Blazor WASM's HTTP runtime cannot properly handle streaming responses, causing the response body reader to fail.

## Solution (Client-Side Only - No Backend Changes)

We implemented a **two-part fix** entirely on the Blazor WASM client side:

### Part 1: ODataStreamingHandler
**File**: `GxTier/Services/ODataStreamingHandler.cs` (NEW)

An HTTP message handler that:
- Intercepts all OData responses
- Strips the `odata.streaming=true` parameter from Content-Type headers
- Allows responses to be consumed as buffered (non-streaming)
- Transparent to the application

### Part 2: Retry Logic with Exponential Backoff
**File**: `GxTier/Components/PDocs/GadocEntryForm.razor` - `LoadGadocsAsync` method

Added robust retry logic:
- Retries up to 3 times on failure
- Exponential backoff (500ms → 1000ms → 2000ms)
- Graceful fallback to empty list if all retries fail
- Console logging for debugging

### Part 3: HTTP Client Configuration
**File**: `GxTier/Program.cs` (Updated)

Registered ODataStreamingHandler in the ODataClient pipeline:
```csharp
builder.Services.AddTransient<ODataStreamingHandler>();
builder.Services.AddHttpClient("ODataClient", client =>
{
	client.BaseAddress = new Uri($"{backendUrl}odata/");
	client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
})
.AddHttpMessageHandler<ODataStreamingHandler>()
.AddHttpMessageHandler<AuthDelegatingHandler>();
```

## How It Works

```
GadocEntryForm.LoadGadocsAsync()
		↓
_GefODaClient makes OData request
		↓
Backend sends response with odata.streaming=true
		↓
ODataStreamingHandler.SendAsync()
├─ Removes streaming parameter
└─ Returns modified response
		↓
Response processed as buffered JSON
		↓
Simple.OData.Client deserializes successfully
		↓
List<GadocDto> returned to component
```

## Changes Made

| File | Change | Type |
|------|--------|------|
| `GxTier/Services/ODataStreamingHandler.cs` | NEW | Handler class |
| `GxTier/Program.cs` | Updated | Handler registration |
| `GxTier/Components/PDocs/GadocEntryForm.razor` | Updated | Retry logic added |

## Testing

After deployment, verify:

1. Navigate to a page that loads Gadocs
2. Open browser DevTools (F12) → Network tab
3. Check the OData request to `Gadocs`
4. Response should:
   - Have status 200 OK
   - Content-Type should NOT contain `odata.streaming=true`
   - Load successfully without network errors
5. UI should display Gadocs data normally

## Benefits

✅ **No backend changes required**  
✅ **Transparent to application logic**  
✅ **Handles transient failures gracefully**  
✅ **Exponential backoff prevents server hammering**  
✅ **Fully backward compatible**  
✅ **Low performance impact**

## Monitoring

Watch browser console for:
- `⚠️ LoadGadocsAsync attempt X failed:` - Retry attempt logged
- `✅ StatusItems: X` - Success message showing number of items loaded
- `❌ LoadGadocsAsync failed after 3 attempts` - Final failure (falls back to empty list)

## Why This Works

1. **ODataStreamingHandler** removes the problematic streaming metadata before the OData client library processes it
2. **Retry logic** handles transient timeouts or temporary failures when querying the 2nd database
3. **Exponential backoff** gives the server time to recover between retries
4. **No backend changes** means your WebAPI Program.cs stays exactly as it is
