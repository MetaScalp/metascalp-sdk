import type {
  PingResponse,
  ConnectionsResponse,
  Connection,
  TickersResponse,
  OrdersResponse,
  PositionsResponse,
  BalanceResponse,
  PlaceOrderRequest,
  PlaceOrderResponse,
  CancelOrderRequest,
  ChangeTickerRequest,
  ComboRequest,
  ComboResponse,
  CloseTabResponse,
  ActivateTabResponse,
  OpenWindowRequest,
  OpenWindowResponse,
  SetDocumentTickerRequest,
  SignalLevelsResponse,
  PlaceSignalLevelRequest,
  OrderBookSettingsResponse,
  OrderBookSettings,
  OrderBookSnapshotResponse,
  GetOrderBookSnapshotOptions,
  ClusterSnapshotResponse,
  OpenInterestResponse,
  OpenInterestHistoryResponse,
  OpenInterestCandlesResponse,
  GetOpenInterestCandlesOptions,
  ClusterTimeFrame,
  GetClusterSnapshotOptions,
  AppearanceState,
  AppearanceGeneral,
  AppearanceTheme,
  CreateThemeRequest,
  ThemeColorsResponse,
  ThemeTextStylesResponse,
  AppearanceTextStyleUpdate,
  ChartSettings,
  ChartSettingsResponse,
  SettingsPageResponse,
  HotkeysResponse,
  QuickLayoutRequest,
  QuickLayoutResponse,
  ComboChartRequest,
  ComboChartResponse,
  GetReplayAvailabilityOptions,
  ReplayAvailabilityResponse,
  StartReplayRequest,
  ControlReplayRequest,
  ReplayState,
  StopReplayResponse,
  TradesQuery,
  TradesResponse,
  TradeOrdersResponse,
  FinresResponse,
  OpenAggregatedOrderBookRequest,
  AggregatedOrderBookSourcesRequest,
  AggregatedOrderBookResponse,
} from './types';

const HTTP_PORT_START = 17845;
const HTTP_PORT_END = 17855;

export class MetaScalpClient {
  private readonly baseUrl: string;

  constructor(port: number) {
    this.baseUrl = `http://127.0.0.1:${port}`;
  }

  /**
   * Scans ports 17845–17855 to find a running MetaScalp instance.
   * Returns a connected client or throws if not found.
   */
  static async discover(timeoutMs = 1000): Promise<MetaScalpClient> {
    for (let port = HTTP_PORT_START; port <= HTTP_PORT_END; port++) {
      try {
        const controller = new AbortController();
        const timer = setTimeout(() => controller.abort(), timeoutMs);
        const res = await fetch(`http://127.0.0.1:${port}/ping`, { signal: controller.signal });
        clearTimeout(timer);
        if (res.ok) {
          const data = await res.json() as PingResponse;
          if (data.app === 'MetaScalp') {
            return new MetaScalpClient(port);
          }
        }
      } catch {
        // try next port
      }
    }
    throw new Error(`MetaScalp not found on ports ${HTTP_PORT_START}-${HTTP_PORT_END}`);
  }

  get port(): number {
    return parseInt(this.baseUrl.split(':')[2]);
  }

  // ---- Discovery ----

  async ping(): Promise<PingResponse> {
    return this.get('/ping');
  }

  // ---- Connections ----

  async getConnections(): Promise<ConnectionsResponse> {
    return this.get('/api/connections');
  }

  async getConnection(connectionId: number): Promise<Connection> {
    return this.get(`/api/connections/${connectionId}`);
  }

  // ---- Market Data Queries ----

  async getTickers(connectionId: number, refresh = false): Promise<TickersResponse> {
    return this.get(`/api/connections/${connectionId}/tickers${refresh ? '?Refresh=true' : ''}`);
  }

  // ---- Trading Data ----

  /**
   * Open orders of a connection. With a ticker: that ticker. Without one (MC-1131): every open order of the account, read
   * the way the Orders window reads them after a restart (one account-wide request where the exchange has one).
   */
  async getOrders(connectionId: number, ticker?: string): Promise<OrdersResponse> {
    return ticker
      ? this.get(`/api/connections/${connectionId}/orders?Ticker=${encodeURIComponent(ticker)}`)
      : this.get(`/api/connections/${connectionId}/orders`);
  }

  async getPositions(connectionId: number): Promise<PositionsResponse> {
    return this.get(`/api/connections/${connectionId}/positions`);
  }

  async getBalance(connectionId: number): Promise<BalanceResponse> {
    return this.get(`/api/connections/${connectionId}/balance`);
  }

  // ---- Order Execution ----

  async placeOrder(connectionId: number, order: PlaceOrderRequest): Promise<PlaceOrderResponse> {
    return this.post(`/api/connections/${connectionId}/orders`, order);
  }

  async cancelOrder(connectionId: number, request: CancelOrderRequest): Promise<{ status: string }> {
    return this.post(`/api/connections/${connectionId}/orders/cancel`, request);
  }

  // ---- UI Control ----

  async changeTicker(request: ChangeTickerRequest): Promise<{ status: string }> {
    return this.post('/api/change-ticker', request);
  }

  /**
   * A `ticker` / `tickers` element of a ticker bundle (Settings -> Combo window, MC-1191) opens the books of every
   * ticker of the bundle plus the bundle instruments, as the UI does; `tickers` validation counts a ticker eligible
   * when it or its bundle opens a book. `legs` is unchanged.
   * A `legs` request that cannot open throws MetaScalpApiError with the failing legs in `body.legs` (each with its `reason`).
   */
  async openCombo(request: ComboRequest): Promise<ComboResponse> {
    return this.post('/api/combo', request);
  }

  /** Closes the main window's last tab (test surface). Resolves to { status: 'skipped' } when only one tab remains. */
  async closeLastTab(): Promise<{ status: string }> {
    return this.post('/api/close-last-tab', {});
  }

