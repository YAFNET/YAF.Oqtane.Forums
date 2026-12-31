#:package Microsoft.Playwright@1.66.1
#:property ManagePackageVersionsCentrally=false
#:property PublishAot=false
#:property TargetFramework=net10.0

// End-to-end check of the running test site (http://localhost:44358): dotnet run tests/smoke.cs
using Microsoft.Playwright;

const string Site = "http://localhost:44358";
const string HostPassword = "Oqtane-Test-1234!";

var failed = 0;

using var playwright = await Playwright.CreateAsync();
await using var browser = await playwright.Chromium.LaunchAsync();

void Check(string name, bool ok, string? details = null)
{
    Console.WriteLine($"{(ok ? "PASS" : "FAIL")}  {name}{(ok || details is null ? "" : $": {details}")}");
    if (!ok) { Interlocked.Increment(ref failed); }
}

async Task Flow(string name, Func<IPage, Task> work)
{
    await using var context = await browser.NewContextAsync(new() { BaseURL = Site });
    context.SetDefaultTimeout(15000);
    var page = await context.NewPageAsync();
    try
    {
        await work(page);
    }
    catch (Exception ex)
    {
        Check(name, false, $"{ex.Message.Split('\n')[0]} at {page.Url}");
        await page.ScreenshotAsync(new() { Path = Path.Combine(Path.GetTempPath(), $"smoke-{name}.png") });
    }
}

// logs in on the Oqtane login page, reached from the forum
async Task LoginFromForum(IPage page, string user, string password)
{
    await page.GotoAsync("/Forums/Account/Login?ReturnUrl=%2FForums");
    Check($"{user}: forum login goes to Oqtane", new Uri(page.Url).AbsolutePath == "/login", page.Url);

    // the page is interactive when the circuit is connected
    await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
    await page.FillAsync("#username", user);
    await page.FillAsync("#password", password);
    await page.ClickAsync("button.btn-primary:has-text('Login')");
    await page.WaitForURLAsync(url => new Uri(url).AbsolutePath.StartsWith("/Forums"));
    Check($"{user}: back in the forum after the login", true);
}

// the first request installs the forum
await Flow("install", async page =>
{
    var response = await page.GotoAsync("/Forums", new() { Timeout = 60000 });
    Check("guest: forum index", response!.Status == 200 && !page.Url.Contains("Install"), page.Url);
    Check("guest: forum name", (await page.ContentAsync()).Contains("Oqtane Test Forum"));
    Check("guest: is not signed in", await page.Locator("#LogoutForm").CountAsync() == 0);
    var admin = await page.GotoAsync("/Forums/Admin/Admin");
    Check("guest: no admin page", admin!.Status != 200 || !page.Url.Contains("/Admin/Admin"), page.Url);
});

