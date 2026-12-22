using System.Net.Http.Json;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace MetaScalp.Sdk;

/// <summary>
/// HTTP REST client for MetaScalp API.
/// </summary>
public class MetaScalpClient : IDisposable
{
    private const int PortStart = 17845;
    private const int PortEnd = 17855;

    private readonly HttpClient _http;

    public int Port { get; }

    public MetaScalpClient(int port)
    {
        Port = port;
        _http = new HttpClient { BaseAddress = new Uri($"http://127.0.0.1:{port}") };
    }

    /// <summary>
    /// Scans ports 17845-17855 to find a running MetaScalp instance.
    /// </summary>
    public static async Task<MetaScalpClient> DiscoverAsync(int timeoutMs = 1000, CancellationToken ct = default)
    {
        using var http = new HttpClient { Timeout = TimeSpan.FromMilliseconds(timeoutMs) };
        for (var port = PortStart; port <= PortEnd; port++)
        {
            try
            {
                var res = await http.GetStringAsync($"http://127.0.0.1:{port}/ping", ct);
                var ping = JsonConvert.DeserializeObject<PingResponse>(res);
                if (ping?.App == "MetaScalp")
                    return new MetaScalpClient(port);
            }
            catch
            {
                // try next port
            }
        }

        throw new InvalidOperationException($"MetaScalp not found on ports {PortStart}-{PortEnd}");
    }

    // ---- Discovery ----

    public async Task<PingResponse> PingAsync(CancellationToken ct = default)
        => await GetAsync<PingResponse>("/ping", ct);

    // ---- Connections ----

    public async Task<ConnectionsResponse> GetConnectionsAsync(CancellationToken ct = default)
        => await GetAsync<ConnectionsResponse>("/api/connections", ct);

    public async Task<ConnectionDto> GetConnectionAsync(long connectionId, CancellationToken ct = default)
        => await GetAsync<ConnectionDto>($"/api/connections/{connectionId}", ct);

    // ---- Market Data Queries ----

    public async Task<TickersResponse> GetTickersAsync(long connectionId, bool refresh = false, CancellationToken ct = default)
        => await GetAsync<TickersResponse>($"/api/connections/{connectionId}/tickers{(refresh ? "?Refresh=true" : "")}", ct);

    // ---- Trading Data ----

    /// <summary>
    /// Open orders of a connection. With a ticker: that ticker. With a null / empty ticker (MC-1131): every open order of the
    /// account, read the way the Orders window reads them after a restart (<see cref="OrdersResponse.AccountWide"/>).
    /// </summary>
    public async Task<OrdersResponse> GetOrdersAsync(long connectionId, string? ticker, CancellationToken ct = default)
        => string.IsNullOrEmpty(ticker)
            ? await GetAsync<OrdersResponse>($"/api/connections/{connectionId}/orders", ct)
            : await GetAsync<OrdersResponse>($"/api/connections/{connectionId}/orders?Ticker={Uri.EscapeDataString(ticker)}", ct);

    public async Task<PositionsResponse> GetPositionsAsync(long connectionId, CancellationToken ct = default)
        => await GetAsync<PositionsResponse>($"/api/connections/{connectionId}/positions", ct);

    public async Task<BalanceResponse> GetBalanceAsync(long connectionId, CancellationToken ct = default)
        => await GetAsync<BalanceResponse>($"/api/connections/{connectionId}/balance", ct);

    // ---- Order Execution ----

    public async Task<PlaceOrderResponse> PlaceOrderAsync(long connectionId, PlaceOrderRequest request, CancellationToken ct = default)
        => await PostAsync<PlaceOrderResponse>($"/api/connections/{connectionId}/orders", request, ct);

    public async Task CancelOrderAsync(long connectionId, CancelOrderRequest request, CancellationToken ct = default)
        => await PostAsync<object>($"/api/connections/{connectionId}/orders/cancel", request, ct);

    // ---- Combo ----

    /// <summary>
    /// Opens a combo layout: <see cref="ComboRequest.Ticker"/> (one combo) or <see cref="ComboRequest.Tickers"/>
    /// (one per ticker, in order, validated all-or-nothing). A ticker of a ticker bundle (Settings → Combo window,
    /// MC-1191) opens the books of every ticker of the bundle plus the bundle instruments, as the UI does; the
    /// all-or-nothing check counts a ticker eligible when it or its bundle opens a book.
    /// <see cref="ComboRequest.Connections"/> opens exactly
    /// these books, in this order; <see cref="ComboRequest.Exchanges"/> opens every active connection of those
    /// exchanges where the ticker trades (<see cref="ComboRequest.Market"/> narrows them to one market, a
    /// <see cref="ComboExchange"/> with a market gives one exchange its own). <see cref="ComboRequest.Legs"/> opens an
    /// arbitrage pair; a pair that cannot open throws <see cref="MetaScalpApiException"/> whose
    /// <see cref="MetaScalpApiException.Body"/> lists the failing legs and their «reason». Unset fields are not sent, so
    /// older terminals still accept the call.
    /// </summary>
    public async Task<ComboResponse> OpenComboAsync(ComboRequest request, CancellationToken ct = default)
        => await PostAsync<ComboResponse>("/api/combo", request, ct);

    // ---- Windows and documents ----

    /// <summary>
    /// Opens ONE terminal window (POST /api/ui/windows) and returns where it landed. A «chart» or «tradingViewChart»
    /// given <see cref="OpenWindowRequest.ConnectionId"/> + <see cref="OpenWindowRequest.Ticker"/> opens already showing
    /// that instrument; without them it opens empty, as before; so does a «timeAndSales» tape (MC-1127). Unset fields are not sent.
    /// </summary>
    public async Task<OpenWindowResponse> OpenWindowAsync(OpenWindowRequest request, CancellationToken ct = default)
        => await PostAsync<OpenWindowResponse>("/api/ui/windows", request, ct);