  /**
   * Closes ONE tab by id (the `id` a tab carries under GET /api/ui/state). No confirmation prompt.
   * Rejects with 400 for a window's only tab, 404 for an unknown id.
   */
  async closeTab(tabId: number): Promise<CloseTabResponse> {
    return this.post(`/api/ui/tabs/${tabId}/close`, {});
  }

  /** Makes ONE tab (by id) the selected tab of its window. Idempotent when already selected; 404 for an unknown id. */
  async activateTab(tabId: number): Promise<ActivateTabResponse> {
    return this.post(`/api/ui/tabs/${tabId}/activate`, {});
  }

  /**
   * Opens ONE terminal window (POST /api/ui/windows). A `chart` or `tradingViewChart` given `connectionId` + `ticker`
   * opens already showing that instrument; without them it opens empty, as before; so does a `timeAndSales` tape.
   * MC-1127: also positions, orders, densityTasks, densityMap, liquidations, largeTrades, arbitrageScreener,
   * twapScreener and messenger (one window each: a shown one is raised and its id returned).
   */
  async openWindow(request: OpenWindowRequest): Promise<OpenWindowResponse> {
    return this.post('/api/ui/windows', request);
  }

  /**
   * Switches ONE open order book or chart (by its `externalId` from GET /api/ui/state) to a ticker, as the user's own
   * pick in its header does: an unlinked or empty document takes it, a linked one moves its whole link group. The
   * link number never changes.
   */
  async setDocumentTicker(externalId: string, request: SetDocumentTickerRequest): Promise<{ status: string }> {
    return this.put(`/api/ui/documents/${encodeURIComponent(externalId)}/ticker`, request);
  }

  // ---- Quick layout, combo chart, order book replay ----

  /**
   * Opens a quick layout, as the «+» menu does: a tab with a grid of empty order books (rows 1-4, columns 1-20),
   * each with a linked chart when `withCharts` is on. Resolves to the window, the tab and its documents by cell;
   * fill a book with `setDocumentTicker`. 400 on a field out of range, 404 for a `windowId` that is not open.
   */
  async openQuickLayout(request: QuickLayoutRequest): Promise<QuickLayoutResponse> {
    return this.post('/api/ui/quick-layouts', request);
  }

  /**
   * Opens a combo chart, as the order book's «Open combo chart» does: one window, one tab named after the ticker,
   * 4 charts. GET /api/ui/state marks the window `isComboChart: true`.
   */
  async openComboChart(request: ComboChartRequest): Promise<ComboChartResponse> {
    return this.post('/api/ui/combo-charts', request);
  }

  /**
   * Is the market recorded by the order book replay, and which hours / periods: what the replay picker shows.
   * Without `options` the last 31 days up to now; at most 93 days. The replay service unreachable answers 502.
   */
  async getReplayAvailability(
    connectionId: number,
    ticker: string,
    options: GetReplayAvailabilityOptions = {},
  ): Promise<ReplayAvailabilityResponse> {
    const qs: string[] = [`Ticker=${encodeURIComponent(ticker)}`];
    if (options.from !== undefined) qs.push(`From=${encodeURIComponent(String(options.from))}`);
    if (options.to !== undefined) qs.push(`To=${encodeURIComponent(String(options.to))}`);
    return this.get(`/api/connections/${connectionId}/replay/availability?${qs.join('&')}`);
  }

  /**
   * Plays a recorded period over ONE open order book (its `externalId`), as the replay picker's Play does; a replay
   * already shown there is replaced. 400 for a chart, a book without the History button or a period with nothing
   * recorded; 404 for an unknown document or a book whose tab is not shown.
   */
  async startReplay(externalId: string, request: StartReplayRequest): Promise<ReplayState> {
    return this.post(`/api/ui/documents/${encodeURIComponent(externalId)}/replay`, request);
  }

  /** The replay of an order book as its player bar shows it. 409 when no replay is running there. */
  async getReplayStatus(externalId: string): Promise<ReplayState> {
    return this.get(`/api/ui/documents/${encodeURIComponent(externalId)}/replay`);
  }

  /**
   * The player bar's play / pause, speed menu and strip click; give at least one field. Resolves to the state after
   * the change. 409 while the period still downloads (the error body carries the state in `replay`) or with no replay.
   */
  async controlReplay(externalId: string, request: ControlReplayRequest): Promise<ReplayState> {
    return this.post(`/api/ui/documents/${encodeURIComponent(externalId)}/replay/control`, request);
  }

  /** The player bar's close button: the book is live again. 409 when no replay is running there. */
  async stopReplay(externalId: string): Promise<StopReplayResponse> {
    return this.post(`/api/ui/documents/${encodeURIComponent(externalId)}/replay/stop`, {});
  }

  // ---- Order Book Settings ----

  async getOrderBookSettings(connectionId: number, ticker: string): Promise<OrderBookSettingsResponse> {
    return this.get(`/api/connections/${connectionId}/orderbook-settings?Ticker=${encodeURIComponent(ticker)}`);
  }

  async updateOrderBookSettings(connectionId: number, ticker: string, settings: Partial<OrderBookSettings>): Promise<OrderBookSettingsResponse> {
    return this.put(`/api/connections/${connectionId}/orderbook-settings?Ticker=${encodeURIComponent(ticker)}`, settings);
  }

  // ---- Order Book Snapshot (one-shot fresh REST fetch) ----

  /**
   * Fetches a fresh order book snapshot directly from the exchange REST endpoint.
   * Each call performs one exchange REST request — no cache, no subscription side effects.
   * Intended as a one-shot complement to `subscribeOrderBook(..., fetchSnapshot=false)`:
   * subscribe to deltas cheaply, then call this once per ticker when you need to seed state.
   *
   * Throws `MetaScalpApiError` with status `501` for exchanges that don't expose a REST
   * snapshot endpoint (e.g. Bybit USDT Perpetual, which only delivers snapshots over WS).
   *
   * The caller is responsible for not exceeding the exchange's rate limit when invoking
   * this endpoint for many tickers in quick succession.
   */
  async getOrderBookSnapshot(
    connectionId: number,
    ticker: string,
    options: GetOrderBookSnapshotOptions = {},
  ): Promise<OrderBookSnapshotResponse> {
    const qs: string[] = [`Ticker=${encodeURIComponent(ticker)}`];
    if (options.zoomIndex !== undefined && options.zoomIndex > 0) qs.push(`ZoomIndex=${options.zoomIndex}`);
    if (options.depthLevels !== undefined) qs.push(`DepthLevels=${options.depthLevels}`);
    if (options.depthPercent !== undefined) qs.push(`DepthPercent=${options.depthPercent}`);
    return this.get(`/api/connections/${connectionId}/orderbook-snapshot?${qs.join('&')}`);
  }

