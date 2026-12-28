// ============ REST Types ============

export interface PingResponse {
  app: string;
  version: string;
}

export interface Connection {
  id: number;
  name: string;
  exchange: string;
  exchangeId: number;
  market: string;
  marketType: number;
  state: number;
  viewMode: boolean;
  demoMode: boolean;
}

export interface ConnectionsResponse {
  connections: Connection[];
}

export interface Ticker {
  name: string;
  baseAsset: string;
  quoteAsset: string;
  isTradingAllowed: boolean;
  priceIncrement: number;
  sizeIncrement: number;
  minSize: number;
  maxSize: number | null;
  // MC-1262. The REST client returns ticker rows as the server sends them, with PascalCase keys, so the fields below
  // are declared under their wire names.
  Description?: string | null;
  /** Market type name, e.g. `Spot`, `UsdtPerpetual`, `Bond`; the connection's market where the venue sets none. */
  MarketType?: string;
  StepPrice?: number | null;
  LotVolume?: number | null;
  IsShortAllowed?: boolean;
  /** The venue's daily price band; null where it publishes none. */
  UpperPriceLimit?: number | null;
  LowerPriceLimit?: number | null;
  /** Expiry / maturity date, `yyyy-MM-dd`; null where the venue gives none. */
  ExpiryDate?: string | null;
  /** ISO 8601; known for instruments listed within the last 30 days, null otherwise. */
  ListingDate?: string | null;
}

export interface TickersResponse {
  connectionId: number;
  count: number;
  tickers: Ticker[];
}

export interface Order {
  id: number;
  ticker: string;
  clientId: string | null;
  side: number;
  price: number;
  size: number;
  filledSize: number;
  filledPrice: number;
  remainingSize: number;
  status: number;
  type: number;
  triggerPrice: number | null;
  createDate: string;
}

export interface OrdersResponse {
  connectionId: number;
  /** null when the request named no ticker (every open order of the account, MC-1131). */
  ticker: string | null;
  /** Only without a ticker: true = one account-wide exchange read, false = the Orders window's per-ticker reads. */
  accountWide?: boolean;
  count: number;
  orders: Order[];
}

export interface Position {
  id: number;
  ticker: string;
  side: number;
  size: number;
  avgPrice: number;
  marginMode: number;
}

export interface PositionsResponse {
  connectionId: number;
  count: number;
  positions: Position[];
}

export interface Balance {
  coin: string;
  total: number;
  free: number;
  locked: number;
}

export interface BalanceResponse {
  connectionId: number;
  count: number;
  balances: Balance[];
}

export interface PlaceOrderRequest {
  ticker: string;
  side: number;
  price: number;
  size: number;
  type?: number;
  reduceOnly?: boolean;
}

export interface PlaceOrderResponse {
  status: string;
  clientId: string;
  executionTimeMs: number;
}

export interface CancelOrderRequest {
  ticker: string;
  orderId: number;
  type?: number;
}

export interface ChangeTickerRequest {
  tickerPattern?: string;
  exchange?: number;
  market?: number;
  ticker?: string;
  binding?: string;
}

/** One `exchanges` item with its own market. */
export interface ComboExchange {
  /** Exchange name as GET /api/connections returns it in `exchange` (case-insensitive). */
  exchange: string;
  /** "spot", "futures" or an exact MarketType name, case-insensitive. Omitted or null: the request's `market`, or every connected market. */
  market?: string | null;
}

export interface ComboRequest {
  /** One combo for a single ticker (e.g. 'BTCUSDT'). Mutually exclusive with `tickers`. */
  ticker?: string;
  /** One combo per ticker, in the order given; validated all-or-nothing. Mutually exclusive with `ticker`. */
  tickers?: string[];
  /** Omitted or true: the combo takes focus (today's behaviour). false: it opens in the background. */
  activate?: boolean;
  /** Connection ids from GET /api/connections: exactly these books, in this order. Omitted: the terminal picks (today's behaviour). */
  connections?: number[];
  /** Exchange names as GET /api/connections returns them in `exchange` (case-insensitive), or `{ exchange, market }` to give one exchange its own market: every active connection of these exchanges where the ticker trades, items in this order. Not together with `connections`. Omitted: the terminal picks (today's behaviour). */
  exchanges?: (string | ComboExchange)[];
  /** Only with `exchanges`: keep only this market on every listed exchange without a market of its own - "spot", "futures" (every futures/perpetual type) or an exact MarketType name, case-insensitive. Omitted: every connected market. */
  market?: string;
  /** An arbitrage pair: one book per leg, in this order (the first leg on the left). Alone - not with any other field but `activate`. At least 2 legs. */
  legs?: ComboLeg[];
}

/** One `legs` item. */
export interface ComboLeg {
  /** Exchange as GET /api/connections returns it in `exchange`; case, spaces and dots do not matter. */
  exchange: string;
  /** "spot", "futures" or an exact MarketType name, case-insensitive. */
  market: string;
  /** e.g. "ZKLUSDT"; the terminal finds the venue's own symbol and keeps the quote. */
  ticker: string;
}

/** POST /api/combo answer. `opened`/`existing` come with `legs` (existing: the pair was already open and was brought to the front). */
export interface ComboResponse {
  status: string;
  opened?: boolean;
  existing?: boolean;
}

/** POST /api/ui/windows. Geometry omitted: the window lands where it does today for its type. */
export interface OpenWindowRequest {
  /** workspace, lightWorkspace, chart, tradingViewChart, watchlist, screener, lineNotifications, finres, userTrades, listing, positions, orders, densityTasks, timeAndSales, densityMap, liquidations, largeTrades, arbitrageScreener, twapScreener or messenger (the last ten since MC-1127: one window each, a shown one is raised). */
  windowType: string;
  top?: number;
  left?: number;
  height?: number;
  width?: number;
  /** 0-based target screen. */
  monitor?: number;
  /** Screener only: open it on this saved template. */
  templateId?: number;
  /** Screener only, not with `templateId` (MC-1130): several templates checked in one window, the first is the main one. */
  templateIds?: number[];
  /** chart / tradingViewChart / timeAndSales only, with `ticker`: the connection (GET /api/connections) the chart or tape opens on. Omitted: an empty chart, as before. */
  connectionId?: number;
  /** chart / tradingViewChart / timeAndSales only, with `connectionId`: the ticker the chart or tape opens on, found by search on that connection (e.g. 'ETH' finds ETHUSDT). */
  ticker?: string;
}

/** Where the window landed (post-clamp). `windowId` is null for the singleton types. */
export interface OpenWindowResponse {
  windowId: number | null;
  windowType: number;
  top: number;
  left: number;
  height: number;
  width: number;
}

/** PUT /api/ui/documents/{externalId}/ticker. */
export interface SetDocumentTickerRequest {
  /** The instrument, found by search on the connection. */
  ticker: string;
  /** Omitted: the document's own connection. Required for an empty document (it has none yet). */
  connectionId?: number;
}

/** A `legs` leg that could not open (in `MetaScalpApiError.body.legs`). */
export interface ComboLegFailure {
  exchange: string;
  market: string;
  ticker: string;
  reason: 'no_connection' | 'connection_inactive' | 'connections_loading' | 'exchange_not_supported' | 'instrument_not_found';
}

/** POST /api/ui/tabs/{tabId}/close. `outcome` is the seam's enum as a number; on a 200 it is 0 (Closed). */
export interface CloseTabResponse {
  tabId: number;
  closed: boolean;
  outcome: number;
}

/** POST /api/ui/tabs/{tabId}/activate. `outcome` is the seam's enum as a number; on a 200 it is 0 (Activated). */
export interface ActivateTabResponse {
  tabId: number;
  activated: boolean;
  outcome: number;
}

/** MC-1129: POST /api/ui/quick-layouts, the «+» menu's quick layout. An unknown field answers 400. */
export interface QuickLayoutRequest {
  /** 1-4, the picker's rows. */
  rows: number;
  /** 1-20, the picker's columns. */
  columns: number;
  /** Each book with its own linked chart. Omitted: the picker's saved «With charts» choice (never changed by the route). */
  withCharts?: boolean;
  /** An open workspace window (GET /api/ui/state): the grid becomes a new tab there. Omitted: a new workspace window. */
  windowId?: number;
  /** Omitted: the menu's name (Tab N). */
  tabName?: string;
}