    /// <summary>
    /// Switches ONE open order book or chart (its externalId from GET /api/ui/state) to a ticker, as the user's own pick
    /// in its header does: an unlinked or empty document takes it, a linked one moves its whole link group. The link
    /// number never changes. <paramref name="connectionId"/> omitted: the document's own connection.
    /// </summary>
    public async Task SetDocumentTickerAsync(string externalId, string ticker, long? connectionId = null, CancellationToken ct = default)
        => await PutAsync<object>($"/api/ui/documents/{Uri.EscapeDataString(externalId)}/ticker",
            new SetDocumentTickerRequest { Ticker = ticker, ConnectionId = connectionId }, ct);

    // ---- Quick layout, combo chart, order book replay ----

    /// <summary>
    /// Opens a quick layout, as the «+» menu does: a tab with a grid of empty order books (rows 1-4, columns 1-20),
    /// each with a linked chart when <see cref="QuickLayoutRequest.WithCharts"/> is on. Returns the window, the tab and
    /// its documents by cell; fill a book with <see cref="SetDocumentTickerAsync"/>. 400 on a field out of range, 404
    /// for a <see cref="QuickLayoutRequest.WindowId"/> that is not open. Unset fields are not sent.
    /// </summary>
    public Task<QuickLayoutResponse> OpenQuickLayoutAsync(QuickLayoutRequest request, CancellationToken ct = default)
        => PostAsync<QuickLayoutResponse>("/api/ui/quick-layouts", request, ct);

    /// <summary>
    /// Opens a combo chart, as the order book's «Open combo chart» does: one window, one tab named after the ticker,
    /// 4 charts. GET /api/ui/state marks the window «isComboChart: true».
    /// </summary>
    public Task<ComboChartResponse> OpenComboChartAsync(long connectionId, string ticker, CancellationToken ct = default)
        => PostAsync<ComboChartResponse>("/api/ui/combo-charts", new ComboChartRequest { ConnectionId = connectionId, Ticker = ticker }, ct);

    /// <summary>
    /// Is the market recorded by the order book replay, and which hours / periods: what the replay picker shows.
    /// Without <paramref name="from"/> / <paramref name="to"/> the last 31 days up to now; at most 93 days. The replay
    /// service unreachable answers 502.
    /// </summary>
    /// <param name="from">Start of the range (sent as Unix milliseconds). <c>null</c> = not sent.</param>
    /// <param name="to">End of the range (sent as Unix milliseconds). <c>null</c> = now.</param>
    public Task<ReplayAvailabilityResponse> GetReplayAvailabilityAsync(long connectionId, string ticker,
        DateTimeOffset? from = null, DateTimeOffset? to = null, CancellationToken ct = default)
    {
        var qs = new List<string> { $"Ticker={Uri.EscapeDataString(ticker)}" };
        if (from is not null) qs.Add($"From={from.Value.ToUnixTimeMilliseconds()}");
        if (to is not null) qs.Add($"To={to.Value.ToUnixTimeMilliseconds()}");
        return GetAsync<ReplayAvailabilityResponse>($"/api/connections/{connectionId}/replay/availability?{string.Join("&", qs)}", ct);
    }

    /// <summary>
    /// Plays a recorded period over ONE open order book (its externalId), as the replay picker's Play does; a replay
    /// already shown there is replaced. The period is 1 minute to 24 hours, not in the future. 400 for a chart, a book
    /// without the History button or a period with nothing recorded; 404 for an unknown document or a book whose tab
    /// is not shown.
    /// </summary>
    /// <param name="speed">0.25, 0.5, 1, 2, 4 or 10; <c>null</c> = 1.</param>
    /// <param name="autoPlay"><c>null</c> = true (plays once downloaded); false = paused at the start.</param>
    public Task<ReplayState> StartReplayAsync(string externalId, DateTimeOffset from, DateTimeOffset to,
        double? speed = null, bool? autoPlay = null, CancellationToken ct = default)
        => PostAsync<ReplayState>($"/api/ui/documents/{Uri.EscapeDataString(externalId)}/replay",
            new StartReplayRequest
            {
                From = from.ToUnixTimeMilliseconds(),
                To = to.ToUnixTimeMilliseconds(),
                Speed = speed,
                AutoPlay = autoPlay
            }, ct);

    /// <summary>The replay of an order book as its player bar shows it. 409 when no replay is running there.</summary>
    public Task<ReplayState> GetReplayStatusAsync(string externalId, CancellationToken ct = default)
        => GetAsync<ReplayState>($"/api/ui/documents/{Uri.EscapeDataString(externalId)}/replay", ct);

    /// <summary>
    /// The player bar's play / pause, speed menu and strip click; give at least one. Returns the state after the
    /// change. 409 while the period still downloads (the error body carries the state in «replay») or with no replay.
    /// </summary>
    /// <param name="playing">true = play, false = pause; <c>null</c> = not sent.</param>
    /// <param name="speed">0.25, 0.5, 1, 2, 4 or 10; <c>null</c> = not sent.</param>
    /// <param name="seek">A moment inside the period (sent as Unix milliseconds); <c>null</c> = not sent.</param>
    public Task<ReplayState> ControlReplayAsync(string externalId, bool? playing = null, double? speed = null,
        DateTimeOffset? seek = null, CancellationToken ct = default)
        => PostAsync<ReplayState>($"/api/ui/documents/{Uri.EscapeDataString(externalId)}/replay/control",
            new ControlReplayRequest { Playing = playing, Speed = speed, Seek = seek?.ToUnixTimeMilliseconds() }, ct);

    /// <summary>The player bar's close button: the book is live again. 409 when no replay is running there.</summary>
    public Task<StopReplayResponse> StopReplayAsync(string externalId, CancellationToken ct = default)
        => PostAsync<StopReplayResponse>($"/api/ui/documents/{Uri.EscapeDataString(externalId)}/replay/stop", new { }, ct);

    // ---- Order Book Settings ----

    public Task<OrderBookSettingsResponse> GetOrderBookSettingsAsync(long connectionId, string ticker, CancellationToken ct = default)
        => GetAsync<OrderBookSettingsResponse>($"/api/connections/{connectionId}/orderbook-settings?Ticker={Uri.EscapeDataString(ticker)}", ct);