  // ---- Clusters ----

  /**
   * Fetches the cluster (volume profile / footprint) snapshot for a ticker at a timeframe.
   * The response always holds 100 time columns, oldest first. By default only the newest 10
   * carry data (the cluster backend's default page); pass `options.columns` (up to 100) to fill
   * more history. Each extra 5 columns is one more backend request, so deep fills take longer.
   */
  async getClusterSnapshot(
    connectionId: number,
    ticker: string,
    timeFrame: ClusterTimeFrame,
    options: GetClusterSnapshotOptions = {},
  ): Promise<ClusterSnapshotResponse> {
    const qs: string[] = [`Ticker=${encodeURIComponent(ticker)}`, `TimeFrame=${timeFrame}`];
    if (options.zoomIndex !== undefined && options.zoomIndex > 1) qs.push(`ZoomIndex=${options.zoomIndex}`);
    if (options.columns !== undefined && options.columns > 0) qs.push(`Columns=${options.columns}`);
    return this.get(`/api/connections/${connectionId}/cluster-snapshot?${qs.join('&')}`);
  }

  // ---- Open interest (MC-898) ----

  /**
   * Current open interest in base coin (derivative venues with open interest; spot and venues without open interest answer 501 with a reason).
   */
  async getOpenInterest(connectionId: number, ticker: string): Promise<OpenInterestResponse> {
    return this.get(`/api/connections/${connectionId}/open-interest?Ticker=${encodeURIComponent(ticker)}`);
  }

  /**
   * Open-interest history for a timeframe (M5, M15, M30, H1, H4, D1 have exchange history; seconds, M1, M3 answer
   * historyAvailable = false). About 30 days, base coin, oldest first.
   */
  async getOpenInterestHistory(connectionId: number, ticker: string, timeFrame: string): Promise<OpenInterestHistoryResponse> {
    return this.get(`/api/connections/${connectionId}/open-interest/history?Ticker=${encodeURIComponent(ticker)}&TimeFrame=${timeFrame}`);
  }

  /**
   * Open interest by the second (MET-2380): open / high / low / close candles from MetaScalp's cluster service, not from
   * the exchange. Base coin, oldest first; `time` is the candle's START. Timeframes S1, S5, S10, S15, S30 (any other
   * answers 400). Without `options.from` / `options.to` the newest 1000 candles up to now; `from` alone = from that time
   * up to now. The service keeps one day. When it has nothing for the request the answer is candlesAvailable = false
   * with a reason and no candles; a service failure answers 502.
   */
  async getOpenInterestCandles(
    connectionId: number,
    ticker: string,
    timeFrame: string,
    options: GetOpenInterestCandlesOptions = {},
  ): Promise<OpenInterestCandlesResponse> {
    const qs: string[] = [`Ticker=${encodeURIComponent(ticker)}`, `TimeFrame=${timeFrame}`];
    if (options.from !== undefined) qs.push(`From=${encodeURIComponent(String(options.from))}`);
    if (options.to !== undefined) qs.push(`To=${encodeURIComponent(String(options.to))}`);
    return this.get(`/api/connections/${connectionId}/open-interest/candles?${qs.join('&')}`);
  }

  // ---- Signal Levels ----

  async getSignalLevels(connectionId: number, ticker: string): Promise<SignalLevelsResponse> {
    return this.get(`/api/connections/${connectionId}/signal-levels?Ticker=${encodeURIComponent(ticker)}`);
  }

  async placeSignalLevel(connectionId: number, request: PlaceSignalLevelRequest): Promise<{ status: string }> {
    return this.post(`/api/connections/${connectionId}/signal-levels`, request);
  }

  async removeSignalLevel(connectionId: number, signalLevelId: number): Promise<{ status: string }> {
    return this.delete(`/api/connections/${connectionId}/signal-levels/${signalLevelId}`);
  }

  async removeAllSignalLevels(connectionId: number, ticker: string): Promise<{ status: string }> {
    return this.delete(`/api/connections/${connectionId}/signal-levels?Ticker=${encodeURIComponent(ticker)}`);
  }

  async removeTriggeredSignalLevels(): Promise<{ status: string }> {
    return this.delete('/api/signal-levels/triggered');
  }

  // ---- Appearance (Settings -> Display) ----

  /** Active theme id, every theme `{ id, name, isBuiltIn, isActive }` and the general display options. */
  async getAppearance(): Promise<AppearanceState> {
    return this.get('/api/appearance');
  }

  /** Font families the «Font» option accepts (custom fonts first, then installed system fonts). */
  async getFontFamilies(): Promise<{ count: number; fonts: string[] }> {
    return this.get('/api/appearance/font-families');
  }

  /** Changes only the given display options (omitted = unchanged); applied at once. 400 on a bad value / range. */
  async updateAppearanceGeneral(update: Partial<AppearanceGeneral>): Promise<AppearanceGeneral> {
    return this.put('/api/appearance/general', update);
  }

  /** Makes the theme active in the running terminal (kept after a restart). 404 for an unknown id. */
  async setActiveTheme(themeId: number): Promise<AppearanceTheme> {
    return this.put('/api/appearance/active-theme', { themeId });
  }

  /**
   * Creates an editable copy of `copyFromThemeId` (default: the active theme). No name = «<source> (N)».
   * The copy is not activated.
   */
  async createTheme(request: CreateThemeRequest = {}): Promise<AppearanceTheme> {
    return this.post('/api/appearance/themes', request);
  }