await Flow("host", async page =>
{
    await LoginFromForum(page, "host", HostPassword);
    Check("host: signed in to the forum", await page.Locator("#LogoutForm").CountAsync() == 1);

    var admin = await page.GotoAsync("/Forums/Admin/Admin");
    Check("host: forum admin", admin!.Status == 200 && page.Url.Contains("/Admin/Admin"), page.Url);

    var list = await page.EvaluateAsync<string>("""
        async () => {
            const token = document.querySelector('input[name="__RequestVerificationToken"]').value;
            const r = await fetch('/api/User/GetUsers', { method: 'POST',
                headers: { 'Content-Type': 'application/json', 'RequestVerificationToken': token },
                body: JSON.stringify({ SearchTerm: 'hos', Page: 0, PageSize: 10 }) });
            return r.status + '|' + await r.text();
        }
        """);
    Check("host: forum API lists the users", list.StartsWith("200|") && list.Contains("host"), list);

    // a second Oqtane user, and the forum module on the home page, with the API of Oqtane
    await page.GotoAsync("/");
    var api = """
        async ([method, url, body]) => {
            const token = document.querySelector('input[name="__RequestVerificationToken"]')?.value ?? '';
            const r = await fetch(url, { method, headers: { 'Content-Type': 'application/json', 'X-XSRF-TOKEN-HEADER': token },
                body: body ? body : undefined });
            return r.status + '|' + await r.text();
        }
        """;
    var user = await page.EvaluateAsync<string>(api, new[] { "POST", "/api/User",
        """{"SiteId":1,"Username":"alice","DisplayName":"Alice","Email":"alice@example.com","Password":"Alice-Test-1234!","EmailConfirmed":true,"IsAuthenticated":true}""" });
    Check("host: created the Oqtane user alice", user.StartsWith("200|{"), user[..Math.Min(300, user.Length)]);

    var definitions = await page.EvaluateAsync<string>(api, new[] { "GET", "/api/ModuleDefinition?siteid=1", null! });
    Check("host: Oqtane found the forum module", definitions.Contains("YAF.OqtaneForums.Modules.Forum"), definitions[..Math.Min(200, definitions.Length)]);

    var added = await page.EvaluateAsync<string>("""
        async () => {
            const token = document.querySelector('input[name="__RequestVerificationToken"]')?.value ?? '';
            const headers = { 'Content-Type': 'application/json', 'X-XSRF-TOKEN-HEADER': token };
            const get = async url => await (await fetch(url)).json();
            const post = async (url, body) => { const r = await fetch(url, { method: 'POST', headers, body: JSON.stringify(body) });
                const text = await r.text(); if (!r.ok) throw new Error(url + ' ' + r.status + ' ' + text); return JSON.parse(text); };
            const definition = (await get('/api/ModuleDefinition?siteid=1')).find(d => d.moduleDefinitionName.startsWith('YAF.OqtaneForums.Modules.Forum'));
            const home = (await get('/api/Page?siteid=1')).find(p => p.path === '');
            const module = await post('/api/Module', { siteId: 1, pageId: home.pageId, moduleDefinitionName: definition.moduleDefinitionName,
                allPages: false, permissionList: home.permissionList.filter(p => p.permissionName !== 'Browse')
                    .map(p => ({ ...p, permissionId: 0, entityName: 'Module', entityId: -1 })) });
            await post('/api/PageModule', { pageId: home.pageId, moduleId: module.moduleId, title: 'Forum', pane: 'Default Pane', order: 99,
                containerType: home.defaultContainerType || '' });
            return 'ok';
        }
        """);
    Check("host: added the forum module to the home page", added == "ok", added);
});