    public Task<OrderBookSettingsResponse> UpdateOrderBookSettingsAsync(long connectionId, string ticker, OrderBookSettingsDto settings, CancellationToken ct = default)
        => PutAsync<OrderBookSettingsResponse>($"/api/connections/{connectionId}/orderbook-settings?Ticker={Uri.EscapeDataString(ticker)}", settings, ct);

    // ---- Order Book Snapshot (one-shot fresh REST fetch) ----

    /// <summary>
    /// Fetches a fresh order book snapshot directly from the exchange REST endpoint.
    /// Each call performs one exchange REST request — no cache, no subscription side effects.
    /// Intended as a one-shot complement to <c>SubscribeOrderBook(..., fetchSnapshot: false)</c>:
    /// subscribe to deltas cheaply, then call this once per ticker when you actually need to seed state.
    /// Throws <see cref="MetaScalpApiException"/> with status <c>501</c> for exchanges that don't
    /// expose a REST snapshot endpoint (e.g. Bybit USDT Perpetual).
    /// </summary>
    /// <param name="zoomIndex">Price aggregation factor. <c>0</c>/<c>1</c> = no aggregation; <c>&gt; 1</c> = bucket and sum sizes.</param>
    /// <param name="depthLevels">Top-N price levels per side after zoom + percent. Must be ≥ 1 when specified.</param>
    /// <param name="depthPercent">Per-side band as a percentage anchored on best ask / best bid. Must be &gt; 0 when specified.</param>
    public Task<OrderBookSnapshotResponse> GetOrderBookSnapshotAsync(long connectionId, string ticker,
        int zoomIndex = 0, int? depthLevels = null, decimal? depthPercent = null, CancellationToken ct = default)
    {
        var qs = new List<string> { $"Ticker={Uri.EscapeDataString(ticker)}" };
        if (zoomIndex > 0) qs.Add($"ZoomIndex={zoomIndex}");
        if (depthLevels is not null) qs.Add($"DepthLevels={depthLevels}");
        if (depthPercent is not null) qs.Add($"DepthPercent={depthPercent.Value.ToString(System.Globalization.CultureInfo.InvariantCulture)}");
        return GetAsync<OrderBookSnapshotResponse>($"/api/connections/{connectionId}/orderbook-snapshot?{string.Join("&", qs)}", ct);
    }

    // ---- Clusters ----

    /// <summary>
    /// Fetches the cluster (volume profile / footprint) snapshot for a ticker at a timeframe.
    /// The response always holds 100 time columns, oldest first. By default only the newest 10 carry data
    /// (the cluster backend's default page); pass <paramref name="columns"/> (up to 100) to fill more history.
    /// Each extra 5 columns is one more backend request, so deep fills take longer.
    /// </summary>
    /// <param name="timeFrame">One of <c>S30</c>, <c>M1</c>, <c>M5</c>, <c>M10</c>, <c>M15</c>, <c>M30</c>, <c>H1</c>, <c>H4</c>, <c>D1</c>.</param>
    /// <param name="zoomIndex">Price aggregation factor. <c>1</c> = raw price levels; <c>&gt; 1</c> = bucket into <c>zoomIndex × PriceIncrement</c> and sum sizes.</param>
    /// <param name="columns">History depth counted back from the newest column (1 = newest). <c>null</c>/<c>0</c> = the backend default page (10). Values above 100 are clamped by the server.</param>
    public Task<ClusterSnapshotResponse> GetClusterSnapshotAsync(long connectionId, string ticker, string timeFrame,
        int zoomIndex = 1, int? columns = null, CancellationToken ct = default)
    {
        var qs = new List<string> { $"Ticker={Uri.EscapeDataString(ticker)}", $"TimeFrame={timeFrame}" };
        if (zoomIndex > 1) qs.Add($"ZoomIndex={zoomIndex}");
        if (columns is > 0) qs.Add($"Columns={columns}");
        return GetAsync<ClusterSnapshotResponse>($"/api/connections/{connectionId}/cluster-snapshot?{string.Join("&", qs)}", ct);
    }

    // ---- Open interest (MC-898) ----

    /// <summary>Current open interest in base coin (derivative venues with open interest; other markets answer 501 with a reason).</summary>
    public Task<OpenInterestUpdateData> GetOpenInterestAsync(long connectionId, string ticker, CancellationToken ct = default)
        => GetAsync<OpenInterestUpdateData>($"/api/connections/{connectionId}/open-interest?Ticker={Uri.EscapeDataString(ticker)}", ct);

    /// <summary>Open-interest history (M5, M15, M30, H1, H4, D1; seconds, M1, M3 answer HistoryAvailable = false), base coin, oldest first.</summary>
    public Task<OpenInterestHistoryResponse> GetOpenInterestHistoryAsync(long connectionId, string ticker, string timeFrame, CancellationToken ct = default)
        => GetAsync<OpenInterestHistoryResponse>($"/api/connections/{connectionId}/open-interest/history?Ticker={Uri.EscapeDataString(ticker)}&TimeFrame={timeFrame}", ct);

    /// <summary>
    /// Open interest by the second (MET-2380): open / high / low / close candles from MetaScalp's cluster service, not
    /// from the exchange. Base coin, oldest first; a candle's Time is its START. Without <paramref name="from"/> /
    /// <paramref name="to"/> the newest 1000 candles up to now; <paramref name="from"/> alone = from that time up to now.
    /// The service keeps one day. When it has nothing for the request the answer is CandlesAvailable = false with a
    /// Reason and no candles; a service failure answers 502.
    /// </summary>
    /// <param name="timeFrame">One of <c>S1</c>, <c>S5</c>, <c>S10</c>, <c>S15</c>, <c>S30</c>; any other answers 400.</param>
    /// <param name="from">Start of the range (sent as Unix milliseconds). <c>null</c> = not sent.</param>
    /// <param name="to">End of the range, not earlier than <paramref name="from"/> (sent as Unix milliseconds). <c>null</c> = now.</param>
    public Task<OpenInterestCandlesResponse> GetOpenInterestCandlesAsync(long connectionId, string ticker, string timeFrame,
        DateTimeOffset? from = null, DateTimeOffset? to = null, CancellationToken ct = default)
    {
        var qs = new List<string> { $"Ticker={Uri.EscapeDataString(ticker)}", $"TimeFrame={timeFrame}" };
        if (from is not null) qs.Add($"From={from.Value.ToUnixTimeMilliseconds()}");
        if (to is not null) qs.Add($"To={to.Value.ToUnixTimeMilliseconds()}");
        return GetAsync<OpenInterestCandlesResponse>($"/api/connections/{connectionId}/open-interest/candles?{string.Join("&", qs)}", ct);
    }