  /** Renames an own theme. 409 for a built-in theme (copy it first). */
  async renameTheme(themeId: number, name: string): Promise<AppearanceTheme> {
    return this.put(`/api/appearance/themes/${themeId}`, { name });
  }

  /** Deletes an own theme; deleting the active one activates its neighbour. 409 built-in, 400 last theme. */
  async deleteTheme(themeId: number): Promise<{ deleted: boolean; themeId: number }> {
    return this.delete(`/api/appearance/themes/${themeId}`);
  }

  /** Every colour row of the four Display colour sections. */
  async getThemeColors(themeId: number): Promise<ThemeColorsResponse> {
    return this.get(`/api/appearance/themes/${themeId}/colors`);
  }

  /**
   * Writes colour rows: key -> `#RRGGBB` / `#AARRGGBB` (`Light` / `Dark` for the two choice rows).
   * All-or-nothing: one bad key or value = 400 and nothing is saved. 409 for a built-in theme.
   */
  async updateThemeColors(themeId: number, colors: Record<string, string>): Promise<ThemeColorsResponse> {
    return this.put(`/api/appearance/themes/${themeId}/colors`, { colors });
  }

  /** Every «Fonts» row: element, group, label, size, bold, italic, color, hasStyle. */
  async getThemeTextStyles(themeId: number): Promise<ThemeTextStylesResponse> {
    return this.get(`/api/appearance/themes/${themeId}/text-styles`);
  }

  /** Writes «Fonts» rows: element -> `{ size (8-20), bold, italic, color }`; the two chip-background rows take color only. */
  async updateThemeTextStyles(themeId: number, textStyles: Record<string, AppearanceTextStyleUpdate>): Promise<ThemeTextStylesResponse> {
    return this.put(`/api/appearance/themes/${themeId}/text-styles`, { textStyles });
  }

  // ---- Chart settings (Settings -> Chart) ----

  /**
   * Every row of Settings -> Chart, the open-interest pane (`openInterestDisplayMode`) among them, plus `allowed`:
   * the names and limits each choice row takes. Terminal-wide: one value for every chart.
   */
  async getChartSettings(): Promise<ChartSettingsResponse> {
    return this.get('/api/chart-settings');
  }

  /**
   * Changes only the given rows (omitted = unchanged; a row sent with its current value is not written). Choice rows
   * take a name from `allowed`, in any letter case. Returns the rows after the change plus `changed` — the fields
   * this request changed. 400 on an unknown field, an unknown name or a number out of range (nothing saved).
   */
  async updateChartSettings(update: Partial<ChartSettings>): Promise<ChartSettingsResponse> {
    return this.put('/api/chart-settings', update);
  }

  // ---- Settings pages (MC-1132): General, Combo, Recording, Sound notifications, Hotkeys ----

  /** Settings -> General («Общие»): the order book FPS, magnetic windows, the close confirmations, the warning before closing with active orders or positions, the clock on every window, order drag and drop, zoom presets, the volume bar edges (amountBarFillEdge / clusterBarFillEdge) and the volume number edges (amountTextEdge / clusterTextEdge, Left / Right, MC-1172), tab / position panel placement, centering, saving clusters locally, priceChangePercentDecimals (Adaptive / 0 / 1 / 2); allowShortOnSpotMarket is read only. Rows as the page shows them plus `allowed`. */
  async getGeneralSettings(): Promise<SettingsPageResponse> {
    return this.get('/api/settings/general');
  }

  /** Changes only the given rows (all checked first; 400 and nothing saved on a wrong one). Returns the rows plus `changed`. */
  async updateGeneralSettings(update: Record<string, unknown>): Promise<SettingsPageResponse> {
    return this.put('/api/settings/general', update);
  }

  /** Settings -> General -> Combo: where a combo opens, its chart, sizes, order books per combo window, headers, linking, venue selection and the exchange list (exchanges: [{ marketId, included }]). Rows as the page shows them plus `allowed`. */
  async getComboSettings(): Promise<SettingsPageResponse> {
    return this.get('/api/settings/combo');
  }

  /** Changes only the given rows (all checked first; 400 and nothing saved on a wrong one). Returns the rows plus `changed`. */
  async updateComboSettings(update: Record<string, unknown>): Promise<SettingsPageResponse> {
    return this.put('/api/settings/combo', update);
  }

  /** Settings -> General -> Recording: frames per second, quality, the instant-replay buffer; the output folder and the microphone are read only. Rows as the page shows them plus `allowed`. */
  async getRecordingSettings(): Promise<SettingsPageResponse> {
    return this.get('/api/settings/recording');
  }

  /** Changes only the given rows (all checked first; 400 and nothing saved on a wrong one). Returns the rows plus `changed`. */
  async updateRecordingSettings(update: Record<string, unknown>): Promise<SettingsPageResponse> {
    return this.put('/api/settings/recording', update);
  }

  /** Settings -> Sound notifications: per event (Trade, SignalLevel, LargeAmount1, LargeAmount2, LargeAmountTicks, IcebergDetected) allowRepeat, duration (1-60 s) and a built-in sound name. Rows as the page shows them plus `allowed`. */
  async getSoundSettings(): Promise<SettingsPageResponse> {
    return this.get('/api/settings/sounds');
  }

  /** Changes only the given rows (all checked first; 400 and nothing saved on a wrong one). Returns the rows plus `changed`. */
  async updateSoundSettings(update: Record<string, unknown>): Promise<SettingsPageResponse> {
    return this.put('/api/settings/sounds', update);
  }

  /** Every hotkey action of the common, order book and chart pages with its key, or `bound: false`, plus `settings` (mouseTradingMode, bestPriceLimitHotkeysFollowClosingMode). Read only. */
  async getHotkeys(): Promise<HotkeysResponse> {
    return this.get('/api/settings/hotkeys');
  }

