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

    // ---- Windows, recording, templates, notes, bundles (MC-1263) ----

    /// <summary>Density map settings. The window's saved settings (its own defaults when never saved). Answers {windowId, open, settings}.</summary>
    public Task<JObject> GetDensityMapSettingsAsync(CancellationToken ct = default)
        => GetAsync<JObject>("/api/density-map/settings", ct);

    /// <summary>Change density map settings. Body: any part of `settings`; only non-null fields are applied. An open window shows the change at once and it survives a restart. 400 names the wrong field and the allowed values and writes nothing. Column widths and order are refused. coinOverrides (manual base size in USD per coin key "BTCUSDT_BINANCE_F") and hiddenTickers are replaced whole; exchangeMarkets is merged by exchange + market.</summary>
    public Task<JObject> UpdateDensityMapSettingsAsync(object settings, CancellationToken ct = default)
        => PutAsync<JObject>("/api/density-map/settings", settings, ct);

    /// <summary>Large trades settings. The window's saved settings (its own defaults when never saved). Answers {windowId, open, settings}.</summary>
    public Task<JObject> GetLargeTradesSettingsAsync(CancellationToken ct = default)
        => GetAsync<JObject>("/api/large-trades/settings", ct);

    /// <summary>Change large trades settings. Body: any part of `settings`; only non-null fields are applied. An open window shows the change at once and it survives a restart. 400 names the wrong field and the allowed values and writes nothing. Column widths and order are refused. coinOverrides and hiddenTickers are replaced whole; exchangeMarkets is merged by exchange + market; aggregationMs 0-60000.</summary>
    public Task<JObject> UpdateLargeTradesSettingsAsync(object settings, CancellationToken ct = default)
        => PutAsync<JObject>("/api/large-trades/settings", settings, ct);

    /// <summary>Liquidations settings. The window's saved settings (its own defaults when never saved). Answers {windowId, open, settings}.</summary>
    public Task<JObject> GetLiquidationsSettingsAsync(CancellationToken ct = default)
        => GetAsync<JObject>("/api/liquidations/settings", ct);

    /// <summary>Change liquidations settings. Body: any part of `settings`; only non-null fields are applied. An open window shows the change at once and it survives a restart. 400 names the wrong field and the allowed values and writes nothing. Column widths and order are refused. sortMode 0 time / 1 amount / 2 significance; sizeClass 0 all / 1 significant / 2 large / 3 whales; minImpactBps 0 clears it.</summary>
    public Task<JObject> UpdateLiquidationsSettingsAsync(object settings, CancellationToken ct = default)
        => PutAsync<JObject>("/api/liquidations/settings", settings, ct);

    /// <summary>Notifications window settings. The window's saved settings (its own defaults when never saved). Answers {windowId, open, settings}.</summary>
    public Task<JObject> GetLineNotificationSettingsAsync(CancellationToken ct = default)
        => GetAsync<JObject>("/api/line-notifications/settings", ct);

    /// <summary>Change notifications window settings. Body: any part of `settings`; only non-null fields are applied. An open window shows the change at once and it survives a restart. 400 names the wrong field and the allowed values and writes nothing. Column widths and order are refused. soundSettings and visualSettings hold one switch per event kind (8 kinds).</summary>
    public Task<JObject> UpdateLineNotificationSettingsAsync(object settings, CancellationToken ct = default)
        => PutAsync<JObject>("/api/line-notifications/settings", settings, ct);

    /// <summary>Finres window settings. The window's saved settings (its own defaults when never saved). Answers {windowId, open, settings}.</summary>
    public Task<JObject> GetFinresSettingsAsync(CancellationToken ct = default)
        => GetAsync<JObject>("/api/finres/settings", ct);

    /// <summary>Change finres window settings. Body: any part of `settings`; only non-null fields are applied. An open window shows the change at once and it survives a restart. 400 names the wrong field and the allowed values and writes nothing. Column widths and order are refused.</summary>
    public Task<JObject> UpdateFinresSettingsAsync(object settings, CancellationToken ct = default)
        => PutAsync<JObject>("/api/finres/settings", settings, ct);

    /// <summary>Change arbitrage screener settings. Body: any part of `settings`; only non-null fields are applied. An open window shows the change at once and it survives a restart. 400 names the wrong field and the allowed values and writes nothing. Column widths and order are refused. rows 1-100; tradeSizeUsd 0 clears it; lists are replaced whole.</summary>
    public Task<JObject> UpdateArbitrageScreenerSettingsAsync(object settings, CancellationToken ct = default)
        => PutAsync<JObject>("/api/arbitrage-screener/settings", settings, ct);

    /// <summary>Change TWAP screener settings. Body: any part of `settings`; only non-null fields are applied. An open window shows the change at once and it survives a restart. 400 names the wrong field and the allowed values and writes nothing. Column widths and order are refused. market all/perp/spot; side all/buy/sell.</summary>
    public Task<JObject> UpdateTwapScreenerSettingsAsync(object settings, CancellationToken ct = default)
        => PutAsync<JObject>("/api/twap-screener/settings", settings, ct);

    /// <summary>Time and Sales tape settings. Answers {windowId, open, settings}.</summary>
    public Task<JObject> GetTimeAndSalesSettingsAsync(long windowId, CancellationToken ct = default)
        => GetAsync<JObject>($"/api/time-and-sales/{windowId}/settings", ct);

    /// <summary>Change Time and Sales tape settings. Body: any part of `settings`; only non-null fields are applied. An open window shows the change at once and it survives a restart. 400 names the wrong field and the allowed values and writes nothing. Column widths and order are refused. filters is the list of the three filter slots; columnOrder is refused. windowId = timeAndSalesWindows[].id of GET /api/ui/state.</summary>
    public Task<JObject> UpdateTimeAndSalesSettingsAsync(long windowId, object settings, CancellationToken ct = default)
        => PutAsync<JObject>($"/api/time-and-sales/{windowId}/settings", settings, ct);

    /// <summary>Watchlist settings. Answers {windowId, open, settings}.</summary>
    public Task<JObject> GetWatchlistSettingsAsync(long windowId, CancellationToken ct = default)
        => GetAsync<JObject>($"/api/watchlists/{windowId}/settings", ct);

    /// <summary>Change Watchlist settings. Body: any part of `settings`; only non-null fields are applied. An open window shows the change at once and it survives a restart. 400 names the wrong field and the allowed values and writes nothing. Column widths and order are refused. name, sortBy "Symbol" (the change % column) or "Volume", sortDirection Asc/Desc, autoReSorting.</summary>
    public Task<JObject> UpdateWatchlistSettingsAsync(long windowId, object settings, CancellationToken ct = default)
        => PutAsync<JObject>($"/api/watchlists/{windowId}/settings", settings, ct);

    /// <summary>Positions / Orders / Trades window settings. Answers {windowId, open, settings}.</summary>
    public Task<JObject> GetGridWindowSettingsAsync(long windowId, CancellationToken ct = default)
        => GetAsync<JObject>($"/api/grid-windows/{windowId}/settings", ct);

    /// <summary>Change Positions / Orders / Trades window settings. Body: any part of `settings`; only non-null fields are applied. An open window shows the change at once and it survives a restart. 400 names the wrong field and the allowed values and writes nothing. Column widths and order are refused. columnSettings[{column, isHidden, isMasked}] merged by column; to clear a filter send filterConnectionId 0, filterTicker "" or filterDirection -1; filterClosePeriod 0-3; pageSize 15/30/50/100; statsChartOpen, statsChartLines (Profit, NetProfit, Fee).</summary>
    public Task<JObject> UpdateGridWindowSettingsAsync(long windowId, object settings, CancellationToken ct = default)
        => PutAsync<JObject>($"/api/grid-windows/{windowId}/settings", settings, ct);

    /// <summary>Arbitrage screener action. action: favorite, unfavorite, hidePair, unhidePair (pair = pairId), hideCoin, unhideCoin (coin), sort (column, descending), filter (column, min, max; both omitted removes it).</summary>
    public Task<JObject> ArbitrageScreenerActionAsync(object request, CancellationToken ct = default)
        => PostAsync<JObject>("/api/arbitrage-screener/actions", request, ct);

    /// <summary>TWAP screener action. action: favorite, unfavorite, hideCoin, unhideCoin (coin = "BTC" for both markets or "BTC|perp"), sort, filter.</summary>
    public Task<JObject> TwapScreenerActionAsync(object request, CancellationToken ct = default)
        => PostAsync<JObject>("/api/twap-screener/actions", request, ct);

    /// <summary>Unread notifications. Answers {unread}: the unread team alerts.</summary>
    public Task<JObject> GetUnreadNotificationsAsync(CancellationToken ct = default)
        => GetAsync<JObject>("/api/line-notifications/unread", ct);

    /// <summary>Clear the notification feed. The window's Clear button.</summary>
    public Task<JObject> ClearNotificationFeedAsync(CancellationToken ct = default)
        => PostAsync<JObject>("/api/line-notifications/clear", new { }, ct);

    /// <summary>Watchlists with their tickers. Answers {watchlists: [{windowId, externalId, name, open, sortBy, sortDirection, autoReSorting, tickers: [{connectionId, ticker, isFavorite}]}]} in the order shown.</summary>
    public Task<JObject> GetWatchlistsAsync(CancellationToken ct = default)
        => GetAsync<JObject>("/api/watchlists", ct);

    /// <summary>Add a ticker to a watchlist. Answers {added, ticker}; 400 for a ticker the connection does not list.</summary>
    public Task<JObject> AddWatchlistTickerAsync(long windowId, object request, CancellationToken ct = default)
        => PostAsync<JObject>($"/api/watchlists/{windowId}/tickers", request, ct);

    /// <summary>Remove a ticker from a watchlist. Query: connectionId, ticker. 404 when the list does not have it.</summary>
    public Task<JObject> RemoveWatchlistTickerAsync(long windowId, IDictionary<string, string>? query = null, CancellationToken ct = default)
        => DeleteAsync<JObject>($"/api/watchlists/{windowId}/tickers" + QueryString(query), ct);

    /// <summary>Star a watchlist ticker. Favorites stay on top.</summary>
    public Task<JObject> SetWatchlistFavoriteAsync(long windowId, object request, CancellationToken ct = default)
        => PutAsync<JObject>($"/api/watchlists/{windowId}/tickers/favorite", request, ct);

    /// <summary>Screener window. Answers {windowId, externalId, name, open, checkedTemplateIds, historyMode, templates}.</summary>
    public Task<JObject> GetScreenerWindowAsync(long windowId, CancellationToken ct = default)
        => GetAsync<JObject>($"/api/screener/windows/{windowId}", ct);

    /// <summary>Change a screener window. checkedTemplateIds (first = main template) and/or historyMode (open window only, else 409).</summary>
    public Task<JObject> UpdateScreenerWindowAsync(long windowId, object request, CancellationToken ct = default)
        => PutAsync<JObject>($"/api/screener/windows/{windowId}", request, ct);

    /// <summary>Screener alert history. The open window's history, newest first; 409 when it is not open.</summary>
    public Task<JObject> GetScreenerAlertsAsync(long windowId, CancellationToken ct = default)
        => GetAsync<JObject>($"/api/screener/windows/{windowId}/alerts", ct);

    /// <summary>Time and Sales rows. The rows as the open tape shows them (aggregated, filtered); query limit 1-1000 (100).</summary>
    public Task<JObject> GetTimeAndSalesRowsAsync(long windowId, IDictionary<string, string>? query = null, CancellationToken ct = default)
        => GetAsync<JObject>($"/api/time-and-sales/{windowId}/rows" + QueryString(query), ct);

    /// <summary>Liquidation cluster rows. The rows the Liquidations window shows. Optional query overrides of its saved settings: exchanges (comma separated), minNotionalUsd, minImpactBps, assetClass, side, coin, window, sizeClass (all, significant, large, whales), clustersOnly, sortMode (time, amount, significance), limit. Streamed by liquidation_rows_subscribe.</summary>
    public Task<JObject> GetLiquidationRowsAsync(IDictionary<string, string>? query = null, CancellationToken ct = default)
        => GetAsync<JObject>($"/api/liquidations/rows" + QueryString(query), ct);

    /// <summary>Pin an order book's market type. Order book or aggregated book.</summary>
    public Task<JObject> SetPinMarketTypeAsync(string externalId, object request, CancellationToken ct = default)
        => PutAsync<JObject>($"/api/ui/documents/{Uri.EscapeDataString(externalId)}/pin-market-type", request, ct);

    /// <summary>Running recordings. Answers {available, recordings: [{recordingId, windowId, state, elapsedSeconds, autoStarted}]}.</summary>
    public Task<JObject> GetRecordingsAsync(CancellationToken ct = default)
        => GetAsync<JObject>("/api/recordings", ct);

    /// <summary>Start a screen recording. target window (default), monitor or region (x, y, width, height in physical screen pixels); windowId = a workspace window, default the main one. The recording folder and microphone are never chosen over the API.</summary>
    public Task<JObject> StartRecordingAsync(object request, CancellationToken ct = default)
        => PostAsync<JObject>("/api/recordings", request, ct);

    /// <summary>Pause a recording. Pauses it.</summary>
    public Task<JObject> PauseRecordingAsync(string recordingId, CancellationToken ct = default)
        => PostAsync<JObject>($"/api/recordings/{Uri.EscapeDataString(recordingId)}/pause", new { }, ct);

    /// <summary>Resume a recording. Continues into the same file.</summary>
    public Task<JObject> ResumeRecordingAsync(string recordingId, CancellationToken ct = default)
        => PostAsync<JObject>($"/api/recordings/{Uri.EscapeDataString(recordingId)}/resume", new { }, ct);

    /// <summary>Stop a recording. Answers {recordingId, state, path}.</summary>
    public Task<JObject> StopRecordingAsync(string recordingId, CancellationToken ct = default)
        => PostAsync<JObject>($"/api/recordings/{Uri.EscapeDataString(recordingId)}/stop", new { }, ct);

    /// <summary>Save the instant replay. Answers {path}; 409 when instant replay is off (PUT /api/settings/recording instantReplayEnabled).</summary>
    public Task<JObject> SaveInstantReplayAsync(object request, CancellationToken ct = default)
        => PostAsync<JObject>("/api/recordings/replay", request, ct);

    /// <summary>Order book settings templates. Answers {templates: [{id, name}]}.</summary>
    public Task<JObject> GetOrderBookSettingsTemplatesAsync(CancellationToken ct = default)
        => GetAsync<JObject>("/api/orderbook-settings/templates", ct);

    /// <summary>Apply a settings template. templateId omitted = the base settings; scope book (default), tab (tabId; every book of the tab and its aggregated book) or connection.</summary>
    public Task<JObject> ApplyOrderBookSettingsTemplateAsync(long connectionId, object request, CancellationToken ct = default)
        => PostAsync<JObject>($"/api/connections/{connectionId}/orderbook-settings/template", request, ct);

    /// <summary>Save as the base settings. The book's settings become the base for new books.</summary>
    public Task<JObject> SaveOrderBookSettingsAsDefaultAsync(long connectionId, object request, CancellationToken ct = default)
        => PostAsync<JObject>($"/api/connections/{connectionId}/orderbook-settings/default", request, ct);

    /// <summary>Apply the connection settings to a book. The book's "apply connection settings".</summary>
    public Task<JObject> ApplyConnectionOrderBookSettingsAsync(long connectionId, object request, CancellationToken ct = default)
        => PostAsync<JObject>($"/api/connections/{connectionId}/orderbook-settings/connection-defaults", request, ct);

    /// <summary>Apply a book's settings to others. scope tab (tabId), connection or everywhere; settings = names as GET orderbook-settings returns them, omitted = all (not for everywhere).</summary>
    public Task<JObject> ApplyOrderBookSettingsAsync(long connectionId, object request, CancellationToken ct = default)
        => PostAsync<JObject>($"/api/connections/{connectionId}/orderbook-settings/apply", request, ct);

    /// <summary>Connection default book settings. The connection's defaults for new order books.</summary>
    public Task<JObject> GetConnectionDefaultOrderBookSettingsAsync(long connectionId, CancellationToken ct = default)
        => GetAsync<JObject>($"/api/connections/{connectionId}/default-orderbook-settings", ct);

    /// <summary>Change connection default book settings. Any part of `settings`. Trailing stop, multi orders and auto smart leverage are refused. Open books keep their values.</summary>
    public Task<JObject> UpdateConnectionDefaultOrderBookSettingsAsync(long connectionId, object settings, CancellationToken ct = default)
        => PutAsync<JObject>($"/api/connections/{connectionId}/default-orderbook-settings", settings, ct);

    /// <summary>Coin note. Query coin (base asset). Answers {coin, note}.</summary>
    public Task<JObject> GetCoinNoteAsync(IDictionary<string, string>? query = null, CancellationToken ct = default)
        => GetAsync<JObject>($"/api/coin-notes" + QueryString(query), ct);

    /// <summary>Write a coin note. At most 1000 characters; an empty note removes it. Shown on every book of the coin.</summary>
    public Task<JObject> SetCoinNoteAsync(object request, CancellationToken ct = default)
        => PutAsync<JObject>("/api/coin-notes", request, ct);

    /// <summary>Ticker bundles. Answers {bundles: [{bundleId, instruments: [{marketId, market, symbol}]}]}; bundleId is the position in the list.</summary>
    public Task<JObject> GetTickerBundlesAsync(CancellationToken ct = default)
        => GetAsync<JObject>("/api/combo/bundles", ct);

    /// <summary>Add a ticker bundle. instruments: two or more of {connectionId or marketId, symbol}. One instrument belongs to at most one bundle.</summary>
    public Task<JObject> AddTickerBundleAsync(object request, CancellationToken ct = default)
        => PostAsync<JObject>("/api/combo/bundles", request, ct);

    /// <summary>Change a ticker bundle. Replaces its instruments.</summary>
    public Task<JObject> UpdateTickerBundleAsync(long bundleId, object request, CancellationToken ct = default)
        => PutAsync<JObject>($"/api/combo/bundles/{bundleId}", request, ct);

    /// <summary>Delete a ticker bundle. Later bundle ids shift down by one.</summary>
    public Task<JObject> DeleteTickerBundleAsync(long bundleId, CancellationToken ct = default)
        => DeleteAsync<JObject>($"/api/combo/bundles/{bundleId}", ct);

    private static string QueryString(IDictionary<string, string>? query)
        => query == null || query.Count == 0
            ? string.Empty
            : "?" + string.Join("&", query.Select(x => $"{x.Key}={Uri.EscapeDataString(x.Value)}"));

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