    // ---- Signal Levels ----

    public Task<SignalLevelsResponse> GetSignalLevelsAsync(long connectionId, string ticker, CancellationToken ct = default)
        => GetAsync<SignalLevelsResponse>($"/api/connections/{connectionId}/signal-levels?Ticker={Uri.EscapeDataString(ticker)}", ct);

    public Task PlaceSignalLevelAsync(long connectionId, PlaceSignalLevelRequest request, CancellationToken ct = default)
        => PostAsync<object>($"/api/connections/{connectionId}/signal-levels", request, ct);

    public Task RemoveSignalLevelAsync(long connectionId, long signalLevelId, CancellationToken ct = default)
        => DeleteAsync<object>($"/api/connections/{connectionId}/signal-levels/{signalLevelId}", ct);

    public Task RemoveAllSignalLevelsAsync(long connectionId, string ticker, CancellationToken ct = default)
        => DeleteAsync<object>($"/api/connections/{connectionId}/signal-levels?Ticker={Uri.EscapeDataString(ticker)}", ct);

    public Task RemoveTriggeredSignalLevelsAsync(CancellationToken ct = default)
        => DeleteAsync<object>("/api/signal-levels/triggered", ct);

    // ---- Appearance (Settings -> Display) ----

    /// <summary>Active theme id, every theme and the general display options.</summary>
    public Task<AppearanceState> GetAppearanceAsync(CancellationToken ct = default)
        => GetAsync<AppearanceState>("/api/appearance", ct);

    /// <summary>Font families the <c>Font</c> option accepts (custom fonts first, then installed system fonts).</summary>
    public Task<FontFamiliesResponse> GetFontFamiliesAsync(CancellationToken ct = default)
        => GetAsync<FontFamiliesResponse>("/api/appearance/font-families", ct);

    /// <summary>Changes only the non-null options; applied at once. 400 on a bad value or range (nothing saved).</summary>
    public Task<AppearanceGeneral> UpdateAppearanceGeneralAsync(AppearanceGeneralUpdate update, CancellationToken ct = default)
        => PutAsync<AppearanceGeneral>("/api/appearance/general", update, ct);

    /// <summary>Makes the theme active in the running terminal (kept after a restart). 404 for an unknown id.</summary>
    public Task<AppearanceTheme> SetActiveThemeAsync(long themeId, CancellationToken ct = default)
        => PutAsync<AppearanceTheme>("/api/appearance/active-theme", new { themeId }, ct);

    /// <summary>
    /// Creates an editable copy of <see cref="CreateThemeRequest.CopyFromThemeId"/> (default: the active theme);
    /// no name = «&lt;source&gt; (N)». The copy is not activated.
    /// </summary>
    public Task<AppearanceTheme> CreateThemeAsync(CreateThemeRequest? request = null, CancellationToken ct = default)
        => PostAsync<AppearanceTheme>("/api/appearance/themes", request ?? new CreateThemeRequest(), ct);

    /// <summary>Renames an own theme. 409 for a built-in theme (copy it first).</summary>
    public Task<AppearanceTheme> RenameThemeAsync(long themeId, string name, CancellationToken ct = default)
        => PutAsync<AppearanceTheme>($"/api/appearance/themes/{themeId}", new { name }, ct);

    /// <summary>Deletes an own theme; deleting the active one activates its neighbour. 409 built-in, 400 last theme.</summary>
    public Task<DeleteThemeResponse> DeleteThemeAsync(long themeId, CancellationToken ct = default)
        => DeleteAsync<DeleteThemeResponse>($"/api/appearance/themes/{themeId}", ct);

    /// <summary>Every colour row of the four Display colour sections.</summary>
    public Task<ThemeColorsResponse> GetThemeColorsAsync(long themeId, CancellationToken ct = default)
        => GetAsync<ThemeColorsResponse>($"/api/appearance/themes/{themeId}/colors", ct);

    /// <summary>
    /// Writes colour rows: key -> <c>#RRGGBB</c> / <c>#AARRGGBB</c> (<c>Light</c> / <c>Dark</c> for the two choice rows).
    /// All-or-nothing: one bad key or value = 400 and nothing is saved. 409 for a built-in theme.
    /// </summary>
    public Task<ThemeColorsResponse> UpdateThemeColorsAsync(long themeId, IDictionary<string, string> colors, CancellationToken ct = default)
        => PutAsync<ThemeColorsResponse>($"/api/appearance/themes/{themeId}/colors", new { colors }, ct);

    /// <summary>Every «Fonts» row: element, group, label, size, bold, italic, color, hasStyle.</summary>
    public Task<ThemeTextStylesResponse> GetThemeTextStylesAsync(long themeId, CancellationToken ct = default)
        => GetAsync<ThemeTextStylesResponse>($"/api/appearance/themes/{themeId}/text-styles", ct);

    /// <summary>Writes «Fonts» rows: element -> size (8-20) / bold / italic / color; the two chip-background rows take color only.</summary>
    public Task<ThemeTextStylesResponse> UpdateThemeTextStylesAsync(long themeId, IDictionary<string, AppearanceTextStyleUpdate> textStyles,
        CancellationToken ct = default)
        => PutAsync<ThemeTextStylesResponse>($"/api/appearance/themes/{themeId}/text-styles", new { textStyles }, ct);

    // ---- Chart settings (Settings -> Chart) ----

    /// <summary>
    /// Every row of Settings -> Chart, the open-interest pane (<see cref="ChartSettings.OpenInterestDisplayMode"/>) among
    /// them, plus <see cref="ChartSettings.Allowed"/>: the names and limits each choice row takes. Terminal-wide: one
    /// value for every chart.
    /// </summary>
    public Task<ChartSettings> GetChartSettingsAsync(CancellationToken ct = default)
        => GetAsync<ChartSettings>("/api/chart-settings", ct);