  // ---- Arbitrage / TWAP screener tables, merged screener table (MC-1130, read only) ----

  private static filtersQuery(filters: Record<string, string | number | boolean | Array<string | number>> = {}): string {
    const parts = Object.entries(filters)
      .filter(([, v]) => v !== undefined && v !== null)
      .map(([k, v]) => `${encodeURIComponent(k)}=${encodeURIComponent(Array.isArray(v) ? v.join(',') : String(v))}`);
    return parts.length ? `?${parts.join('&')}` : '';
  }

  /**
   * The Arbitrage screener window's pairs, in its order. No filter = the window's saved settings; a filter is a setting
   * of the window by its name and applies to this read only, e.g. `{ netSpreadMin: 1, pairSpotSpot: false, search: 'ETH' }`.
   * Each row carries both legs in the terminal's names and `comboLegs` (a POST /api/combo `legs` value as it is).
   * 400 names a wrong filter; 503 = the feed is not reachable (with the reason).
   */
  async getArbitrageScreener(filters?: Record<string, string | number | boolean | Array<string | number>>): Promise<Record<string, any>> {
    return this.get('/api/arbitrage-screener/data' + MetaScalpClient.filtersQuery(filters));
  }

  /** The Arbitrage screener window's saved settings and every filter name a read takes. */
  async getArbitrageScreenerSettings(): Promise<Record<string, any>> {
    return this.get('/api/arbitrage-screener/settings');
  }

  /** The TWAP screener window's lines (filtered, grouped by coin, sorted as the window), e.g. `{ search: 'ETH', side: 'buy' }`. */
  async getTwapScreener(filters?: Record<string, string | number | boolean | Array<string | number>>): Promise<Record<string, any>> {
    return this.get('/api/twap-screener/data' + MetaScalpClient.filtersQuery(filters));
  }

  /** The TWAP screener window's saved settings and every filter name a read takes. */
  async getTwapScreenerSettings(): Promise<Record<string, any>> {
    return this.get('/api/twap-screener/settings');
  }

  /** The joined rows a screener window with these templates checked shows, each with `templateNames`. */
  async getScreenerMergedData(templateIds: number[]): Promise<Record<string, any>> {
    return this.get(`/api/screener/data?templateIds=${encodeURIComponent(templateIds.join(','))}`);
  }

  // ---- Trades history and PnL (MC-1131; reads of what the terminal holds, no exchange request) ----

  /** The Trades window's rows with its filters and paging, plus the totals of profit and commission of the whole filter. */
  async getTrades(query: TradesQuery = {}): Promise<TradesResponse> {
    const params = new URLSearchParams();
    if (query.connectionIds?.length) params.set('connectionIds', query.connectionIds.join(','));
    if (query.ticker) params.set('ticker', query.ticker);
    if (query.direction) params.set('direction', query.direction);
    if (query.closeDateFrom !== undefined) params.set('closeDateFrom', String(query.closeDateFrom));
    if (query.closeDateTo !== undefined) params.set('closeDateTo', String(query.closeDateTo));
    if (query.page !== undefined) params.set('page', String(query.page));
    if (query.pageSize !== undefined) params.set('pageSize', String(query.pageSize));
    const qs = params.toString();
    return this.get(`/api/trades${qs ? `?${qs}` : ''}`);
  }

  /** The orders (fills) the Trades window shows under one trade. */
  async getTradeOrders(tradeId: number): Promise<TradeOrdersResponse> {
    return this.get(`/api/trades/${tradeId}/orders`);
  }

  /** The Finres (PnL) window's values now, per connection and coin; every coin, the hidden ones too. */
  async getFinres(connectionId?: number): Promise<FinresResponse> {
    return this.get(connectionId === undefined ? '/api/finres' : `/api/finres?connectionId=${connectionId}`);
  }

  // ---- Aggregated order book ----

  /**
   * Adds an aggregated order book (one ladder that merges the books of one coin from several connections) to a workspace
   * tab, as the "+" menu item does. With `connectionId` + `ticker` it opens on that coin and trades on that connection;
   * `sourceConnectionIds` are the merged connections in the order the book shows them. No order is placed.
   * 404 on an unknown tab; 400 (nothing added) on a source the book does not offer for the coin.
   */
  async openAggregatedOrderBook(request: OpenAggregatedOrderBookRequest): Promise<AggregatedOrderBookResponse> {
    return this.post('/api/ui/aggregated-order-books', request);
  }

  /**
   * Sets the merged connections (set and order) and/or the main connection of an open aggregated order book; the book
   * applies it at once and keeps it after a restart. 400 (nothing changed) on a connection it does not offer for its coin.
   */
  async setAggregatedOrderBookSources(
    externalId: string,
    request: AggregatedOrderBookSourcesRequest,
  ): Promise<AggregatedOrderBookResponse> {
    return this.put(`/api/ui/aggregated-order-books/${encodeURIComponent(externalId)}/sources`, request);
  }

  // ---- Windows, recording, templates, notes, bundles (MC-1263) ----

  /** Density map settings. The window's saved settings (its own defaults when never saved). Answers {windowId, open, settings}. */
  async getDensityMapSettings(): Promise<any> {
    return this.get(`/api/density-map/settings`);
  }

  /** Change density map settings. Body: any part of `settings`; only non-null fields are applied. An open window shows the change at once and it survives a restart. 400 names the wrong field and the allowed values and writes nothing. Column widths and order are refused. coinOverrides (manual base size in USD per coin key "BTCUSDT_BINANCE_F") and hiddenTickers are replaced whole; exchangeMarkets is merged by exchange + market. */
  async updateDensityMapSettings(settings: Record<string, unknown>): Promise<any> {
    return this.put(`/api/density-map/settings`, settings);
  }

  /** Large trades settings. The window's saved settings (its own defaults when never saved). Answers {windowId, open, settings}. */
  async getLargeTradesSettings(): Promise<any> {
    return this.get(`/api/large-trades/settings`);
  }

