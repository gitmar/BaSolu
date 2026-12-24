# Testing Guide - Gadoc Network Error Fix

## ✅ Build Status
- **Result**: SUCCESS
- **Errors**: 0
- **Warnings**: Pre-existing unused field warnings (not related to our changes)

## 🚀 Now Run Your Application

### For Development with Visual Studio
1. Open Visual Studio
2. Press **F5** to start debugging
3. Application will run on `https://localhost:7061` (or your configured port)

### For Command Line
```powershell
cd C:\AACurDEV\BaSolu\GxTier
dotnet run --configuration Debug
```

---

## 🧪 Testing Steps (After App Starts)

### Step 1: Navigate to GadocEntryForm
- Open browser to your application
- Navigate to the GadocEntryForm page (you know the URL)
- Or look for it in the main menu

### Step 2: Open Developer Tools
1. Press **F12** in your browser
2. Go to **Network** tab
3. Make sure network recording is ON

### Step 3: Trigger the Gadocs Load
- Do whatever action loads Gadocs (usually page load or selecting an organization)
- Watch the Network tab

### Step 4: Find the OData Request
In the Network tab, look for a request to:
```
/odata/Gadocs?$filter=Idorg%20eq%20XXXXX
```

### Step 5: Verify Response Headers
1. Click on the Gadocs request
2. Go to **Response Headers** tab
3. Find `Content-Type` header
4. **VERIFY**: Should NOT contain `odata.streaming=true`

**Example of CORRECT Response Header:**
```
Content-Type: application/json; odata.metadata=minimal; charset=utf-8
```

**Example of INCORRECT Response Header (before fix):**
```
Content-Type: application/json; odata.metadata=minimal; odata.streaming=true; charset=utf-8
```

### Step 6: Check Response Status
- Should be **200 OK** (green)
- Response should load completely
- No "Failed" indicator

### Step 7: Check Browser Console
1. Go to **Console** tab
2. Look for messages like:
   - `✅ StatusItems: 15` (success)
   - `⚠️ LoadGadocsAsync attempt X failed:` (if retrying)
   - `❌ LoadGadocsAsync failed after 3 attempts` (if all failed)

### Step 8: Verify UI
- Gadocs should display in the grid
- No "TypeError: network error" in console
- UI should be responsive

---

## 📊 Expected Test Results

| Aspect | Expected | Your Result |
|--------|----------|-------------|
| Build succeeds | ✅ YES | [ ] |
| App starts | ✅ YES | [ ] |
| Page loads | ✅ YES | [ ] |
| Gadocs request succeeds | ✅ YES | [ ] |
| Response status 200 OK | ✅ YES | [ ] |
| No `odata.streaming=true` | ✅ YES | [ ] |
| Gadocs display in grid | ✅ YES | [ ] |
| No network error in console | ✅ YES | [ ] |
| Console shows success message | ✅ YES | [ ] |

---

## 🎯 Console Messages to Look For

### Success Case ✅
```
✅ StatusItems: 15
```
No retry messages = worked on first try

### Retry Case ✅ (Also normal)
```
⚠️ LoadGadocsAsync attempt 1 failed: network error
⚠️ LoadGadocsAsync attempt 2 failed: timeout
✅ StatusItems: 15
```
Retried but eventually succeeded

### Failure Case ❌
```
⚠️ LoadGadocsAsync attempt 1 failed: network error
⚠️ LoadGadocsAsync attempt 2 failed: network error
⚠️ LoadGadocsAsync attempt 3 failed: network error
❌ LoadGadocsAsync failed after 3 attempts
✅ StatusItems: 0
```
All retries failed, returns empty list

---

## 🔍 Debugging Tips

If the fix doesn't work, check these in order:

### 1. Verify Handler is Registered
- Open `GxTier/Program.cs`
- Lines 67-74 should have:
  ```csharp
  builder.Services.AddTransient<ODataStreamingHandler>();
  ```
  and
  ```csharp
  .AddHttpMessageHandler<ODataStreamingHandler>()
  ```

### 2. Verify Handler File Exists
- Check that `GxTier/Services/ODataStreamingHandler.cs` exists
- File size should be ~1.5 KB (45 lines of code)

### 3. Verify Retry Logic in Razor
- Open `GxTier/Components/PDocs/GadocEntryForm.razor`
- Search for `LoadGadocsAsync` method
- Should have retry loop starting around line 826

### 4. Clear Browser Cache
- Ctrl+Shift+Delete in browser
- Clear cached files
- Reload page

### 5. Check Backend is Running
- Verify your backend WebAPI is running on localhost:7095
- Try accessing `https://localhost:7095/odata/Gadocs` directly in browser
- Should return JSON (not 404 or 500)

### 6. Check Browser Console for JS Errors
- F12 → Console
- Look for red error messages
- Note exact error text

---

## ✅ Success Criteria

Your fix is working if:

✅ Gadocs load without network error  
✅ Response shows status 200  
✅ Content-Type does NOT show `odata.streaming=true`  
✅ Grid displays Gadocs data  
✅ Console shows success message  
✅ No "TypeError: network error" anywhere  

---

## 🆘 If Something Goes Wrong

1. **Check the Network tab**
   - Is the request being made?
   - What's the response status?
   - What's the exact error message?

2. **Check the Console**
   - Any JavaScript errors?
   - Any retry messages?
   - What's the exact exception?

3. **Verify the fix files**
   - ODataStreamingHandler.cs exists?
   - Program.cs has handler registration?
   - GadocEntryForm.razor has retry logic?

4. **Try a full rebuild**
   ```powershell
   dotnet clean
   dotnet build
   dotnet run
   ```

5. **Check if backend is accessible**
   - Can you ping the backend?
   - Is it responding with OData metadata?

---

## 📸 Screenshot Checklist

Take screenshots to confirm:

- [ ] Browser Network tab showing Gadocs request with 200 status
- [ ] Response Headers showing Content-Type WITHOUT `odata.streaming=true`
- [ ] Response Body showing JSON data
- [ ] Browser Console showing `✅ StatusItems: X` message
- [ ] GadocEntryForm grid displaying data

---

## 📋 Test Report Template

After testing, fill this out:

```
Test Date: ___________
Tester: ___________
Environment: ___________

RESULTS:
- Build status: ✅ / ❌
- App starts: ✅ / ❌
- Gadocs load: ✅ / ❌
- No network error: ✅ / ❌
- UI displays correctly: ✅ / ❌

Console Messages:
[paste relevant messages]

Network Tab Findings:
- Request URL: ___________
- Response Status: ___________
- Content-Type: ___________
- Contains odata.streaming=true: YES / NO

Overall Result: ✅ PASS / ❌ FAIL

Comments:
[any observations]
```

---

## ⏱️ Timing Expectations

- **Build time**: 30-60 seconds
- **App startup**: 10-15 seconds
- **Page load**: 2-5 seconds
- **Gadocs query**: 1-5 seconds (depending on 2nd database speed)

If any of these take significantly longer, it might indicate:
- Slow database query (2nd database might need optimization)
- Network latency issues
- System resource constraints

---

## 🎓 What You're Testing

1. **Handler Registration**: Does dependency injection work?
2. **Handler Execution**: Does it intercept responses?
3. **Header Modification**: Does it remove streaming flag?
4. **OData Processing**: Can OData client handle modified response?
5. **Retry Logic**: Does it recover on transient failures?
6. **UI Rendering**: Does component display data correctly?

---

**You're all set! Start testing now and let me know the results.**