    /// <summary>
    /// Changes only the non-null rows (a row sent with its current value is not written). Choice rows take a name from
    /// <see cref="ChartSettings.Allowed"/>, in any letter case. Returns the rows after the change plus
    /// <see cref="ChartSettings.Changed"/> - the fields this request changed. 400 on an unknown name or a number out of
    /// range (nothing saved).
    /// </summary>
    public Task<ChartSettings> UpdateChartSettingsAsync(ChartSettingsUpdate update, CancellationToken ct = default)
        => PutAsync<ChartSettings>("/api/chart-settings", update, ct);

    // ---- Settings pages (MC-1132): General, Combo, Recording, Sound notifications, Hotkeys ----

    /// <summary>Settings -&gt; General («Общие»): the order book FPS, magnetic windows, the close confirmations, the warning before closing with active orders or positions, the clock on every window, order drag and drop, zoom presets, the volume bar edges (amountBarFillEdge / clusterBarFillEdge) and the volume number edges (amountTextEdge / clusterTextEdge, Left / Right, MC-1172), tab / position panel placement, centering, saving clusters locally, priceChangePercentDecimals (Adaptive / 0 / 1 / 2); allowShortOnSpotMarket is read only. Rows as the page shows them plus "allowed".</summary>
    public Task<JObject> GetGeneralSettingsAsync(CancellationToken ct = default)
        => GetAsync<JObject>("/api/settings/general", ct);

    /// <summary>Changes only the given rows (all checked first; 400 and nothing saved on a wrong one). Returns the rows plus "changed".</summary>
    public Task<JObject> UpdateGeneralSettingsAsync(object update, CancellationToken ct = default)
        => PutAsync<JObject>("/api/settings/general", update, ct);

    /// <summary>Settings -&gt; General -&gt; Combo: where a combo opens, its chart, sizes, order books per combo window, headers, linking, venue selection and the exchange list (exchanges: [{ marketId, included }]). Rows as the page shows them plus "allowed".</summary>
    public Task<JObject> GetComboSettingsAsync(CancellationToken ct = default)
        => GetAsync<JObject>("/api/settings/combo", ct);

    /// <summary>Changes only the given rows (all checked first; 400 and nothing saved on a wrong one). Returns the rows plus "changed".</summary>
    public Task<JObject> UpdateComboSettingsAsync(object update, CancellationToken ct = default)
        => PutAsync<JObject>("/api/settings/combo", update, ct);

    /// <summary>Settings -&gt; General -&gt; Recording: frames per second, quality, the instant-replay buffer; the output folder and the microphone are read only. Rows as the page shows them plus "allowed".</summary>
    public Task<JObject> GetRecordingSettingsAsync(CancellationToken ct = default)
        => GetAsync<JObject>("/api/settings/recording", ct);

    /// <summary>Changes only the given rows (all checked first; 400 and nothing saved on a wrong one). Returns the rows plus "changed".</summary>
    public Task<JObject> UpdateRecordingSettingsAsync(object update, CancellationToken ct = default)
        => PutAsync<JObject>("/api/settings/recording", update, ct);

    /// <summary>Settings -&gt; Sound notifications: per event (Trade, SignalLevel, LargeAmount1, LargeAmount2, LargeAmountTicks, IcebergDetected) allowRepeat, duration (1-60 s) and a built-in sound name. Rows as the page shows them plus "allowed".</summary>
    public Task<JObject> GetSoundSettingsAsync(CancellationToken ct = default)
        => GetAsync<JObject>("/api/settings/sounds", ct);

    /// <summary>Changes only the given rows (all checked first; 400 and nothing saved on a wrong one). Returns the rows plus "changed".</summary>
    public Task<JObject> UpdateSoundSettingsAsync(object update, CancellationToken ct = default)
        => PutAsync<JObject>("/api/settings/sounds", update, ct);

    /// <summary>Every hotkey action of the common, order book and chart pages with its key, or bound = false, plus "settings" (mouseTradingMode, bestPriceLimitHotkeysFollowClosingMode). Read only.</summary>
    public Task<JObject> GetHotkeysAsync(CancellationToken ct = default)
        => GetAsync<JObject>("/api/settings/hotkeys", ct);

    // ---- Arbitrage / TWAP screener tables, merged screener table (MC-1130, read only) ----

    /// <summary>
    /// The Arbitrage screener window's pairs, in its order. No filter = the window's saved settings; a filter is a setting
    /// of the window by its name and applies to this read only, e.g. <c>{ ["netSpreadMin"] = "1", ["search"] = "ETH" }</c>.
    /// Each row carries both legs in the terminal's names and <c>comboLegs</c> (a POST /api/combo <c>legs</c> value as it
    /// is). 400 names a wrong filter; 503 = the feed is not reachable (with the reason).
    /// </summary>
    public Task<Newtonsoft.Json.Linq.JObject> GetArbitrageScreenerAsync(IDictionary<string, string>? filters = null, CancellationToken ct = default)
        => GetAsync<Newtonsoft.Json.Linq.JObject>("/api/arbitrage-screener/data" + FiltersQuery(filters), ct);

    /// <summary>The Arbitrage screener window's saved settings and every filter name a read takes.</summary>
    public Task<Newtonsoft.Json.Linq.JObject> GetArbitrageScreenerSettingsAsync(CancellationToken ct = default)
        => GetAsync<Newtonsoft.Json.Linq.JObject>("/api/arbitrage-screener/settings", ct);

    /// <summary>The TWAP screener window's lines (filtered, grouped by coin, sorted as the window), e.g. search / side filters.</summary>
    public Task<Newtonsoft.Json.Linq.JObject> GetTwapScreenerAsync(IDictionary<string, string>? filters = null, CancellationToken ct = default)
        => GetAsync<Newtonsoft.Json.Linq.JObject>("/api/twap-screener/data" + FiltersQuery(filters), ct);

    /// <summary>The TWAP screener window's saved settings and every filter name a read takes.</summary>
    public Task<Newtonsoft.Json.Linq.JObject> GetTwapScreenerSettingsAsync(CancellationToken ct = default)
        => GetAsync<Newtonsoft.Json.Linq.JObject>("/api/twap-screener/settings", ct);