/** One cell of a quick layout, in grid order (row by row, 0-based). */
export interface QuickLayoutCell {
  row: number;
  column: number;
  /** The order book's externalId; fill it with `setDocumentTicker`, its linked chart follows. */
  orderBook: string;
  /** The book's linked chart's externalId; null without charts. */
  chart: string | null;
}

/** Response from `MetaScalpClient.openQuickLayout`. */
export interface QuickLayoutResponse {
  windowId: number;
  tabId: number;
  tabName: string | null;
  newWindow: boolean;
  rows: number;
  columns: number;
  withCharts: boolean;
  cells: QuickLayoutCell[];
}

/** MC-1129: POST /api/ui/combo-charts, the order book's «Open combo chart». */
export interface ComboChartRequest {
  connectionId: number;
  /** Found by search on the connection, e.g. BTCUSDT. */
  ticker: string;
}

/** Response from `MetaScalpClient.openComboChart`: one window, one tab named after the ticker, 4 charts. */
export interface ComboChartResponse {
  windowId: number;
  tabId: number | null;
  connectionId: number;
  ticker: string;
  /** The 4 charts' externalIds in slot order. */
  charts: string[];
}

export interface GetReplayAvailabilityOptions {
  /** Range start: Unix milliseconds or an ISO 8601 time (UTC when it names no zone). Omitted with `to`: the last 31 days up to now. */
  from?: string | number;
  /** Range end, same format. Omitted = now. At most 93 days after `from`. */
  to?: string | number;
}

/** Response from `MetaScalpClient.getReplayAvailability`. A market the replay does not record: supported = false with a reason, nothing else. */
export interface ReplayAvailabilityResponse {
  connectionId: number;
  ticker: string;
  supported: boolean;
  reason?: string;
  /** The range read, Unix milliseconds. */
  from?: number;
  to?: number;
  /** The shortest and the longest replay. */
  minLengthMs?: number;
  maxLengthMs?: number;
  /** The player bar's speeds. */
  speeds?: number[];
  /** Starts of the recorded hours (Unix milliseconds), oldest first. */
  hours?: number[];
  /** Runs of consecutive recorded hours, never past now. */
  periods?: { from: number; to: number }[];
}

/** MC-1129: POST /api/ui/documents/{externalId}/replay, the replay picker's Play. */
export interface StartReplayRequest {
  /** Period start: Unix milliseconds or ISO 8601. */
  from: string | number;
  /** Period end: 1 minute to 24 hours after `from`, not in the future. */
  to: string | number;
  /** 0.25, 0.5, 1, 2, 4 or 10; default 1. */
  speed?: number;
  /** Default true = it plays once downloaded; false = paused at the start. */
  autoPlay?: boolean;
}

/** MC-1129: POST /api/ui/documents/{externalId}/replay/control. Give at least one. */
export interface ControlReplayRequest {
  /** true = play, false = pause. */
  playing?: boolean;
  /** 0.25, 0.5, 1, 2, 4 or 10. */
  speed?: number;
  /** A moment inside the period: Unix milliseconds or ISO 8601. */
  seek?: string | number;
}

/** The replay of an order book as its player bar shows it. Times in Unix milliseconds. */
export interface ReplayState {
  state: 'loading' | 'playing' | 'paused' | 'ended' | 'failed';
  /** On failed: the bar's line («Nothing recorded in this range», «Replay failed: …»); otherwise null. */
  reason: string | null;
  /** The replay clock. */
  time: number;
  speed: number;
  from: number;
  to: number;
  /** Download progress, 0-1. */
  progress: number;
}

/** Response from `MetaScalpClient.stopReplay`. */
export interface StopReplayResponse {
  stopped: boolean;
  externalId: string;
}

// ============ Socket Types ============

export interface OrderUpdateData {
  connectionId: number;
  orderId: number;
  ticker: string;
  side: string;
  type: string;
  price: number;
  filledPrice: number;
  size: number;
  filledSize: number;
  fee: number;
  feeCurrency: string;
  status: string;
  time: string;
}

export interface PositionUpdateData {
  connectionId: number;
  positionId: number;
  ticker: string;
  side: string;
  size: number;
  avgPrice: number;
  avgPriceFix: number;
  avgPriceDyn: number;
  status: string;
}

export interface BalanceUpdateData {
  connectionId: number;
  balances: Balance[];
}

export interface Finres {
  currency: string;
  result: number;
  fee: number;
  funds: number;
  available: number;
  blocked: number;
}

export interface FinresUpdateData {
  connectionId: number;
  finreses: Finres[];
}

export interface Trade {
  price: number;
  size: number;
  side: string;
  time: string;
}

export interface TradeUpdateData {
  connectionId: number;
  ticker: string;
  trades: Trade[];
}

export interface OrderBookOrder {
  price: number;
  size: number;
  type: string;
}

export interface OrderBookSnapshotData {
  connectionId: number;
  ticker: string;
  asks: OrderBookOrder[];
  bids: OrderBookOrder[];
  bestAsk: OrderBookOrder | null;
  bestBid: OrderBookOrder | null;
}

export interface OrderBookUpdateData {
  connectionId: number;
  ticker: string;
  updates: OrderBookOrder[];
}

export interface MarkPriceUpdateData {
  connectionId: number;
  ticker: string;
  markPrice: number;
}

export interface FundingUpdateData {
  connectionId: number;
  ticker: string;
  fundingRate: number;
  fundingTime: string;
}

/** MC-898: open interest in BASE COIN (never USD); derivative venues with open interest. */
export interface OpenInterestUpdateData {
  connectionId: number;
  ticker: string;
  openInterest: number;
  /** Exchange timestamp of the value (ISO 8601). */
  time: string;
  unit: 'base';
}

export interface OpenInterestResponse {
  connectionId: number;
  ticker: string;
  openInterest: number;
  time: string;
  unit: 'base';
}

export interface OpenInterestHistoryResponse {
  connectionId: number;
  ticker: string;
  timeFrame: string;
  unit: 'base';
  /** false on timeframes the exchange has no period for (seconds, M1, M3): points is empty, see reason. */
  historyAvailable: boolean;
  reason: string | null;
  /** Oldest first. A point at `time` is the open interest AT that time. */
  points: { time: string; openInterest: number }[];
}

/** MET-2380: one open-interest candle by the second, from MetaScalp's cluster service (not from the exchange). */
export interface OpenInterestCandle {
  /** START of the candle (ISO 8601, UTC, on the timeframe grid). */
  time: string;
  /** The previous candle's close. */
  open: number;
  high: number;
  low: number;
  close: number;
}

export interface GetOpenInterestCandlesOptions {
  /** Start of the range: Unix milliseconds, or an ISO 8601 time (UTC when it names no zone). Omitted with `to` = the newest 1000 candles. */
  from?: string | number;
  /** End of the range, same format; not earlier than `from`. Omitted = now. */
  to?: string | number;
}

/** Response from `MetaScalpClient.getOpenInterestCandles`. */
export interface OpenInterestCandlesResponse {
  connectionId: number;
  ticker: string;
  timeFrame: string;
  unit: 'base';
  /** false when the service has nothing for the request (a contract it does not collect, a range with no candles, a time older than one day): candles is empty, see reason. */
  candlesAvailable: boolean;
  reason: string | null;
  /** Oldest first. A candle the service does not have is absent (a gap). */
  candles: OpenInterestCandle[];
}

// ---- Candles, 24h values, mark price (MC-1262) ----

/** One price candle. `time` is the candle's START (ISO 8601, UTC); `volume` is in the quote currency. */
export interface Candle {
  time: string;
  open: number;
  high: number;
  low: number;
  close: number;
  volume: number;
}

export interface GetCandlesOptions {
  /** Start of the range: Unix milliseconds or an ISO 8601 time (UTC when it names no zone). */
  from?: number | string;
  /** End of the range, same format; default now. */
  to?: number | string;
  /** 1-5000 newest candles; default 100, or 1000 with `from`. */
  limit?: number;
}

/** Response from `MetaScalpClient.getCandles`. */
export interface CandlesResponse {
  connectionId: number;
  ticker: string;
  timeFrame: string;
  count: number;
  /** The range from `from` holds more candles than the limit: the newest ones are returned. */
  truncated: boolean;
  /** Set when there are no candles. */
  reason: string | null;
  /** Oldest first. */
  candles: Candle[];
}