  /** Change large trades settings. Body: any part of `settings`; only non-null fields are applied. An open window shows the change at once and it survives a restart. 400 names the wrong field and the allowed values and writes nothing. Column widths and order are refused. coinOverrides and hiddenTickers are replaced whole; exchangeMarkets is merged by exchange + market; aggregationMs 0-60000. */
  async updateLargeTradesSettings(settings: Record<string, unknown>): Promise<any> {
    return this.put(`/api/large-trades/settings`, settings);
  }

  /** Liquidations settings. The window's saved settings (its own defaults when never saved). Answers {windowId, open, settings}. */
  async getLiquidationsSettings(): Promise<any> {
    return this.get(`/api/liquidations/settings`);
  }

  /** Change liquidations settings. Body: any part of `settings`; only non-null fields are applied. An open window shows the change at once and it survives a restart. 400 names the wrong field and the allowed values and writes nothing. Column widths and order are refused. sortMode 0 time / 1 amount / 2 significance; sizeClass 0 all / 1 significant / 2 large / 3 whales; minImpactBps 0 clears it. */
  async updateLiquidationsSettings(settings: Record<string, unknown>): Promise<any> {
    return this.put(`/api/liquidations/settings`, settings);
  }

  /** Notifications window settings. The window's saved settings (its own defaults when never saved). Answers {windowId, open, settings}. */
  async getLineNotificationSettings(): Promise<any> {
    return this.get(`/api/line-notifications/settings`);
  }

  /** Change notifications window settings. Body: any part of `settings`; only non-null fields are applied. An open window shows the change at once and it survives a restart. 400 names the wrong field and the allowed values and writes nothing. Column widths and order are refused. soundSettings and visualSettings hold one switch per event kind (8 kinds). */
  async updateLineNotificationSettings(settings: Record<string, unknown>): Promise<any> {
    return this.put(`/api/line-notifications/settings`, settings);
  }

  /** Finres window settings. The window's saved settings (its own defaults when never saved). Answers {windowId, open, settings}. */
  async getFinresSettings(): Promise<any> {
    return this.get(`/api/finres/settings`);
  }

  /** Change finres window settings. Body: any part of `settings`; only non-null fields are applied. An open window shows the change at once and it survives a restart. 400 names the wrong field and the allowed values and writes nothing. Column widths and order are refused. */
  async updateFinresSettings(settings: Record<string, unknown>): Promise<any> {
    return this.put(`/api/finres/settings`, settings);
  }

  /** Change arbitrage screener settings. Body: any part of `settings`; only non-null fields are applied. An open window shows the change at once and it survives a restart. 400 names the wrong field and the allowed values and writes nothing. Column widths and order are refused. rows 1-100; tradeSizeUsd 0 clears it; lists are replaced whole. */
  async updateArbitrageScreenerSettings(settings: Record<string, unknown>): Promise<any> {
    return this.put(`/api/arbitrage-screener/settings`, settings);
  }

  /** Change TWAP screener settings. Body: any part of `settings`; only non-null fields are applied. An open window shows the change at once and it survives a restart. 400 names the wrong field and the allowed values and writes nothing. Column widths and order are refused. market all/perp/spot; side all/buy/sell. */
  async updateTwapScreenerSettings(settings: Record<string, unknown>): Promise<any> {
    return this.put(`/api/twap-screener/settings`, settings);
  }

  /** Time and Sales tape settings. Answers {windowId, open, settings}. */
  async getTimeAndSalesSettings(windowId: number): Promise<any> {
    return this.get(`/api/time-and-sales/${encodeURIComponent(String(windowId))}/settings`);
  }

  /** Change Time and Sales tape settings. Body: any part of `settings`; only non-null fields are applied. An open window shows the change at once and it survives a restart. 400 names the wrong field and the allowed values and writes nothing. Column widths and order are refused. filters is the list of the three filter slots; columnOrder is refused. windowId = timeAndSalesWindows[].id of GET /api/ui/state. */
  async updateTimeAndSalesSettings(windowId: number, settings: Record<string, unknown>): Promise<any> {
    return this.put(`/api/time-and-sales/${encodeURIComponent(String(windowId))}/settings`, settings);
  }

  /** Watchlist settings. Answers {windowId, open, settings}. */
  async getWatchlistSettings(windowId: number): Promise<any> {
    return this.get(`/api/watchlists/${encodeURIComponent(String(windowId))}/settings`);
  }

  /** Change Watchlist settings. Body: any part of `settings`; only non-null fields are applied. An open window shows the change at once and it survives a restart. 400 names the wrong field and the allowed values and writes nothing. Column widths and order are refused. name, sortBy "Symbol" (the change % column) or "Volume", sortDirection Asc/Desc, autoReSorting. */
  async updateWatchlistSettings(windowId: number, settings: Record<string, unknown>): Promise<any> {
    return this.put(`/api/watchlists/${encodeURIComponent(String(windowId))}/settings`, settings);
  }

  /** Positions / Orders / Trades window settings. Answers {windowId, open, settings}. */
  async getGridWindowSettings(windowId: number): Promise<any> {
    return this.get(`/api/grid-windows/${encodeURIComponent(String(windowId))}/settings`);
  }

  /** Change Positions / Orders / Trades window settings. Body: any part of `settings`; only non-null fields are applied. An open window shows the change at once and it survives a restart. 400 names the wrong field and the allowed values and writes nothing. Column widths and order are refused. columnSettings[{column, isHidden, isMasked}] merged by column; to clear a filter send filterConnectionId 0, filterTicker "" or filterDirection -1; filterClosePeriod 0-3; pageSize 15/30/50/100; statsChartOpen, statsChartLines (Profit, NetProfit, Fee). */
  async updateGridWindowSettings(windowId: number, settings: Record<string, unknown>): Promise<any> {
    return this.put(`/api/grid-windows/${encodeURIComponent(String(windowId))}/settings`, settings);
  }