// independent of each other
await Task.WhenAll(
    Flow("alice", async page =>
    {
        var errors = new List<string>();
        page.Response += (_, r) => { if (r.Status >= 400) { lock (errors) { errors.Add($"{r.Status} {r.Request.Method} {r.Url}"); } } };

        await LoginFromForum(page, "alice", "Alice-Test-1234!");
        Check("alice: forum user was created", await page.Locator("#LogoutForm").CountAsync() == 1);

        var admin = await page.GotoAsync("/Forums/Admin/Admin");
        Check("alice: is no forum admin", !page.Url.Contains("/Admin/Admin") || admin!.Status >= 400, page.Url);
        lock (errors) { errors.Clear(); }

        await page.GotoAsync("/Forums");
        await page.Locator("a[href*='/Forums/forum/']").First.ClickAsync();
        await page.Locator("a[href*='posttopic' i], a[href*='post-topic' i]").First.ClickAsync();
        await page.FillAsync("#Input_TopicSubject", "Hello from Oqtane");
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        await page.EvaluateAsync("""
            () => {
                const area = document.querySelector('textarea[name="Input.Editor"]');
                const editor = window.sceditor?.instance?.(area);
                if (editor) { editor.val('Posted by an Oqtane user'); editor.updateOriginal(); } else { area.value = 'Posted by an Oqtane user'; }
            }
            """);
        // the cookie notice is above the buttons
        await page.EvaluateAsync("() => document.querySelectorAll('.cookie-alert, #cookieConsent, [class*=cookie]').forEach(e => e.remove())");
        await page.Locator("button.btn-spinner[formaction*='PostReply' i]").ClickAsync();
        await page.WaitForURLAsync(url => url.Contains("/topic/") || url.Contains("/post/"));
        Check("alice: posted a topic", (await page.ContentAsync()).Contains("Posted by an Oqtane user"));

        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        lock (errors) { Check("alice: no failed requests", errors.Count == 0, string.Join(", ", errors)); }

        // an API request with the antiforgery header of the forum
        var preview = await page.EvaluateAsync<string>("""
            async () => {
                const token = document.querySelector('input[name="__RequestVerificationToken"]').value;
                const r = await fetch('/api/User/GetUsers', { method: 'POST',
                    headers: { 'Content-Type': 'application/json', 'RequestVerificationToken': token },
                    body: JSON.stringify({ SearchTerm: 'ali', Page: 0, PageSize: 10 }) });
                return r.status + '|' + await r.text();
            }
            """);
        // 404: the user list is only for admins, a refused token is 400
        Check("alice: forum API accepts the token", preview.StartsWith("404|"), preview);

        var without = await page.EvaluateAsync<int>("""
            async () => (await fetch('/api/User/GetUsers', { method: 'POST', headers: { 'Content-Type': 'application/json' },
                body: '{"SearchTerm":"ali","Page":0,"PageSize":10}' })).status
            """);
        Check("alice: forum API refuses a request without the token", without == 400, without.ToString());

        // the logout of the forum is the logout of the site
        await page.RunAndWaitForResponseAsync(
            () => page.EvaluateAsync("() => document.querySelector('#LogoutForm').submit()"),
            r => r.Request.Method == "POST" && r.Url.EndsWith("/Account/Logout", StringComparison.OrdinalIgnoreCase));
        await page.WaitForURLAsync("**/Forums");
        await page.GotoAsync("/Forums");
        Check("alice: signed out of the forum", await page.Locator("#LogoutForm").CountAsync() == 0);
        var cookies = await page.Context.CookiesAsync();
        Check("alice: the login cookie of Oqtane is gone", cookies.All(c => !c.Name.Contains("Identity.Application")));
    }),
    Flow("site", async page =>
    {
        var response = await page.GotoAsync("/");
        Check("site: home page of Oqtane", response!.Status == 200);
        // the content can be shown after the page is loaded, CountAsync does not wait for it
        var link = page.Locator("a[href='/Forums']:has-text('Open the forum')");
        await link.First.WaitForAsync();
        Check("site: the forum module links to the forum", await link.CountAsync() == 1);
        await link.First.ClickAsync();
        await page.WaitForURLAsync("**/Forums");
        Check("site: the link opens the forum", (await page.ContentAsync()).Contains("Oqtane Test Forum"));
        Check("site: no header of the forum", !response.Headers.ContainsKey("referrer-policy"));
        var avatar = await page.APIRequest.GetAsync("/api/Avatar/GetTextAvatar?userId=2");
        Check("site: text avatar", avatar.Status == 200 && (await avatar.BodyAsync()).Length > 0, avatar.Status.ToString());
        var again = await page.APIRequest.GetAsync("/api/Avatar/GetTextAvatar?userId=2");
        Check("site: text avatar from the cache", (await again.BodyAsync()).Length > 0);
        var hub = await page.APIRequest.PostAsync("/NotificationHub/negotiate?negotiateVersion=1");
        Check("site: hub of the forum is mapped", hub.Status != 404, hub.Status.ToString());
        var category = await page.GotoAsync("/Forums/category/1/test-category");
        Check("site: category url of the forum", category!.Status == 200 && (await page.ContentAsync()).Contains("Oqtane Test Forum"), category.Status.ToString());
        var error = await page.GotoAsync("/Forums/test-throw");
        Check("site: error page of the forum", error!.Status == 500 && (await page.TitleAsync()).StartsWith("500"), error.Status.ToString());
        var missing = await page.GotoAsync("/does-not-exist");
        Check("site: 404 of Oqtane", missing!.Status == 404, missing.Status.ToString());
    }));

Console.WriteLine(failed == 0 ? "all passed" : $"{failed} failed");
return failed == 0 ? 0 : 1;