/** `candle_update`: the subscribed candle as it is now. */
export interface CandleUpdateData extends Candle {
  connectionId: number;
  ticker: string;
  timeFrame: string;
  /** true on a candle whose time is over (sent again only when a late trade or the venue changes it). */
  closed: boolean;
  /** true on a candle that was already running when the live data started: it can miss trades, its volume can be too low. */
  partial: boolean;
}

/** Response from `MetaScalpClient.getTickerStats`; both values null (with `reason`) when the venue sent none in time. */
export interface TickerStatsResponse {
  connectionId: number;
  ticker: string;
  priceChangePercent24h: number | null;
  volumeUsdt24h: number | null;
  reason: string | null;
}

export interface TickerStatsUpdateData {
  connectionId: number;
  ticker: string;
  priceChangePercent24h: number;
  volumeUsdt24h: number;
}

/** Response from `MetaScalpClient.getMarkPrice`; a value the venue did not send is null (a spot market has none). */
export interface MarkPriceResponse {
  connectionId: number;
  ticker: string;
  markPrice: number | null;
  indexPrice: number | null;
  fundingRate: number | null;
  fundingTime: string | null;
  reason: string | null;
}

// ---- One open chart (MC-1262) ----

export interface ChartLevel {
  /** Venue price. */
  price: number;
  /** ISO 8601, UTC. */
  time: string;
}

export interface ChartLevels {
  swingHighs: ChartLevel[];
  swingLows: ChartLevel[];
  dayHigh: number | null;
  dayLow: number | null;
}

export interface DocumentChart {
  engine: 'Regular' | 'TradingView';
  connectionId: number;
  ticker: string;
  timeFrame: string;
  autoLevels: boolean;
  showTrades: boolean;
  showOrders: boolean;
  /** null on a SciChart (`Regular`) chart. */
  showSignalUserLevels: boolean | null;
  /** null on a SciChart (`Regular`) chart. */
  showSideToolbar: boolean | null;
  /** null when the chart has no open-interest pane, or a TradingView page did not answer. */
  showOpenInterest: boolean | null;
  /** The levels auto levels draws now; null when they are off or a TradingView page did not answer. */
  levels: ChartLevels | null;
}

/** PUT /api/ui/documents/{externalId}/chart: at least one field; only the fields given are applied. */
export interface UpdateDocumentChartRequest {
  autoLevels?: boolean;
  showTrades?: boolean;
  showOrders?: boolean;
  /** TradingView charts only. */
  showSignalUserLevels?: boolean;
  /** TradingView charts only. */
  showSideToolbar?: boolean;
  showOpenInterest?: boolean;
}

export interface DocumentChartResponse {
  status: string;
  chart: DocumentChart;
}

export interface ChartDrawing {
  id: string;
  /** TradingView's tool name: `trend_line`, `fib_retracement`, `rectangle`, `text` ... */
  type: string;
  points: ChartLevel[];
  text: string | null;
}

export interface ChartIndicator {
  id: string;
  name: string;
  visible: boolean;
  /** Keyed by the study's own input ids. */
  inputs: Record<string, unknown>;
}

export interface TradingViewObjectsResponse {
  externalId: string;
  drawings: ChartDrawing[];
  indicators: ChartIndicator[];
}

export interface SignalLevel {
  id: number;
  connectionId: number;
  ticker: string;
  price: number;
  isTriggered: boolean;
  triggerTime: string | null;
  triggerRule: string;
}

export interface SignalLevelsResponse {
  connectionId: number;
  ticker: string;
  count: number;
  signalLevels: SignalLevel[];
}

export interface PlaceSignalLevelRequest {
  ticker: string;
  price: number;
}

export interface SignalLevelsSnapshotData {
  signalLevels: SignalLevel[];
}

/** A user (plain) level as sent on the user_level_* WebSocket family. */
export interface UserLevel {
  id: number;
  connectionId: number;
  ticker: string;
  price: number;
  name: string | null;
  /** ISO-8601 timestamp, or null when unset. */
  date: string | null;
  note: string | null;
  lineThickness: number | null;
  lineStyle: string | null;
  lineColor: string | null;
  textSize: number | null;
  textColor: string | null;
  textAlignment: string | null;
  textStyle: string | null;
}

/** Sent after every user_level_subscribe (empty list when nothing matches the optional filter). */
export interface UserLevelsSnapshotData {
  userLevels: UserLevel[];
}

export interface UserLevelRemovedData {
  ids: number[];
}

export interface SignalLevelPlacedData {
  id: number;
  connectionId: number;
  ticker: string;
  price: number;
  isTriggered: boolean;
  triggerTime: string | null;
  triggerRule: string;
}

export interface SignalLevelTriggeredData {
  id: number;
  triggerTime: string;
}

export interface SignalLevelRemovedData {
  id: number;
}

export interface Notification {
  type: string;
  exchange: string;
  exchangeId: number;
  exchangeLogo: string;
  market: string;
  marketType: string;
  ticker: string;
  price: number;
  size: number;
  tabName: string;
  color: string;
  date: string;
}

export interface NotificationSnapshotData {
  notifications: Notification[];
}

export interface NotificationUpdateData {
  notifications: Notification[];
}

export interface OrderBookSettings {
    // Trading
    notificationTradeHasBeenMade?: boolean;
    orderTypeDefault?: number;
    defaultOrderCoin?: number;
    defaultOrderUsd?: number;
    orderSlippageCoin?: number;
    orderSlippageUsd?: number;
    closeByMarket?: boolean;

    // OrderBook
    amountBarFilledAt?: number;
    largeAmount?: number;
    largeAmount2?: number;
    amountBarFilter?: number;
    amountBarFilledAtUsd?: number;
    largeAmountUsd?: number;
    largeAmountUsd2?: number;
    amountBarFilterUsd?: number;
    notificationLargeAmountDetected?: boolean;
    notificationLargeAmount2Detected?: boolean;
    /** Large volume levels 3 and 4 (coins, USD, their alerts): the same rows as largeAmount / largeAmount2. */
    largeAmount3?: number;
    largeAmount4?: number;
    largeAmountUsd3?: number;
    largeAmountUsd4?: number;
    notificationLargeAmount3Detected?: boolean;
    notificationLargeAmount4Detected?: boolean;
    /** Show the expected PnL in $ under the stop-loss and take-profit labels. */
    showSlTpPnl?: boolean;
    /** TradePrice | BestBidAsk — what triggers this instrument's signal levels. A row never changed reports TradePrice; any other value -> 400. */
    signalLevelTriggerSource?: string;
    useLargeAmountDetectionArea?: boolean;
    largeAmountDetectionMinValue?: number;
    largeAmountDetectionMaxValue?: number;
    showRuler?: string;
    zoomType?: string;
    /** Linear | Logarithmic (rungs 1, 2, 3 … 9, 10, 20 …) | Logarithmic125 (rungs 1, 2, 5, 10, 20, 50 …) — how one wheel notch moves the compression. A row saved without the field reads Logarithmic. */
    zoomStepMode?: string;
    autoZoom?: boolean;
    zoomPercent?: number;
    rowHeight?: number;
    slimLevelsFactor?: number;
    basicLevelsFactor?: number;
    notificationSignalLevelTriggered?: boolean;
    /** Legacy: true when autoCenterThreshold > 0; false sets it to 0, true while it is 0 sets the default. */
    autoscroll?: boolean;
    /** Auto-centering threshold, whole 0..10 (0 = off; N = re-centre beyond (10 - N)/10 of the half window height). */
    autoCenterThreshold?: number;
    fullDepth?: boolean;

    // Ticks
    ticksLargeAmount?: number;
    ticksLargeAmountUsd?: number;
    sizeType?: string;
    notificationTradeHasBeenMadeTicks?: boolean;
    /** Legacy bool of executedOrdersDisplayMode: reads true for AllTrades and RemainingTrades; writing false sets Disabled; writing true keeps AllTrades / RemainingTrades and turns only Disabled into AllTrades. */
    showExecutedOrders?: boolean;
    /** Tape mode: "Standard" | "Smooth" | "Animated" (the standard tape that glides smoothly to its new place on each new trade). */
    ticksDisplayMode?: string;
    /** The tape row «Show executed orders». A write also takes "off" / "all" / "remaining"; wins over showExecutedOrders when both are sent. */
    executedOrdersDisplayMode?: "Disabled" | "AllTrades" | "RemainingTrades" | "off" | "all" | "remaining";