    /// <summary>The joined rows a screener window with these templates checked shows, each with <c>templateNames</c>.</summary>
    public Task<Newtonsoft.Json.Linq.JObject> GetScreenerMergedDataAsync(IEnumerable<long> templateIds, CancellationToken ct = default)
        => GetAsync<Newtonsoft.Json.Linq.JObject>("/api/screener/data?templateIds=" + Uri.EscapeDataString(string.Join(",", templateIds)), ct);

    private static string FiltersQuery(IDictionary<string, string>? filters)
    {
        if (filters == null || filters.Count == 0) return "";
        return "?" + string.Join("&", filters.Select(f => Uri.EscapeDataString(f.Key) + "=" + Uri.EscapeDataString(f.Value)));
    }

    // ---- Trades history and PnL (MC-1131; reads of what the terminal holds, no exchange request) ----

    /// <summary>
    /// The Trades window's rows with its filters and paging, plus the totals of profit and commission of the whole filter.
    /// Dates: Unix milliseconds or ISO 8601; direction: Long / Short; pageSize 1-100 (default 15).
    /// </summary>
    public Task<Newtonsoft.Json.Linq.JObject> GetTradesAsync(IEnumerable<long>? connectionIds = null, string? ticker = null,
        string? direction = null, string? closeDateFrom = null, string? closeDateTo = null, int? page = null, int? pageSize = null,
        CancellationToken ct = default)
    {
        var query = new List<string>();
        if (connectionIds != null && connectionIds.Any()) query.Add("connectionIds=" + string.Join(",", connectionIds));
        if (!string.IsNullOrEmpty(ticker)) query.Add("ticker=" + Uri.EscapeDataString(ticker));
        if (!string.IsNullOrEmpty(direction)) query.Add("direction=" + Uri.EscapeDataString(direction));
        if (!string.IsNullOrEmpty(closeDateFrom)) query.Add("closeDateFrom=" + Uri.EscapeDataString(closeDateFrom));
        if (!string.IsNullOrEmpty(closeDateTo)) query.Add("closeDateTo=" + Uri.EscapeDataString(closeDateTo));
        if (page != null) query.Add("page=" + page);
        if (pageSize != null) query.Add("pageSize=" + pageSize);
        return GetAsync<Newtonsoft.Json.Linq.JObject>(query.Count == 0 ? "/api/trades" : "/api/trades?" + string.Join("&", query), ct);
    }

    /// <summary>The orders (fills) the Trades window shows under one trade.</summary>
    public Task<Newtonsoft.Json.Linq.JObject> GetTradeOrdersAsync(long tradeId, CancellationToken ct = default)
        => GetAsync<Newtonsoft.Json.Linq.JObject>($"/api/trades/{tradeId}/orders", ct);

    /// <summary>
    /// The Finres (PnL) window's values now, per connection and coin (every coin, the hidden ones too). A connection with
    /// nothing held yet has <c>known: false</c> and a <c>reason</c>.
    /// </summary>
    public Task<Newtonsoft.Json.Linq.JObject> GetFinresAsync(long? connectionId = null, CancellationToken ct = default)
        => GetAsync<Newtonsoft.Json.Linq.JObject>(connectionId == null ? "/api/finres" : $"/api/finres?connectionId={connectionId}", ct);

    // ---- Aggregated order book ----

    /// <summary>
    /// Adds an aggregated order book (one ladder that merges the books of one coin from several connections) to a
    /// workspace tab, as the "+" menu item does. With ConnectionId + Ticker it opens on that coin and trades on that
    /// connection; SourceConnectionIds are the merged connections in the order the book shows them. No order is placed.
    /// 404 on an unknown tab; 400 (nothing added) on a source the book does not offer for the coin.
    /// </summary>
    public Task<AggregatedOrderBookResponse> OpenAggregatedOrderBookAsync(OpenAggregatedOrderBookRequest request, CancellationToken ct = default)
        => PostAsync<AggregatedOrderBookResponse>("/api/ui/aggregated-order-books", request, ct);

    /// <summary>
    /// Sets the merged connections (set and order) and/or the main connection of an open aggregated order book; the
    /// book applies it at once and keeps it after a restart. 400 (nothing changed) on a connection it does not offer.
    /// </summary>
    public Task<AggregatedOrderBookResponse> SetAggregatedOrderBookSourcesAsync(string externalId, AggregatedOrderBookSourcesRequest request,
        CancellationToken ct = default)
        => PutAsync<AggregatedOrderBookResponse>($"/api/ui/aggregated-order-books/{Uri.EscapeDataString(externalId)}/sources", request, ct);

    // ---- HTTP Helpers ----

    // ---- Trading and account actions (MC-1260). Real money: each runs the terminal's own gesture. ----

    /// <summary>Closes the position as the order book's button does.</summary>
    public Task<TradingActionResult> ClosePositionAsync(long connectionId, string ticker, CancellationToken ct = default)
        => PostAsync<TradingActionResult>($"/api/connections/{connectionId}/positions/close", new { ticker }, ct);

    /// <summary>Closes the position, or cancels limit and stop orders when there is none.</summary>
    public Task<TradingActionResult> CloseOrCancelAsync(long connectionId, string ticker, CancellationToken ct = default)
        => PostAsync<TradingActionResult>($"/api/connections/{connectionId}/positions/close-or-cancel", new { ticker }, ct);

    /// <summary>Reverses the position (close, then the same size the other way).</summary>
    public Task<TradingActionResult> ReversePositionAsync(long connectionId, string ticker, CancellationToken ct = default)
        => PostAsync<TradingActionResult>($"/api/connections/{connectionId}/positions/reverse", new { ticker }, ct);

    /// <summary>Stop-loss at the entry price.</summary>
    public Task<TradingActionResult> MoveStopToBreakEvenAsync(long connectionId, string ticker, CancellationToken ct = default)
        => PostAsync<TradingActionResult>($"/api/connections/{connectionId}/positions/break-even", new { ticker }, ct);