  /** Arbitrage screener action. action: favorite, unfavorite, hidePair, unhidePair (pair = pairId), hideCoin, unhideCoin (coin), sort (column, descending), filter (column, min, max; both omitted removes it). */
  async arbitrageScreenerAction(request: Record<string, unknown>): Promise<any> {
    return this.post(`/api/arbitrage-screener/actions`, request);
  }

  /** TWAP screener action. action: favorite, unfavorite, hideCoin, unhideCoin (coin = "BTC" for both markets or "BTC|perp"), sort, filter. */
  async twapScreenerAction(request: Record<string, unknown>): Promise<any> {
    return this.post(`/api/twap-screener/actions`, request);
  }

  /** Unread notifications. Answers {unread}: the unread team alerts. */
  async getUnreadNotifications(): Promise<any> {
    return this.get(`/api/line-notifications/unread`);
  }

  /** Clear the notification feed. The window's Clear button. */
  async clearNotificationFeed(): Promise<any> {
    return this.post(`/api/line-notifications/clear`, {});
  }

  /** Watchlists with their tickers. Answers {watchlists: [{windowId, externalId, name, open, sortBy, sortDirection, autoReSorting, tickers: [{connectionId, ticker, isFavorite}]}]} in the order shown. */
  async getWatchlists(): Promise<any> {
    return this.get(`/api/watchlists`);
  }

  /** Add a ticker to a watchlist. Answers {added, ticker}; 400 for a ticker the connection does not list. */
  async addWatchlistTicker(windowId: number, request: Record<string, unknown>): Promise<any> {
    return this.post(`/api/watchlists/${encodeURIComponent(String(windowId))}/tickers`, request);
  }

  /** Remove a ticker from a watchlist. Query: connectionId, ticker. 404 when the list does not have it. */
  async removeWatchlistTicker(windowId: number, query: Record<string, string | number | boolean | undefined> = {}): Promise<any> {
    const params = new URLSearchParams();
    for (const [key, value] of Object.entries(query)) if (value !== undefined) params.set(key, String(value));
    const qs = params.toString();
    return this.delete(`/api/watchlists/${encodeURIComponent(String(windowId))}/tickers${qs ? `?${qs}` : ''}`);
  }

  /** Star a watchlist ticker. Favorites stay on top. */
  async setWatchlistFavorite(windowId: number, request: Record<string, unknown>): Promise<any> {
    return this.put(`/api/watchlists/${encodeURIComponent(String(windowId))}/tickers/favorite`, request);
  }

  /** Screener window. Answers {windowId, externalId, name, open, checkedTemplateIds, historyMode, templates}. */
  async getScreenerWindow(windowId: number): Promise<any> {
    return this.get(`/api/screener/windows/${encodeURIComponent(String(windowId))}`);
  }

  /** Change a screener window. checkedTemplateIds (first = main template) and/or historyMode (open window only, else 409). */
  async updateScreenerWindow(windowId: number, request: Record<string, unknown>): Promise<any> {
    return this.put(`/api/screener/windows/${encodeURIComponent(String(windowId))}`, request);
  }

  /** Screener alert history. The open window's history, newest first; 409 when it is not open. */
  async getScreenerAlerts(windowId: number): Promise<any> {
    return this.get(`/api/screener/windows/${encodeURIComponent(String(windowId))}/alerts`);
  }

  /** Time and Sales rows. The rows as the open tape shows them (aggregated, filtered); query limit 1-1000 (100). */
  async getTimeAndSalesRows(windowId: number, query: Record<string, string | number | boolean | undefined> = {}): Promise<any> {
    const params = new URLSearchParams();
    for (const [key, value] of Object.entries(query)) if (value !== undefined) params.set(key, String(value));
    const qs = params.toString();
    return this.get(`/api/time-and-sales/${encodeURIComponent(String(windowId))}/rows${qs ? `?${qs}` : ''}`);
  }

  /** Liquidation cluster rows. The rows the Liquidations window shows. Optional query overrides of its saved settings: exchanges (comma separated), minNotionalUsd, minImpactBps, assetClass, side, coin, window, sizeClass (all, significant, large, whales), clustersOnly, sortMode (time, amount, significance), limit. Streamed by liquidation_rows_subscribe. */
  async getLiquidationRows(query: Record<string, string | number | boolean | undefined> = {}): Promise<any> {
    const params = new URLSearchParams();
    for (const [key, value] of Object.entries(query)) if (value !== undefined) params.set(key, String(value));
    const qs = params.toString();
    return this.get(`/api/liquidations/rows${qs ? `?${qs}` : ''}`);
  }

  /** Pin an order book's market type. Order book or aggregated book. */
  async setPinMarketType(externalId: string, request: Record<string, unknown>): Promise<any> {
    return this.put(`/api/ui/documents/${encodeURIComponent(String(externalId))}/pin-market-type`, request);
  }

  /** Running recordings. Answers {available, recordings: [{recordingId, windowId, state, elapsedSeconds, autoStarted}]}. */
  async getRecordings(): Promise<any> {
    return this.get(`/api/recordings`);
  }

  /** Start a screen recording. target window (default), monitor or region (x, y, width, height in physical screen pixels); windowId = a workspace window, default the main one. The recording folder and microphone are never chosen over the API. */
  async startRecording(request: Record<string, unknown>): Promise<any> {
    return this.post(`/api/recordings`, request);
  }

  /** Pause a recording. Pauses it. */
  async pauseRecording(recordingId: string): Promise<any> {
    return this.post(`/api/recordings/${encodeURIComponent(String(recordingId))}/pause`, {});
  }

  /** Resume a recording. Continues into the same file. */
  async resumeRecording(recordingId: string): Promise<any> {
    return this.post(`/api/recordings/${encodeURIComponent(String(recordingId))}/resume`, {});
  }

  /** Stop a recording. Answers {recordingId, state, path}. */
  async stopRecording(recordingId: string): Promise<any> {
    return this.post(`/api/recordings/${encodeURIComponent(String(recordingId))}/stop`, {});
  }