    // Clusters
    showClusters?: boolean;
    clusterTimeFrame?: string;

    // General
    soundNotification?: boolean;

    // Iceberg orders (MC-1259)
    findIcebergOrders?: boolean;
    /** Visible size to watch, base asset, >= 0. */
    icebergVisibleAmount?: number;
    /** Visible size to watch, USD, >= 0. */
    icebergVisibleAmountUsd?: number;
    /** Amount factor, >= 0.01. */
    icebergAmountFactor?: number;
    notificationIcebergDetected?: boolean;

    // Widths in pixels (MC-1259): 0 = not set (the book's own width); a negative width -> 400
    limitOrdersZoneWidth?: number;
    rightMarginWidth?: number;
    ticksPanelWidth?: number;
    clustersPanelWidth?: number;
    clusterColumnWidth?: number;

    // Digit grouping (MC-1259)
    groupLadderDigits?: boolean;
    groupTicksDigits?: boolean;
    groupClusterDigits?: boolean;

    // App-wide before MC-1278. The answer holds null when the book has no value of its own: it follows its connection, then the app-wide value.
    /** Left | Right — the side the volume bars grow from. */
    amountBarFillEdge?: string | null;
    /** Left | Right — the side the cluster bars grow from. */
    clusterBarFillEdge?: string | null;
    /** Left | Right — the side the volume numbers stand at. */
    amountTextEdge?: string | null;
    /** Left | Right — the side the volume numbers of the clusters stand at. */
    clusterTextEdge?: string | null;
    showClusterChangePercent?: boolean | null;
    saveClusterDataLocally?: boolean | null;
    /** Adaptive | Zero | One | Two. */
    priceChangePercentDecimals?: string | null;
    /** Top | Bottom. */
    openPositionPanelPosition?: string | null;
}

export interface OrderBookSettingsResponse {
    connectionId: number;
    ticker: string;
    settings: OrderBookSettings;
}

// ---- Appearance (Settings -> Display) ----

export interface AppearanceTheme {
  id: number;
  name: string;
  /** Built-in themes are read-only: copy one (createTheme) and change the copy. */
  isBuiltIn: boolean;
  isActive: boolean;
}

export interface AppearanceGeneral {
  /** ru, en, zh-Hans, hy-AM or uk-UA. */
  language: string;
  /** One of getFontFamilies(). */
  font: string;
  /** 8-20, whole. */
  orderBookFontSize: number;
  highlightPricesOnBaseLevelsFactor: boolean;
  /** 0-40. */
  actionBarWidth: number;
  /** 0-200; a change sets the cluster width of every order book. */
  clusterColumnWidth: number;
  /** Left or Right. */
  limitOrderButtonPosition: string;
  /** 1-7 seconds. */
  errorDisplayDuration: number;
  /** Standard or Simplified. */
  designType: string;
  /** Left or Right: the order-size chips («Объём заявок»). */
  orderSizeChipPosition: string;
  /** Left or Right: the SL / TP labels. */
  slTpChipPosition: string;
  /** Left or Right: the MP / IP / LP price markers. */
  priceMarkerPosition: string;
  /** Classic or Soft: cluster colour blending. */
  clusterColorBlendMode: string;
  /** «Отключить новогоднюю анимацию» (default false): true removes the snow, the snow button, the splash snow and the splash sound. */
  newYearAnimationOff: boolean;
  /** «Звук заставки»: ChristmasWhoosh (default), Chimes, HoHoHo, SantaClaus, NewYearSong, SellingBananas, HardYear, KarginShnorhavor, XoziBud, BozheMoy, EsKuzem, None or Custom (the user's own file). Heard at the next launch. */
  splashSound: string;
  /** «Скрывать иконки бирж в стаканах и графиках»: true removes the exchange icon from every order-book and chart header (default false). */
  hideExchangeIcons: boolean;
}

export interface AppearanceState {
  activeThemeId: number;
  themes: AppearanceTheme[];
  general: AppearanceGeneral;
}

export interface CreateThemeRequest {
  name?: string;
  /** Theme to copy; omitted = the active theme. */
  copyFromThemeId?: number;
}

export interface AppearanceColor {
  key: string;
  /** application, timeAndSales, chart or infoPanel. */
  section: string;
  label: string;
  /** #AARRGGBB, or Light / Dark for a choice row. */
  value?: string;
  /** Allowed values of a choice row; absent for a colour row. */
  options?: string[];
}

export interface ThemeColorsResponse {
  themeId: number;
  colors: AppearanceColor[];
}

export interface AppearanceTextStyle {
  element: string;
  /** orderBook, tapeClusters, windows or charts. */
  group: string;
  label: string;
  size?: number;
  bold?: boolean;
  italic?: boolean;
  color?: string;
  /** false for the two chip-background rows: colour only. */
  hasStyle: boolean;
}

export interface AppearanceTextStyleUpdate {
  size?: number;
  bold?: boolean;
  italic?: boolean;
  color?: string;
}

export interface ThemeTextStylesResponse {
  themeId: number;
  textStyles: AppearanceTextStyle[];
}

// ---- Chart settings (Settings -> Chart) ----

/** The rows of Settings -> Chart. Terminal-wide: one value for every chart, SciChart and TradingView. */
export interface ChartSettings {
  /** None, Histogram or Chart: the open-interest pane («Отображение открытого интереса»). The pane appears only on markets with open interest. */
  openInterestDisplayMode: string;
  /** Timeframe a new chart opens on (S1 ... D1). */
  defaultTimeFrame: string;
  /** Timeframes offered in a chart's timeframe list. An update replaces the whole list and needs at least one timeframe. */
  timeFrames: string[];
  /** Volume pane. */
  showVolume: boolean;
  /** Volume pane height: 15 (small), 25 (medium) or 30 (large). */
  volumeHeight: number;
  /** «Отображение объёмов»: None (no volume pane, the same as `showVolume` = false), Histogram (default), BuySell (buys up and sells down from zero) or HistogramAndBuySell (both as two panes). */
  volumeDisplayMode: string;
  /** «Объёмы в»: Currency (money, default) or Lots (the instrument's own size: MOEX lots, coins or contracts on crypto). */
  volumeUnit: string;
  /** Time left until the candle closes. */
  showTimeFrameCountdown: boolean;
  /** Candle parameters (open, high, low, close) on hover. */
  showCandleParameters: boolean;
  showUserLevels: boolean;
  showSignalLevels: boolean;
  /** Own trades on every chart. */
  showTradesOnAllCharts: boolean;
  /** Own orders on every chart. */
  showOrdersOnAllCharts: boolean;
  /** Percent from the current price at the crosshair. */
  showPercentFromCurrentPrice: boolean;
  /** «Включить кластерные графики»: zoomed-in candles show the volume per price row (default false). */
  clusterChartsEnabled: boolean;
  /** Drawing magnet. */
  magnetEnabled: boolean;
  /** Weak, Medium or Strong. */
  magnetMode: string;
  /** SeparateWindow or Docked: where a chart opened from an order book goes. */
  openChartFromOrderBook: string;
  /** Off or On: moving and cancelling orders and setting SL / TP by dragging on the chart. */
  chartOrderManagement: string;
  /** Whether each chart order action asks first. */
  confirmChartOrderActions: boolean;
  /** Automatic levels: fractal width, 1-10. */
  autoLevelFractalWidth: number;
  /** Automatic levels: candles scanned, 100-5000. */
  autoLevelHistoryDepth: number;
  /** Automatic levels: levels drawn per side, 1-100. */
  autoLevelRenderedCap: number;
  /** Hide the price scale on charts narrower than `narrowChartPriceScaleMaxWidthPx` (MC-1259). */
  hidePriceScaleOnNarrowCharts: boolean;
  /** The width below which the price scale is hidden, 50-2000 px (default 184). */
  narrowChartPriceScaleMaxWidthPx: number;
}

export interface ChartSettingsRange {
  min: number;
  max: number;
}