    /// <summary>Re-reads the position from the exchange. Places no order.</summary>
    public Task<TradingActionResult> SyncPositionAsync(long connectionId, string ticker, CancellationToken ct = default)
        => PostAsync<TradingActionResult>($"/api/connections/{connectionId}/positions/sync", new { ticker }, ct);

    /// <summary>Spot: removes the terminal's position record.</summary>
    public Task<TradingActionResult> ResetPositionAsync(long connectionId, string ticker, CancellationToken ct = default)
        => PostAsync<TradingActionResult>($"/api/connections/{connectionId}/positions/reset", new { ticker }, ct);

    /// <summary>Computes and sets the smart leverage.</summary>
    public Task<TradingActionResult> ApplySmartLeverageAsync(long connectionId, string ticker, CancellationToken ct = default)
        => PostAsync<TradingActionResult>($"/api/connections/{connectionId}/smart-leverage", new { ticker }, ct);

    /// <summary>Places or replaces the SL / TP with the position size.</summary>
    public Task<object> SetStopLossTakeProfitAsync(long connectionId, string ticker, string type, decimal price, CancellationToken ct = default)
    {
        var body = new Dictionary<string, object>();
        body["ticker"] = ticker;
        body["type"] = type;
        body["price"] = price;
        return PutAsync<object>($"/api/connections/{connectionId}/positions/sl-tp", body, ct);
    }

    /// <summary>Closes every position (of one connection, or all); optionally cancels orders first.</summary>
    public Task<object> CloseAllPositionsAsync(long? connectionId = null, bool? cancelOrders = null, CancellationToken ct = default)
    {
        var body = new Dictionary<string, object>();
        if (connectionId != null) body["connectionId"] = connectionId;
        if (cancelOrders != null) body["cancelOrders"] = cancelOrders;
        return PostAsync<object>($"/api/positions/close-all", body, ct);
    }

    /// <summary>Moves an order to a new price, same size and type.</summary>
    public Task<object> MoveOrderAsync(long connectionId, string ticker, long orderId, decimal price, CancellationToken ct = default)
    {
        var body = new Dictionary<string, object>();
        body["ticker"] = ticker;
        body["orderId"] = orderId;
        body["price"] = price;
        return PostAsync<object>($"/api/connections/{connectionId}/orders/move", body, ct);
    }

    /// <summary>Cancels the orders matching the filters.</summary>
    public Task<object> CancelOrdersFilteredAsync(long connectionId, string? ticker = null, string? side = null, string[]? types = null, decimal? price = null, CancellationToken ct = default)
    {
        var body = new Dictionary<string, object>();
        if (ticker != null) body["ticker"] = ticker;
        if (side != null) body["side"] = side;
        if (types != null) body["types"] = types;
        if (price != null) body["price"] = price;
        return PostAsync<object>($"/api/connections/{connectionId}/orders/cancel-filtered", body, ct);
    }

    /// <summary>The same filters across every trading connection.</summary>
    public Task<object> CancelOrdersEverywhereAsync(string? side = null, string[]? types = null, CancellationToken ct = default)
    {
        var body = new Dictionary<string, object>();
        if (side != null) body["side"] = side;
        if (types != null) body["types"] = types;
        return PostAsync<object>($"/api/orders/cancel-filtered", body, ct);
    }

    /// <summary>Cancels every open order (of one connection, or all).</summary>
    public Task<object> CancelAllAccountOrdersAsync(long? connectionId = null, CancellationToken ct = default)
    {
        var body = new Dictionary<string, object>();
        if (connectionId != null) body["connectionId"] = connectionId;
        return PostAsync<object>($"/api/orders/cancel-all", body, ct);
    }

    /// <summary>An order sized as the book sizes it.</summary>
    public Task<object> PlaceSizedOrderAsync(long connectionId, string ticker, string side, string? type = null, decimal? price = null, int? workingVolume = null, decimal? sizeUsd = null, decimal? size = null, CancellationToken ct = default)
    {
        var body = new Dictionary<string, object>();
        body["ticker"] = ticker;
        body["side"] = side;
        if (type != null) body["type"] = type;
        if (price != null) body["price"] = price;
        if (workingVolume != null) body["workingVolume"] = workingVolume;
        if (sizeUsd != null) body["sizeUsd"] = sizeUsd;
        if (size != null) body["size"] = size;
        return PostAsync<object>($"/api/connections/{connectionId}/orders/sized", body, ct);
    }

    /// <summary>The multi-order ladder from one price.</summary>
    public Task<object> PlaceLadderAsync(long connectionId, string ticker, string side, decimal price, string? type = null, bool? closing = null, CancellationToken ct = default)
    {
        var body = new Dictionary<string, object>();
        body["ticker"] = ticker;
        body["side"] = side;
        body["price"] = price;
        if (type != null) body["type"] = type;
        if (closing != null) body["closing"] = closing;
        return PostAsync<object>($"/api/connections/{connectionId}/orders/ladder", body, ct);
    }

    /// <summary>Cancels a stop or SL / TP the terminal holds.</summary>
    public Task<object> CancelTerminalOrderAsync(long connectionId, long orderId, CancellationToken ct = default)
    {
        var body = new Dictionary<string, object>();
        body["orderId"] = orderId;
        return PostAsync<object>($"/api/connections/{connectionId}/app-orders/cancel", body, ct);
    }

    /// <summary>Turns a book's trading linkage on or off.</summary>
    public Task<object> SetTradingLinkageAsync(string externalId, bool enabled, CancellationToken ct = default)
    {
        var body = new Dictionary<string, object>();
        body["enabled"] = enabled;
        return PutAsync<object>($"/api/ui/documents/{Uri.EscapeDataString(externalId)}/trading-linkage", body, ct);
    }

    /// <summary>Changes the leverage.</summary>
    public Task<object> SetLeverageAsync(long connectionId, string ticker, decimal leverage, CancellationToken ct = default)
    {
        var body = new Dictionary<string, object>();
        body["ticker"] = ticker;
        body["leverage"] = leverage;
        return PutAsync<object>($"/api/connections/{connectionId}/leverage", body, ct);
    }