  /** Save the instant replay. Answers {path}; 409 when instant replay is off (PUT /api/settings/recording instantReplayEnabled). */
  async saveInstantReplay(request: Record<string, unknown> = {}): Promise<any> {
    return this.post(`/api/recordings/replay`, request);
  }

  /** Order book settings templates. Answers {templates: [{id, name}]}. */
  async getOrderBookSettingsTemplates(): Promise<any> {
    return this.get(`/api/orderbook-settings/templates`);
  }

  /** Apply a settings template. templateId omitted = the base settings; scope book (default), tab (tabId; every book of the tab and its aggregated book) or connection. */
  async applyOrderBookSettingsTemplate(connectionId: number, request: Record<string, unknown>): Promise<any> {
    return this.post(`/api/connections/${encodeURIComponent(String(connectionId))}/orderbook-settings/template`, request);
  }

  /** Save as the base settings. The book's settings become the base for new books. */
  async saveOrderBookSettingsAsDefault(connectionId: number, request: Record<string, unknown>): Promise<any> {
    return this.post(`/api/connections/${encodeURIComponent(String(connectionId))}/orderbook-settings/default`, request);
  }

  /** Apply the connection settings to a book. The book's "apply connection settings". */
  async applyConnectionOrderBookSettings(connectionId: number, request: Record<string, unknown>): Promise<any> {
    return this.post(`/api/connections/${encodeURIComponent(String(connectionId))}/orderbook-settings/connection-defaults`, request);
  }

  /** Apply a book's settings to others. scope tab (tabId), connection or everywhere; settings = names as GET orderbook-settings returns them, omitted = all (not for everywhere). */
  async applyOrderBookSettings(connectionId: number, request: Record<string, unknown>): Promise<any> {
    return this.post(`/api/connections/${encodeURIComponent(String(connectionId))}/orderbook-settings/apply`, request);
  }

  /** Connection default book settings. The connection's defaults for new order books. */
  async getConnectionDefaultOrderBookSettings(connectionId: number): Promise<any> {
    return this.get(`/api/connections/${encodeURIComponent(String(connectionId))}/default-orderbook-settings`);
  }

  /** Change connection default book settings. Any part of `settings`. Trailing stop, multi orders and auto smart leverage are refused. Open books keep their values. */
  async updateConnectionDefaultOrderBookSettings(connectionId: number, settings: Record<string, unknown>): Promise<any> {
    return this.put(`/api/connections/${encodeURIComponent(String(connectionId))}/default-orderbook-settings`, settings);
  }

  /** Coin note. Query coin (base asset). Answers {coin, note}. */
  async getCoinNote(query: Record<string, string | number | boolean | undefined> = {}): Promise<any> {
    const params = new URLSearchParams();
    for (const [key, value] of Object.entries(query)) if (value !== undefined) params.set(key, String(value));
    const qs = params.toString();
    return this.get(`/api/coin-notes${qs ? `?${qs}` : ''}`);
  }

  /** Write a coin note. At most 1000 characters; an empty note removes it. Shown on every book of the coin. */
  async setCoinNote(request: Record<string, unknown>): Promise<any> {
    return this.put(`/api/coin-notes`, request);
  }

  /** Ticker bundles. Answers {bundles: [{bundleId, instruments: [{marketId, market, symbol}]}]}; bundleId is the position in the list. */
  async getTickerBundles(): Promise<any> {
    return this.get(`/api/combo/bundles`);
  }

  /** Add a ticker bundle. instruments: two or more of {connectionId or marketId, symbol}. One instrument belongs to at most one bundle. */
  async addTickerBundle(request: Record<string, unknown>): Promise<any> {
    return this.post(`/api/combo/bundles`, request);
  }

  /** Change a ticker bundle. Replaces its instruments. */
  async updateTickerBundle(bundleId: number, request: Record<string, unknown>): Promise<any> {
    return this.put(`/api/combo/bundles/${encodeURIComponent(String(bundleId))}`, request);
  }

  /** Delete a ticker bundle. Later bundle ids shift down by one. */
  async deleteTickerBundle(bundleId: number): Promise<any> {
    return this.delete(`/api/combo/bundles/${encodeURIComponent(String(bundleId))}`);
  }

  // ---- HTTP helpers ----

  private async get<T>(path: string): Promise<T> {
    const res = await fetch(`${this.baseUrl}${path}`);
    if (!res.ok) {
      const body = await res.json().catch(() => ({}));
      throw new MetaScalpApiError(res.status, (body as any)?.error || res.statusText, path);
    }
    return res.json() as Promise<T>;
  }

  private async delete<T>(path: string): Promise<T> {
    const res = await fetch(`${this.baseUrl}${path}`, { method: 'DELETE' });
    if (!res.ok) {
      const body = await res.json().catch(() => ({}));
      throw new MetaScalpApiError(res.status, (body as any)?.error || res.statusText, path);
    }
    return res.json() as Promise<T>;
  }

  private async post<T>(path: string, body: unknown): Promise<T> {
    const res = await fetch(`${this.baseUrl}${path}`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(body),
    });
    if (!res.ok) {
      const data = await res.json().catch(() => ({}));
      throw new MetaScalpApiError(res.status, (data as any)?.error || res.statusText, path, data);
    }
    return res.json() as Promise<T>;
  }

  private async put<T>(path: string, body: unknown): Promise<T> {
    const res = await fetch(`${this.baseUrl}${path}`, {
      method: 'PUT',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(body),
    });
    if (!res.ok) {
      const data = await res.json().catch(() => ({}));
      throw new MetaScalpApiError(res.status, (data as any)?.error || res.statusText, path, data);
    }
    return res.json() as Promise<T>;
  }
}

export class MetaScalpApiError extends Error {
  constructor(
    public readonly status: number,
    public readonly error: string,
    public readonly path: string,
    /** The parsed error body (e.g. `{ error, opened, reason }` or `{ error, opened, legs }` from POST /api/combo with `legs`). */
    public readonly body?: unknown,
  ) {
    super(`MetaScalp API error ${status} on ${path}: ${error}`);
    this.name = 'MetaScalpApiError';
  }
}