/** The names and limits each choice row of `ChartSettings` takes. */
export interface ChartSettingsAllowed {
  openInterestDisplayMode: string[];
  timeFrames: string[];
  volumeHeight: number[];
  volumeDisplayMode: string[];
  volumeUnit: string[];
  magnetMode: string[];
  openChartFromOrderBook: string[];
  chartOrderManagement: string[];
  autoLevelFractalWidth: ChartSettingsRange;
  autoLevelHistoryDepth: ChartSettingsRange;
  autoLevelRenderedCap: ChartSettingsRange;
  narrowChartPriceScaleMaxWidthPx: ChartSettingsRange;
}

/** Response from `MetaScalpClient.getChartSettings` / `updateChartSettings`. */
/** One row of the Trades window (GET /api/trades). Enum values are names; closeTime is ISO 8601 UTC, null while open. */
export interface UserTrade {
  id: number;
  connectionId: number;
  connectionName: string;
  exchange: string;
  market: string;
  marketType: string;
  ticker: string;
  direction: 'Long' | 'Short';
  isOpen: boolean;
  size: number;
  sizeUsd: number;
  openPrice: number;
  closePrice: number | null;
  priceDiff: number | null;
  profit: number | null;
  commission: number | null;
  funding: number;
  closeTime: string | null;
}

export interface TradesQuery {
  connectionIds?: number[];
  ticker?: string;
  direction?: 'Long' | 'Short';
  /** Unix milliseconds or ISO 8601 (UTC unless it names a zone). */
  closeDateFrom?: string | number;
  closeDateTo?: string | number;
  page?: number;
  /** 1-100, default 15 (the window's paging). */
  pageSize?: number;
}

export interface TradesResponse {
  page: number;
  pageSize: number;
  totalCount: number;
  /** Profit plus funding of the closed trades of the whole filter, not only of the page. */
  totalProfit: number;
  totalCommission: number;
  /** Connections whose trades the exchange's own ledger keeps (prop accounts): not part of this read. */
  notIncludedConnections: { connectionId: number; reason: string }[];
  trades: UserTrade[];
}

export interface TradeOrdersResponse {
  tradeId: number;
  count: number;
  orders: {
    id: number;
    exchangeOrderId: number;
    kind: 'Open' | 'Close';
    side: 'Buy' | 'Sell';
    price: number;
    filledPrice: number | null;
    size: number;
    sizeUsd: number;
    commission: number | null;
    time: string;
  }[];
}

export interface FinresResponse {
  count: number;
  connections: {
    connectionId: number;
    connectionName: string;
    /** false = nothing held yet for this connection (or a view-only one); reason says why. Never zeros. */
    known: boolean;
    reason: string | null;
    coins: { currency: string; result: number; fee: number; funds: number; available: number | null; blocked: number | null }[];
  }[];
}

export interface ChartSettingsResponse extends ChartSettings {
  /** updateChartSettings only: the fields this request changed (a field sent with its current value is not one of them). */
  changed?: string[];
  allowed: ChartSettingsAllowed;
}

/**
 * The chart settings of one instrument (MC-1278). null = not set: the theme's colour, the usual width or the default.
 * Colours are #RRGGBB or #AARRGGBB, thicknesses 1-10, VolumeBarWidthPercent 10-100, VolumeChartHeight 15 / 25 / 30.
 */
export interface InstrumentChartSettings {
  ShowHeaderExchangeIcon: boolean | null;
  ShowHeaderTicker: boolean | null;
  ShowHeaderTimeFrame: boolean | null;
  ShowHeaderLink: boolean | null;
  ShowHeaderAutoLevels: boolean | null;
  ShowHeaderDayPercent: boolean | null;
  HeaderPercentDecimals: 'Adaptive' | 'Zero' | 'One' | 'Two' | null;
  IsMagnetEnabled: boolean | null;
  MagnetMode: 'Weak' | 'Medium' | 'Strong' | null;
  IsVolumeChartVisible: boolean | null;
  VolumeChartHeight: number | null;
  IsTimeFrameCountdownVisible: boolean | null;
  TimeFrame: string | null;
  HiddenTimeFrameOptions: string[] | null;
  ShowCandleParameters: boolean | null;
  ShowUserLevels: boolean | null;
  ShowSignalLevels: boolean | null;
  ShowOrders: boolean | null;
  ShowTrades: boolean | null;
  ShowPercentFromCurrentPrice: boolean | null;
  AutoLevelFractalWidth: number | null;
  AutoLevelHistoryDepth: number | null;
  AutoLevelRenderedCap: number | null;
  OpenInterestDisplayMode: 'None' | 'Histogram' | 'Chart' | null;
  VolumeDisplayMode: 'None' | 'Histogram' | 'BuySell' | 'HistogramAndBuySell' | null;
  VolumeUnit: 'Currency' | 'Lots' | null;
  ClusterChartsEnabled: boolean | null;
  OpenChartFromOrderBookMode: 'SeparateWindow' | 'Docked' | null;
  ChartOrderManagement: 'Off' | 'On' | null;
  ConfirmChartOrderActions: boolean | null;
  HidePriceScaleOnNarrowCharts: boolean | null;
  NarrowChartPriceScaleMaxWidthPx: number | null;
  VolumeBarWidthPercent: number | null;
  VolumeHistogramColor: string | null;
  VolumeBuyColor: string | null;
  VolumeSellColor: string | null;
  OpenInterestGrowthColor: string | null;
  OpenInterestFallColor: string | null;
  OpenInterestCandleUpColor: string | null;
  OpenInterestCandleDownColor: string | null;
  LineColor: string | null;
  LineThickness: number | null;
  HorizontalLineColor: string | null;
  HorizontalLineThickness: number | null;
  RayColor: string | null;
  RayThickness: number | null;
  HorizontalRayColor: string | null;
  HorizontalRayThickness: number | null;
  UserLevelColor: string | null;
  UserLevelThickness: number | null;
  SignalLevelColor: string | null;
  SignalLevelThickness: number | null;
  RulerColor: string | null;
  RulerThickness: number | null;
}

export interface InstrumentChartSettingsUpdate {
  /** The keys to change; a key left out keeps its value, null = not set. */
  values: Partial<InstrumentChartSettings>;
  /** instrument (default), connection (every instrument of the connection) or everywhere. */
  applyTo?: 'instrument' | 'connection' | 'everywhere';
}

/** Response from `MetaScalpClient.getInstrumentChartSettings` / `updateInstrumentChartSettings`: every key as in effect. */
export interface InstrumentChartSettingsResponse {
  connectionId: number;
  ticker: string;
  values: InstrumentChartSettings;
}

export interface GetOrderBookSnapshotOptions {
    /** Price aggregation factor. `0`/`1` = no aggregation; `> 1` = bucket and sum sizes. */
    zoomIndex?: number;
    /** Top-N price levels per side after zoom + percent. Must be >= 1 when specified. */
    depthLevels?: number;
    /** Per-side band as a percentage anchored on best ask / best bid. Must be > 0 when specified. */
    depthPercent?: number;
}

/** Response from `MetaScalpClient.getOrderBookSnapshot`. Same shape as the WS `orderbook_snapshot`
 * payload with an additional `updateId` from the exchange. */
export interface OrderBookSnapshotResponse {
    connectionId: number;
    ticker: string;
    updateId: number;
    asks: OrderBookOrder[];
    bids: OrderBookOrder[];
    bestAsk: OrderBookOrder | null;
    bestBid: OrderBookOrder | null;
}

// ============ Cluster (footprint) snapshot ============

/** Cluster timeframes accepted by `MetaScalpClient.getClusterSnapshot`. */
export type ClusterTimeFrame = 'S30' | 'M1' | 'M5' | 'M10' | 'M15' | 'M30' | 'H1' | 'H4' | 'D1';

export interface GetClusterSnapshotOptions {
    /** Price aggregation factor. `1` (default) = raw price levels; `> 1` = bucket into `zoomIndex × PriceIncrement` and sum sizes. */
    zoomIndex?: number;
    /**
     * History depth: how many columns to fill with data, counted back from the newest column (1 = newest).
     * Omitted / `0` = the cluster backend's default page (10 columns). Values above 100 are clamped to 100.
     * The response always holds 100 columns; the ones beyond the fetched depth are empty time slots.
     */
    columns?: number;
}