    /// <summary>Changes the risk limit.</summary>
    public Task<object> SetRiskLimitAsync(long connectionId, string ticker, decimal riskLimit, CancellationToken ct = default)
    {
        var body = new Dictionary<string, object>();
        body["ticker"] = ticker;
        body["riskLimit"] = riskLimit;
        return PutAsync<object>($"/api/connections/{connectionId}/risk-limit", body, ct);
    }

    /// <summary>Moves a coin between two wallets of one account. Real funds.</summary>
    public Task<object> TransferFundsAsync(long connectionId, string coin, decimal amount, string @from, string @to, CancellationToken ct = default)
    {
        var body = new Dictionary<string, object>();
        body["coin"] = coin;
        body["amount"] = amount;
        body["from"] = @from;
        body["to"] = @to;
        return PostAsync<object>($"/api/connections/{connectionId}/wallets/transfer", body, ct);
    }

    /// <summary>Resets one connection's Finres.</summary>
    public Task<object> ResetFinresAsync(long connectionId, CancellationToken ct = default)
    {
        var body = new Dictionary<string, object>();
        body["connectionId"] = connectionId;
        return PostAsync<object>($"/api/finres/reset", body, ct);
    }

    /// <summary>Hides or shows a coin in Finres.</summary>
    public Task<object> HideFinresCoinAsync(long connectionId, string coin, bool? hidden = null, CancellationToken ct = default)
    {
        var body = new Dictionary<string, object>();
        body["connectionId"] = connectionId;
        body["coin"] = coin;
        if (hidden != null) body["hidden"] = hidden;
        return PostAsync<object>($"/api/finres/hide-coin", body, ct);
    }

    /// <summary>Stops and SL / TP the terminal holds.</summary>
    public Task<object> GetTerminalOrdersAsync(long connectionId, string? ticker = null, CancellationToken ct = default)
        => GetAsync<object>($"/api/connections/{connectionId}/app-orders{(string.IsNullOrEmpty(ticker) ? "" : "?Ticker=" + Uri.EscapeDataString(ticker))}", ct);

    /// <summary>A book's trading linkage.</summary>
    public Task<object> GetTradingLinkageAsync(string externalId, CancellationToken ct = default)
        => GetAsync<object>($"/api/ui/documents/{Uri.EscapeDataString(externalId)}/trading-linkage", ct);

    /// <summary>Current leverage, range, max position, risk limit.</summary>
    public Task<object> GetLeverageAsync(long connectionId, string ticker, CancellationToken ct = default)
        => GetAsync<object>($"/api/connections/{connectionId}/leverage?Ticker={Uri.EscapeDataString(ticker)}", ct);

    /// <summary>The leverage tier table.</summary>
    public Task<object> GetLeverageTiersAsync(long connectionId, string ticker, CancellationToken ct = default)
        => GetAsync<object>($"/api/connections/{connectionId}/leverage-tiers?Ticker={Uri.EscapeDataString(ticker)}", ct);

    /// <summary>The computed smart leverage.</summary>
    public Task<object> GetSmartLeverageAsync(long connectionId, string ticker, CancellationToken ct = default)
        => GetAsync<object>($"/api/connections/{connectionId}/smart-leverage?Ticker={Uri.EscapeDataString(ticker)}", ct);

    /// <summary>Wallets and balances of an account.</summary>
    public Task<object> GetWalletsAsync(long connectionId, CancellationToken ct = default)
        => GetAsync<object>($"/api/connections/{connectionId}/wallets", ct);

    /// <summary>Deletes one trade from the local history.</summary>
    public Task<object> DeleteTradeAsync(long tradeId, CancellationToken ct = default)
        => DeleteAsync<object>($"/api/trades/{tradeId}", ct);

    /// <summary>Deletes the whole local trade history.</summary>
    public Task<object> DeleteAllTradesAsync(CancellationToken ct = default)
        => DeleteAsync<object>($"/api/trades", ct);

    private async Task<T> GetAsync<T>(string path, CancellationToken ct)
    {
        var res = await _http.GetAsync(path, ct);
        var json = await res.Content.ReadAsStringAsync(ct);
        if (!res.IsSuccessStatusCode)
            throw new MetaScalpApiException((int)res.StatusCode, json, path);
        return JsonConvert.DeserializeObject<T>(json)!;
    }

    private async Task<T> DeleteAsync<T>(string path, CancellationToken ct = default)
    {
        var res = await _http.DeleteAsync(path, ct);
        var json = await res.Content.ReadAsStringAsync(ct);
        if (!res.IsSuccessStatusCode)
            throw new MetaScalpApiException((int)res.StatusCode, json, path);
        return JsonConvert.DeserializeObject<T>(json)!;
    }

    private async Task<T> PostAsync<T>(string path, object body, CancellationToken ct)
    {
        var content = new StringContent(JsonConvert.SerializeObject(body), System.Text.Encoding.UTF8, "application/json");
        var res = await _http.PostAsync(path, content, ct);
        var json = await res.Content.ReadAsStringAsync(ct);
        if (!res.IsSuccessStatusCode)
            throw new MetaScalpApiException((int)res.StatusCode, json, path);
        return JsonConvert.DeserializeObject<T>(json)!;
    }

    private async Task<T> PutAsync<T>(string path, object body, CancellationToken ct = default)
    {
        var content = new StringContent(JsonConvert.SerializeObject(body), System.Text.Encoding.UTF8, "application/json");
        var res = await _http.PutAsync(path, content, ct);
        var json = await res.Content.ReadAsStringAsync(ct);
        if (!res.IsSuccessStatusCode)
            throw new MetaScalpApiException((int)res.StatusCode, json, path);
        return JsonConvert.DeserializeObject<T>(json)!;
    }

    public void Dispose()
    {
        _http.Dispose();
    }
}

public class MetaScalpApiException : Exception
{
    public int StatusCode { get; }
    public string Path { get; }

    /// <summary>The raw error body (JSON), e.g. «error», «opened» and «legs» from OpenComboAsync with legs.</summary>
    public string Body { get; }

    public MetaScalpApiException(int statusCode, string error, string path)
        : base($"MetaScalp API error {statusCode} on {path}: {error}")
    {
        StatusCode = statusCode;
        Path = path;
        Body = error;
    }
}