/** One price level of a cluster column. Keys are PascalCase: this endpoint serializes its DTO as-is. */
export interface ClusterItem {
    Price: number;
    /** Seller-initiated volume at this price. */
    AskSize: number;
    /** Buyer-initiated volume at this price. */
    BidSize: number;
}

export interface ClusterColumn {
    /** ISO-8601 start of the time column. */
    StartTime: string;
    AsksSum: number;
    BidsSum: number;
    /** Price levels ordered by price descending (highest first). */
    Items: ClusterItem[];
}

/** Response from `MetaScalpClient.getClusterSnapshot`. `Columns` is chronological: oldest first, newest last. */
export interface ClusterSnapshotResponse {
    Ticker: string;
    TimeFrame: string;
    ZoomIndex: number;
    PriceIncrement: number;
    Columns: ClusterColumn[];
}

// ============ MetaBroker Analytics Types ============
// Density map / large trades / liquidations — app-wide feeds relayed from the MetaBroker
// backend (the same data the terminal's analytics windows show). No connectionId required.
// One subscription per feed per socket: re-subscribing REPLACES the config.

export type AnalyticsExchangeName =
  | 'binance' | 'gate' | 'bybit' | 'kucoin' | 'bitget' | 'mexc' | 'okx' | 'bingx'
  | 'htx' | 'bitmart' | 'lbank' | 'hyperliquid' | 'upbit' | 'asterdex' | 'lighter'
  | 'xt' | 'edgex' | 'bitunix' | 'ourbit' | 'whitebit' | 'blofin' | 'weex' | 'polymarket';

/**
 * One exchange market of a density map subscription. The density map's base density size is always
 * auto (MetaBroker MB-702 removed the manual mode): `bdsMode: 'manual'` or a `bdsValue` in an entry is
 * refused with an error frame naming the field (MET-1828). Those fields belong to the large trades feed.
 */
export interface AnalyticsExchangeMarket {
  exchange: AnalyticsExchangeName;
  market: 'spot' | 'futures';
}

/** One exchange market of a large trades subscription — the pair plus its manual/auto BDS choice. */
export interface LargeTradesExchangeMarket extends AnalyticsExchangeMarket {
  /** Base density size mode: 'auto' derives it from the live order book. Default 'manual'. */
  bdsMode?: 'manual' | 'auto';
  /** Base density size in USD (used in 'manual' mode, and as the 'auto' fallback). Default 1 000 000. */
  bdsValue?: number;
}

export interface DensityMapSubscribeOptions {
  /** Required, non-empty — an empty list is rejected. */
  exchangeMarkets: AnalyticsExchangeMarket[];
  /** Size-class coefficients over the effective BDS. Defaults: 3 / 2 / 1. */
  largeCoefficient?: number;
  mediumCoefficient?: number;
  smallCoefficient?: number;
  /** Minimum wall age per size class, minutes. Defaults: 5 / 5 / 5. */
  largeLifetimeMinutes?: number;
  mediumLifetimeMinutes?: number;
  smallLifetimeMinutes?: number;
  /** 'USDT' | 'USDC' | 'OTHER'. Default: ['USDT']. */
  includedQuoteAssets?: string[];
  /**
   * The window's «asset classes» filter: any of 'crypto' | 'stablecoins' | 'commodities' | 'stocks' | 'indices'.
   * Omitted, empty or all five = no filter; an unknown name is refused with an error frame naming the field.
   */
  assetClasses?: string[];
}

export interface LargeTradesSubscribeOptions {
  /** Required, non-empty — an empty list is rejected. */
  exchangeMarkets: LargeTradesExchangeMarket[];
  /** Tape-merge window, 0–60000 ms; 0 = every raw print individually. Default 500. */
  aggregationMs?: number;
  /** Optional USD floor below which prints are not emitted — applied by the terminal on top of the BDS threshold (MET-1832). */
  minAmountUsd?: number;
  /** Size-class coefficients over the effective BDS. Defaults: 3 / 2 / 1. */
  largeCoefficient?: number;
  mediumCoefficient?: number;
  smallCoefficient?: number;
  /** 'USDT' | 'USDC' | 'OTHER'. Default: ['USDT', 'USDC', 'OTHER']. */
  includedQuoteAssets?: string[];
  /**
   * The window's «asset classes» filter: any of 'crypto' | 'stablecoins' | 'commodities' | 'stocks' | 'indices'.
   * Omitted, empty or all five = no filter; an unknown name is refused with an error frame naming the field.
   */
  assetClasses?: string[];
}

export type LiquidationExchangeName =
  | 'binance' | 'bybit' | 'okx' | 'bitget' | 'gate' | 'htx' | 'aster' | 'lighter';

export interface LiquidationsSubscribeOptions {
  /** Required, non-empty — an empty list is rejected. */
  exchanges: LiquidationExchangeName[];
  /** Minimum USD size of a single liquidation. Default 0. */
  minNotionalUsd?: number;
  /** Minimum notional / 24h turnover × 10000; rows with unknown turnover are dropped when set. Default off. */
  minImpactBps?: number;
  /**
   * Default 'all'. TradFi = stocks, ETFs, indices, metals, commodities — the class the terminal's Liquidations
   * window shows for the coin (MET-1829); a live row of a coin first seen in the session waits up to 2 s for it.
   */
  assetClass?: 'all' | 'crypto' | 'tradfi';
  /** Side of the LIQUIDATED position. Default 'all'. */
  side?: 'all' | 'long' | 'short';
  /** Case-insensitive prefix on the resolved coin ('BTC', not 'BTCUSDT'). Default ''. */
  coin?: string;
  /** Aggregation window for totals / topTokens only (never the rows). Default 'h1'. */
  window?: 'm5' | 'm15' | 'h1' | 'h4' | 'h24';
  /** Snapshot row count, 0–500. Default 200. */
  backfill?: number;
}

/** One density wall notification — each wall is reported exactly once, on first sight of its id. */
export interface DensityMapNotification {
  id: string;
  exchange: string;
  exchangeLogo: string;
  market: 'spot' | 'futures';
  ticker: string;
  side: 'ask' | 'bid';
  price: number;
  /** Distance from the current price, ± percent, capped ±10. */
  distancePercent: number;
  sizeUsd: number;
  time: string;
}

export interface DensityMapSnapshotData {
  notifications: DensityMapNotification[];
}

export interface DensityMapUpdateData {
  notifications: DensityMapNotification[];
}

/** One aggregated trade print — final and append-only, never updated or removed. */
export interface LargeTrade {
  id: string;
  exchange: string;
  exchangeLogo: string;
  market: 'spot' | 'futures';
  ticker: string;
  side: 'buy' | 'sell';
  minPrice: number;
  maxPrice: number;
  sizeUsd: number;
  tradeCount: number;
  category: 'small' | 'medium' | 'large';
  time: string;
}

export interface LargeTradesUpdateData {
  trades: LargeTrade[];
}

export interface LiquidationRow {
  time: string;
  /** Lowercase venue name; null for a venue the terminal does not know. */
  exchange: string | null;
  /** Exchange-native instrument (BTCUSDT, BTC-USDT-SWAP, ...). */
  symbol: string;
  /** Resolved base token (1000BONKUSDT → BONK). */
  coin: string;
  /** Side of the LIQUIDATED position: 'long' = longs got liquidated (price fell). */
  side: 'long' | 'short';
  /** The class the terminal's Liquidations window shows for the coin (MET-1829). */
  assetClass: 'crypto' | 'tradfi';
  price: number;
  size: number;
  notionalUsd: number;
  /** notionalUsd / 24h turnover × 10000; null when turnover is unknown. */
  impactBps: number | null;
}

export interface LiquidationsTotals {
  longUsd: number;
  shortUsd: number;
  longCount: number;
  shortCount: number;
}

export interface TopToken {
  token: string;
  longUsd: number;
  shortUsd: number;
  longCount: number;
  shortCount: number;
}

export interface LiquidationsSnapshotData {
  liquidations: LiquidationRow[];
  totals: LiquidationsTotals | null;
  topTokens: TopToken[];
}

export interface LiquidationsUpdateData {
  liquidations: LiquidationRow[];
}

export interface LiquidationsMetadataData {
  totals: LiquidationsTotals | null;
  topTokens: TopToken[];
}

export interface SocketEventMap {
  order_update: OrderUpdateData;
  position_update: PositionUpdateData;
  balance_update: BalanceUpdateData;
  finres_update: FinresUpdateData;
  trade_update: TradeUpdateData;
  orderbook_snapshot: OrderBookSnapshotData;
  orderbook_update: OrderBookUpdateData;
  mark_price_update: MarkPriceUpdateData;
  funding_update: FundingUpdateData;
  open_interest_update: OpenInterestUpdateData;
  open_interest_subscribed: { connectionId: number; ticker: string };
  open_interest_unsubscribed: { connectionId: number; ticker: string };
  candle_update: CandleUpdateData;
  candle_subscribed: { connectionId: number; ticker: string; timeFrame: string };
  candle_unsubscribed: { connectionId: number; ticker: string; timeFrame: string };
  ticker_stats_update: TickerStatsUpdateData;
  ticker_stats_subscribed: { connectionId: number; ticker: string };
  ticker_stats_unsubscribed: { connectionId: number; ticker: string };
  subscribed: { connectionId: number };
  unsubscribed: { connectionId: number };
  trade_subscribed: { connectionId: number; ticker: string };
  trade_unsubscribed: { connectionId: number; ticker: string };
  orderbook_subscribed: { connectionId: number; ticker: string };
  orderbook_unsubscribed: { connectionId: number; ticker: string };
  mark_price_subscribed: { connectionId: number; ticker: string };
  mark_price_unsubscribed: { connectionId: number; ticker: string };
  funding_subscribed: { connectionId: number; ticker: string };
  funding_unsubscribed: { connectionId: number; ticker: string };
  notification_subscribed: Record<string, never>;
  notification_unsubscribed: Record<string, never>;
  notification_snapshot: NotificationSnapshotData;
  notification_update: NotificationUpdateData;
  signal_level_subscribed: Record<string, never>;
  signal_level_unsubscribed: Record<string, never>;
  signal_levels_snapshot: SignalLevelsSnapshotData;
  signal_level_placed: SignalLevelPlacedData;
  signal_level_triggered: SignalLevelTriggeredData;
  signal_level_removed: SignalLevelRemovedData;
  signal_levels_removed_all: Record<string, never>;
  signal_levels_removed_triggered: Record<string, never>;
  user_level_subscribed: Record<string, never>;
  user_level_unsubscribed: Record<string, never>;
  user_levels_snapshot: UserLevelsSnapshotData;
  user_level_placed: UserLevel;
  user_level_updated: UserLevel;
  user_level_removed: UserLevelRemovedData;
  user_levels_removed_all: Record<string, never>;
  density_map_subscribed: Record<string, never>;
  density_map_unsubscribed: Record<string, never>;
  density_map_snapshot: DensityMapSnapshotData;
  density_map_update: DensityMapUpdateData;
  large_trades_subscribed: Record<string, never>;
  large_trades_unsubscribed: Record<string, never>;
  large_trades_update: LargeTradesUpdateData;
  liquidations_subscribed: Record<string, never>;
  liquidations_unsubscribed: Record<string, never>;
  liquidations_snapshot: LiquidationsSnapshotData;
  liquidations_update: LiquidationsUpdateData;
  liquidations_metadata: LiquidationsMetadataData;
  density_tasks_subscribed: Record<string, never>;
  density_tasks_unsubscribed: Record<string, never>;
  density_tasks_snapshot: DensityTasksResponse;
  density_tasks_update: DensityTasksResponse;
  error: { error: string };
  connected: void;
  disconnected: void;
}

/** MC-1132: one Settings page (/api/settings/general|combo|recording|sounds): its rows, `changed` (PUT only), `allowed`. */
export type SettingsPageResponse = Record<string, unknown> & {
  changed?: string[];
  allowed: Record<string, unknown>;
  readOnly?: string[];
};

export interface HotkeyBinding {
  action: string;
  binding: string | null;
  bound: boolean;
}

export interface HotkeysResponse {
  common: HotkeyBinding[];
  orderBook: HotkeyBinding[];
  chart: HotkeyBinding[];
  /** The Hotkeys page's own rows, read only (MC-1259). */
  settings: HotkeysPageSettings;
  writable: false;
}

export interface HotkeysPageSettings {
  /** One of `allowed.mouseTradingMode` (default `LmbBuyRmbSell`). */
  mouseTradingMode: string;
  bestPriceLimitHotkeysFollowClosingMode: boolean;
  allowed: { mouseTradingMode: string[] };
}

// ---- Aggregated order book (MC-1128) ----

export interface OpenAggregatedOrderBookRequest {
  /** A workspace or light-workspace tab id from GET /api/ui/state. */
  tabId: number;
  /** With ticker: the connection the book trades on (the main exchange). */
  connectionId?: number;
  /** With connectionId: the coin on that connection. */
  ticker?: string;
  /** The merged connections in the order the book shows them; needs the coin. Omitted = the default set. */
  sourceConnectionIds?: number[];
}

export interface AggregatedOrderBookSourcesRequest {
  /** The merged connections in the order to show them; the main connection is always merged. Omitted = keep. */
  sourceConnectionIds?: number[];
  /** The connection to trade on; one of sourceConnectionIds when both are given. Omitted = keep. */
  mainConnectionId?: number;
}

export interface AggregatedOrderBookResponse {
  status: string;
  externalId: string;
  id: number | null;
  kind: 'aggregatedOrderBook';
  tabId?: number;
  connectionId: number | null;
  ticker: string | null;
  sourceConnectionIds: number[];
  /** Set when the book was added but a later step did not land in time. */
  warning?: string;
}

// ---- Density eat tasks (MC-1261) ----

/**
 * One row of the «Density tasks» window: a task that places an order by itself (REAL MONEY) when the density at
 * `densityPrice` is eaten by `thresholdPercent` (or pulled, with `fireWhenPulled`).
 */
export interface DensityTaskInfo {
  id: number;
  connectionId: number;
  ticker: string;
  /** Buy = a bid density, Sell = an ask density. */
  densitySide: 'Buy' | 'Sell';
  priceFrom: number;
  priceTo: number;
  densityPrice: number;
  thresholdPercent: number;
  fireWhenPulled: boolean;
  action: 'Enter' | 'Close' | 'Reverse';
  direction: 'None' | 'Buy' | 'Sell';
  sizeUsdt: number;
  /** null = no limit. */
  maxSlippagePercent: number | null;
  baselineUsd: number;
  eatenPercent: number;
  status: 'Waiting' | 'Paused' | 'Fired' | 'Cancelled' | 'Failed';
  reason: 'None' | 'Manual' | 'Restart' | 'FeedInterrupted' | 'Pulled' | 'LevelGone' | 'OrderRejected' | 'NoPosition';
  failureText: string | null;
  /** ISO-8601. */
  createDate: string;
}

/** GET /api/density-tasks, and the data of the density_tasks_snapshot / density_tasks_update WebSocket messages (the whole list). */
export interface DensityTasksResponse {
  count: number;
  tasks: DensityTaskInfo[];
}

export interface GetDensityTasksOptions {
  connectionId?: number;
  ticker?: string;
}

/** POST /api/connections/{connectionId}/density-tasks. Unknown fields -> 400. */
export interface CreateDensityTaskRequest {
  ticker: string;
  /** > 0; the price level must have live volume on its side now. */
  densityPrice: number;
  /** Buy = bid density, Sell = ask density; omitted = from the best prices. */
  densitySide?: 'Buy' | 'Sell';
  /** The row; omitted = the density price only. */
  priceFrom?: number;
  priceTo?: number;
  /** 1..100, default 70. */
  thresholdPercent?: number;
  /** Default Enter. */
  action?: 'Enter' | 'Close' | 'Reverse';
  /** Enter only (required for Enter). */
  direction?: 'Buy' | 'Sell';
  /** Enter only (required for Enter), > 0. */
  sizeUsdt?: number;
  /** 0..100, omitted = no limit; not for Close. */
  maxSlippagePercent?: number;
  /** Fire when the density is pulled instead of eaten. Default false. */
  fireWhenPulled?: boolean;
}

export interface DensityTaskResponse {
  status: string;
  /** null after a delete. */
  task: DensityTaskInfo | null;
}

export interface DeleteDensityTasksResponse {
  status: string;
  deleted: number;
}

/** A template of the «Density task settings» window; «Default» (id -1, isDefault) is virtual and read only. */
export interface DensityTaskTemplateInfo {
  id: number;
  name: string;
  isDefault: boolean;
  wholeRow: boolean;
  thresholdPercent: number;
  action: 'Enter' | 'Close' | 'Reverse';
  direction: 'None' | 'Buy' | 'Sell';
  sizeMode: 'WorkingVolume' | 'Fixed';
  sizeUsdt: number;
  /** null = no limit. */
  maxSlippagePercent: number | null;
  fireWhenPulled: boolean;
  /** Read only over the API. */
  hotkey: string | null;
  /** Read only over the API. */
  hotkeyEnabled: boolean;
}

export interface DensityTaskTemplatesResponse {
  count: number;
  templates: DensityTaskTemplateInfo[];
}

/**
 * POST / PUT /api/density-task-templates: `name` is required on create; a PUT changes only the given fields.
 * The hotkey is read only: there is no hotkey field (a body naming `hotkey` / `hotkeyEnabled` is refused with 400).
 */
export interface DensityTaskTemplateRequest {
  name?: string;
  wholeRow?: boolean;
  /** 1..100. */
  thresholdPercent?: number;
  action?: 'Enter' | 'Close' | 'Reverse';
  direction?: 'None' | 'Buy' | 'Sell';
  sizeMode?: 'WorkingVolume' | 'Fixed';
  /** > 0 with sizeMode Fixed. */
  sizeUsdt?: number;
  /** 0..100. */
  maxSlippagePercent?: number;
  /** true = remove the slippage limit; not together with maxSlippagePercent. */
  clearMaxSlippage?: boolean;
  fireWhenPulled?: boolean;
}

export interface DensityTaskTemplateResponse {
  status: string;
  template: DensityTaskTemplateInfo;
}

// ---- MC-1264: workspace layouts, tabs, windows, docking, connections, proxies, app settings ----

export interface WorkspaceLayout {
  id: number;
  name: string;
  savedAt: string;
}

export interface WorkspaceLayoutsResponse {
  layouts: WorkspaceLayout[];
}

export interface SaveWorkspaceLayoutRequest {
  /** 1-100 characters, as the page's name box takes. */
  name: string;
  /** true = replace a layout of the same name (case-insensitive); otherwise such a name answers 409 with `existingId`. */
  overwrite?: boolean;
}

export interface SaveWorkspaceLayoutResponse extends WorkspaceLayout {
  overwritten: boolean;
}

export interface ApplyWorkspaceLayoutResponse {
  id: number;
  name: string;
  applied: true;
  /** null, or the reason the layout opened only in part. */
  incomplete: string | null;
  /** The books whose connection or ticker was not found. */
  unmatched: { exchange: string; marketType: string; ticker: string }[];
  unboundLinkGroups: number;
}

export interface DeleteWorkspaceLayoutResponse {
  id: number;
  name: string;
  deleted: true;
}

/** The tab shape answered by addTab, addToTab and updateTab. */
export interface TabControlResponse {
  windowId: number;
  tabId: number;
  tabName: string | null;
  color: string | null;
  position: number;
  /** The tab's document externalIds. */
  documents: string[];
}

export interface AddTabContentRequest {
  kind: 'orderBook' | 'chart' | 'tradingViewChart' | 'orderBookWithChart';
  /** orderBookWithChart only; default below. */
  chartPosition?: 'above' | 'below';
  /** orderBookWithChart only; default chart. */
  chartType?: 'chart' | 'tradingViewChart';
  /** orderBookWithChart only: 1 or 2; default 1. */
  orderBooks?: 1 | 2;
}

export interface UpdateTabRequest {
  /** 1-100 characters, not blank. */
  name?: string;
  /** "#RRGGBB", or "" to remove the colour. */
  color?: string;
  /** The 0-based place among the window's tabs. */
  position?: number;
}

export interface DuplicateTabResponse {
  sourceTabId: number;
  windowId: number;
  tabId: number;
  tabName: string | null;
}

export interface UpdateWindowPlacementRequest {
  /** Screen coordinates within ±20000 pixels. */
  top?: number;
  left?: number;
  /** 100-20000 pixels. */
  width?: number;
  height?: number;
  state?: 'normal' | 'minimized' | 'maximized';
  pinOnTop?: boolean;
}

export interface WorkspaceWindowResponse {
  windowId: number;
  windowType: string;
  top: number;
  left: number;
  width: number;
  height: number;
  state: string;
  pinOnTop: boolean;
}

export interface DuplicateWindowResponse {
  sourceWindowId: number;
  window: WorkspaceWindowResponse;
}

export interface DockDocumentRequest {
  action: 'float' | 'dock' | 'move';
  /** With action move only: the tab the document goes into. */
  tabId?: number;
}

export interface DockDocumentResponse {
  externalId: string;
  action: string;
  windowId: number | null;
  tabId: number | null;
  floating: boolean;
  /** false when the document already was so. */
  changed: boolean;
}

export type SettingsWindowPage =
  | 'connections'
  | 'hotkeys'
  | 'proxy'
  | 'display'
  | 'displayGeneral'
  | 'themes'
  | 'windowBar'
  | 'general'
  | 'recording';

export interface WhatsNewResponse {
  available: boolean;
  installedVersion: string | null;
  offeredVersion: string | null;
  entries: { version: string; key: string; title: string; text: string; where: string | null }[];
}

export interface ConnectAllReadOnlyResponse {
  /** The new connection ids. */
  created: number[];
  excludedMarketIds: number[];
}

export interface ConnectionSettings {
  id: number;
  name: string;
  marketId: number;
  color: string | null;
  order: number;
  autoConnect: boolean;
  depthType: string;
  proxyId: number | null;
  proxyName: string | null;
  useProxyForMarketData: boolean;
  syncOrderBookAndTape: boolean;
  /** The state as a name, e.g. Disconnected. */
  state: string;
}

export interface UpdateConnectionSettingsRequest {
  name?: string;
  /** "#RRGGBB", or "" for no colour. */
  color?: string;
  /** The 1-based place in the connection list. */
  order?: number;
  autoConnect?: boolean;
  /** A ConnectionDepthType name; Combined is HyperLiquid's only. */
  depthType?: string;
  /** A proxy id from getProxies; 0 = no proxy. */
  proxyId?: number;
  useProxyForMarketData?: boolean;
  /** Binance USDⓈ-M futures only. */
  syncOrderBookAndTape?: boolean;
}

export interface ProxyServer {
  id: number;
  name: string;
  /** null for a built-in proxy. */
  ip: string | null;
  port: string | null;
  isDefault: boolean;
}

export interface ProxiesResponse {
  proxies: ProxyServer[];
}

/** Never a login or a password: those are entered on the page. */
export interface ProxyRequest {
  name?: string;
  ip?: string;
  /** 1-65535. */
  port?: string;
}

export interface ProxyLatencyResponse {
  connectionId: number;
  measurable: boolean;
  /** proxyId null = no proxy. */
  results: { proxyId: number | null; name: string; milliseconds: number | null; failure: string | null }[];
}

export interface WindowBarItem {
  id: string;
  visible: boolean;
  name?: string | null;
  display?: 'Icon' | 'Text' | 'IconText' | null;
}

export interface WindowBarTopEntry extends WindowBarItem {
  /** A group's items; absent on a button. */
  items?: WindowBarItem[] | null;
}

export interface WindowBarSettings {
  isDefault: boolean;
  topMenu: WindowBarTopEntry[] | null;
  plusMenu: WindowBarTopEntry[] | null;
  titleBarIcons: WindowBarItem[] | null;
  knownIds: string[];
}

/** Each list given replaces the saved one; reset: true alone restores the default bar. */
export interface UpdateWindowBarRequest {
  topMenu?: WindowBarTopEntry[];
  plusMenu?: WindowBarTopEntry[];
  titleBarIcons?: WindowBarItem[];
  reset?: boolean;
}

export interface BackgroundSettings {
  imageSet: boolean;
  /** 0-100. */
  transparency: number;
}

export interface TitleBarSettings {
  windowActivationSync: boolean;
  /** The clock's UTC offset in hours, -12 to 12. */
  displayTimeZone: number;
  newYearSnow: boolean;
}

export interface UpdateStatusResponse {
  installedVersion: string;
  offeredVersion: string | null;
  status: string;
  /** The download percent while Downloading, else null. */
  progress: number | null;
}
