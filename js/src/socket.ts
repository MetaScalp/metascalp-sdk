import type {
  DensityMapSubscribeOptions,
  LargeTradesSubscribeOptions,
  LiquidationsSubscribeOptions,
  SocketEventMap,
} from './types';

const WS_PORT_START = 17845;
const WS_PORT_END = 17855;

type EventName = keyof SocketEventMap;
type Listener<K extends EventName> = (data: SocketEventMap[K]) => void;

/**
 * WebSocket client for MetaScalp real-time updates.
 * Supports connection-level subscriptions (orders, positions, balances)
 * and market data subscriptions (trades, order book) scoped by connectionId + ticker.
 */
export class MetaScalpSocket {
  private ws: WebSocket | null = null;
  private listeners = new Map<string, Set<Function>>();
  private _port: number;
  private _connected = false;

  constructor(port: number) {
    this._port = port;
  }

  /**
   * Scans ports 17845–17855 to find the MetaScalp WebSocket server.
   * Returns a connected socket or throws if not found.
   */
  static async discover(timeoutMs = 1000): Promise<MetaScalpSocket> {
    for (let port = WS_PORT_START; port <= WS_PORT_END; port++) {
      try {
        const socket = new MetaScalpSocket(port);
        await socket.connect(timeoutMs);
        return socket;
      } catch {
        // try next port
      }
    }
    throw new Error(`MetaScalp WebSocket not found on ports ${WS_PORT_START}-${WS_PORT_END}`);
  }

  get port(): number {
    return this._port;
  }

  get connected(): boolean {
    return this._connected;
  }

  /**
   * Connect to the WebSocket server.
   */
  connect(timeoutMs = 5000): Promise<void> {
    return new Promise((resolve, reject) => {
      const url = `ws://127.0.0.1:${this._port}/`;

      // Support both browser WebSocket and Node.js ws
      const WS = typeof WebSocket !== 'undefined' ? WebSocket : require('ws');
      this.ws = new WS(url) as WebSocket;

      const timer = setTimeout(() => {
        this.ws?.close();
        reject(new Error(`Connection timeout after ${timeoutMs}ms`));
      }, timeoutMs);

      this.ws.onopen = () => {
        clearTimeout(timer);
        this._connected = true;
        this.emit('connected', undefined as any);
        resolve();
      };

      this.ws.onerror = () => {
        clearTimeout(timer);
        reject(new Error(`Failed to connect to ws://127.0.0.1:${this._port}/`));
      };

      this.ws.onmessage = (event: MessageEvent) => {
        try {
          const raw = JSON.parse(typeof event.data === 'string' ? event.data : event.data.toString());
          const msg = normalize(raw);
          if (msg.type && msg.data !== undefined) {
            this.emit(msg.type as EventName, msg.data);
          }
        } catch {
          // ignore malformed messages
        }
      };

      this.ws.onclose = () => {
        this._connected = false;
        this.emit('disconnected', undefined as any);
      };
    });
  }

  /**
   * Disconnect from the WebSocket server.
   */
  disconnect(): void {
    this.ws?.close();
    this.ws = null;
    this._connected = false;
  }

  // ---- Connection-level subscriptions ----
  // Use these to receive order, position, balance, and finres updates
  // for ALL tickers on a connection.
  // Events: 'order_update', 'position_update', 'balance_update', 'finres_update'

  /**
   * Subscribe to order, position, balance, and finres updates for a connection.
   * This covers ALL tickers on the connection.
   *
   * Events you'll receive:
   * - `order_update` — order created/modified/filled/cancelled
   * - `position_update` — position opened/changed/closed
   * - `balance_update` — account balances changed
   * - `finres_update` — financial results recalculated
   */
  subscribe(connectionId: number): void {
    this.send('subscribe', { connectionId });
  }

  /**
   * Unsubscribe from connection-level updates.
   */
  unsubscribe(connectionId: number): void {
    this.send('unsubscribe', { connectionId });
  }

  // ---- Market data subscriptions ----
  // Use these to receive real-time market data for a SPECIFIC ticker on a connection.
  // These are independent from subscribe() — you can use one without the other.
  // Events: 'trade_update', 'orderbook_snapshot', 'orderbook_update'

  /**
   * Subscribe to real-time trade updates for a specific ticker.
   * Independent from subscribe() — only sends trade data for this exact ticker.
   *
   * Event: `trade_update`
   *
   * Trades are aggregated server-side using the order book's `AddingTicksForAPeriod`
   * setting (per-(connection, ticker), default 200 ms). Consecutive same-side trades inside
   * the window are merged into one entry — `size` is summed, `price` and `time` track the
   * latest merged trade. Set `AddingTicksForAPeriod = 0` in the order book settings to
   * receive the raw stream.
   */
  subscribeTrades(connectionId: number, ticker: string): void {
    this.send('trade_subscribe', { connectionId, ticker });
  }

  /**
   * Unsubscribe from trade updates for a specific ticker.
   */
  unsubscribeTrades(connectionId: number, ticker: string): void {
    this.send('trade_unsubscribe', { connectionId, ticker });
  }

  /**
   * Subscribe to order book updates for a specific ticker.
   * When zoomIndex is 0 (default), you receive the full order book + incremental updates.
   * When zoomIndex > 1, price levels are aggregated into zoomed buckets.
   *
   * Optional filters:
   *  - `depthLevels` (must be >= 1): trims the snapshot to the top N price levels per side
   *    (asks ascending, bids descending), applied AFTER zoom and `depthPercent`.
   *    Filters the snapshot ONLY — incremental updates are unaffected.
   *  - `depthPercent` (must be > 0): per-side band as a percentage, anchored on best ask /
   *    best bid (NOT mid). Asks kept where price <= bestAsk * (1 + depthPercent / 100);
   *    bids where price >= bestBid * (1 - depthPercent / 100). Applies to both snapshot
   *    and updates; the band refreshes from the latest known best ask / best bid on each
   *    event. If a side's anchor is unknown, that side is not filtered (degrades open).
   *  - `fetchSnapshot` (default `true`): when `false` AND this subscriber is the first to
   *    ask for the ticker, the exchange REST snapshot fetch is skipped — only the WS delta
   *    feed is subscribed. Useful for mass-subscribing 100+ tickers without hitting exchange
   *    REST rate limits. Seed state separately via `MetaScalpClient.getOrderBookSnapshot()`
   *    when needed. If a later subscriber requests a snapshot, it is fetched lazily and
   *    delivered to all subscribers.
   *  bestAsk / bestBid payload fields are never filtered.
   *
   * Events: `orderbook_snapshot` (once, unless `fetchSnapshot=false`), then `orderbook_update` (continuous)
   */
  subscribeOrderBook(
    connectionId: number,
    ticker: string,
    zoomIndex = 0,
    depthLevels?: number,
    depthPercent?: number,
    fetchSnapshot = true,
  ): void {
    const data: Record<string, unknown> = { connectionId, ticker, zoomIndex };
    if (depthLevels !== undefined) data.depthLevels = depthLevels;
    if (depthPercent !== undefined) data.depthPercent = depthPercent;
    // Only send fetchSnapshot when non-default, for compatibility with older servers
    if (!fetchSnapshot) data.fetchSnapshot = false;
    this.send('orderbook_subscribe', data);
  }

  /**
   * Unsubscribe from order book updates for a specific ticker.
   */
  unsubscribeOrderBook(connectionId: number, ticker: string): void {
    this.send('orderbook_unsubscribe', { connectionId, ticker });
  }

  /**
   * Subscribe to mark price updates for a specific ticker (futures only).
   * No initial snapshot — only live updates. Spot connections will not emit any updates.
   *
   * Event: `mark_price_update`
   */
  subscribeMarkPrice(connectionId: number, ticker: string): void {
    this.send('mark_price_subscribe', { connectionId, ticker });
  }

  /**
   * Unsubscribe from mark price updates for a specific ticker.
   */
  unsubscribeMarkPrice(connectionId: number, ticker: string): void {
    this.send('mark_price_unsubscribe', { connectionId, ticker });
  }

  /**
   * Subscribe to funding rate updates for a specific ticker (perpetual futures only).
   * No initial snapshot — only live updates. Spot and dated-futures connections will not emit any updates.
   *
   * Event: `funding_update`
   */
  subscribeFunding(connectionId: number, ticker: string): void {
    this.send('funding_subscribe', { connectionId, ticker });
  }

  /**
   * Unsubscribe from funding rate updates for a specific ticker.
   */
  unsubscribeFunding(connectionId: number, ticker: string): void {
    this.send('funding_unsubscribe', { connectionId, ticker });
  }

  /**
   * Subscribe to open interest (base coin) on a derivative venue with open interest; any other market gets an `error` with the reason.
   * The terminal polls the exchange about every 5 s (4 s on Binance and MEXC) while at least one subscriber exists.
   *
   * Event: `open_interest_update`
   */
  subscribeOpenInterest(connectionId: number, ticker: string): void {
    this.send('open_interest_subscribe', { connectionId, ticker });
  }

  /**
   * Unsubscribe from open interest for a specific ticker.
   */
  unsubscribeOpenInterest(connectionId: number, ticker: string): void {
    this.send('open_interest_unsubscribe', { connectionId, ticker });
  }

  /**
   * Subscribe to the forming price candle of one ticker and timeframe (`S1` ... `D1`). The current candle arrives once
   * the history is read, then the candle on every change.
   *
   * Event: `candle_update`
   */
  subscribeCandles(connectionId: number, ticker: string, timeFrame: string): void {
    this.send('candle_subscribe', { connectionId, ticker, timeFrame });
  }

  /**
   * Unsubscribe from the candle of a ticker and timeframe.
   */
  unsubscribeCandles(connectionId: number, ticker: string, timeFrame: string): void {
    this.send('candle_unsubscribe', { connectionId, ticker, timeFrame });
  }

  /**
   * Subscribe to the 24h price change % and volume of a ticker (its name as `getTickers` gives it), sent when the venue
   * sends a change.
   *
   * Event: `ticker_stats_update`
   */
  subscribeTickerStats(connectionId: number, ticker: string): void {
    this.send('ticker_stats_subscribe', { connectionId, ticker });
  }

  /**
   * Unsubscribe from the 24h values of a ticker.
   */
  unsubscribeTickerStats(connectionId: number, ticker: string): void {
    this.send('ticker_stats_unsubscribe', { connectionId, ticker });
  }

  // ---- Notification subscriptions ----
  // App-wide notifications (trades, signal levels, large amounts, screener).
  // Independent from subscribe() — no connectionId required.
  // Events: 'notification_snapshot', 'notification_update'

  /**
   * Subscribe to app-wide notifications. Receives a snapshot of recent notifications, then live updates.
   * Independent from subscribe() — no connectionId required.
   *
   * Events: `notification_snapshot` (once), then `notification_update` (continuous)
   */
  subscribeNotifications(): void {
    this.send('notification_subscribe', {});
  }

  /**
   * Unsubscribe from notification updates.
   */
  unsubscribeNotifications(): void {
    this.send('notification_unsubscribe', {});
  }

  // ---- Signal level subscriptions ----

  /**
   * Subscribe to signal level events. Every subscribe receives `signal_level_subscribed`, then a
   * `signal_levels_snapshot`, then live events. `connectionId` / `ticker` narrow the snapshot only.
   */
  subscribeSignalLevels(filter?: { connectionId?: number; ticker?: string }): void {
    this.send('signal_level_subscribe', { ...filter });
  }

  unsubscribeSignalLevels(): void {
    this.send('signal_level_unsubscribe', {});
  }

  /**
   * Subscribe to user (plain) level events. Every subscribe receives `user_level_subscribed`, then a
   * `user_levels_snapshot`, then live events. `connectionId` / `ticker` narrow the snapshot only.
   */
  subscribeUserLevels(filter?: { connectionId?: number; ticker?: string }): void {
    this.send('user_level_subscribe', { ...filter });
  }

  unsubscribeUserLevels(): void {
    this.send('user_level_unsubscribe', {});
  }

  // ---- Density eat task subscriptions (MC-1261) ----

  /**
   * Subscribe to the density eat tasks. Receives `density_tasks_subscribed`, then a `density_tasks_snapshot`
   * `{ count, tasks }`, then a `density_tasks_update` with the WHOLE list after each change (created, paused, resumed,
   * eaten % progress, fired, pulled, failed, deleted); changes within ~250 ms come as one update.
   */
  subscribeDensityTasks(): void {
    this.send('density_tasks_subscribe', {});
  }

  unsubscribeDensityTasks(): void {
    this.send('density_tasks_unsubscribe', {});
  }

  // ---- MetaBroker analytics streams ----
  // Density map / large trades / liquidations — app-wide feeds relayed from the MetaBroker
  // backend (the same data the terminal's analytics windows show). No connectionId required.
  // One subscription per feed per socket: re-subscribing REPLACES the config.

  /**
   * Subscribe to the MetaBroker density map notifications stream — order book walls, each
   * reported exactly once on first sight of its id. `exchangeMarkets` is required and must
   * be non-empty; everything else defaults to the terminal's Density Map window defaults
   * (coefficients 3/2/1, lifetimes 5 min, quote assets USDT). Re-subscribing replaces the
   * config and re-sends a `density_map_snapshot` of the new filter's walls, without replaying already-notified walls.
   * `assetClasses` (optional) is the window's «asset classes» filter: crypto, stablecoins, commodities, stocks,
   * indices; omitted, empty or all five = no filter.
   *
   * Events: `density_map_snapshot` (after the ack; may be empty — it resolves the loading
   * state), then `density_map_update` (continuous).
   */
  subscribeDensityMap(options: DensityMapSubscribeOptions): void {
    this.send('density_map_subscribe', { ...options });
  }

  /**
   * Stop the density map stream (tears down the upstream feed).
   */
  unsubscribeDensityMap(): void {
    this.send('density_map_unsubscribe', {});
  }

  /**
   * Subscribe to the MetaBroker large trades stream — aggregated trade prints, final and
   * append-only (no snapshot; history starts at subscribe time). `exchangeMarkets` is
   * required and must be non-empty; `aggregationMs` defaults to 500 (0 = every raw print).
   * `assetClasses` (optional) is the window's «asset classes» filter: crypto, stablecoins, commodities, stocks,
   * indices; omitted, empty or all five = no filter. Re-subscribing replaces the config.
   *
   * Event: `large_trades_update`
   */
  subscribeLargeTrades(options: LargeTradesSubscribeOptions): void {
    this.send('large_trades_subscribe', { ...options });
  }

  /**
   * Stop the large trades stream.
   */
  unsubscribeLargeTrades(): void {
    this.send('large_trades_unsubscribe', {});
  }

  /**
   * Subscribe to the MetaBroker cross-exchange liquidations stream (futures only).
   * No MetaBroker login is needed: the upstream is the screener-v2 hub signed with the shared
   * service key. `exchanges` is required and must be non-empty. Re-subscribing
   * replaces the filters and the server re-sends a snapshot.
   *
   * Events: `liquidations_snapshot` (after every subscribe/replace), `liquidations_update`
   * (live rows, newest first), `liquidations_metadata` (totals + top tokens, sub-second cadence).
   */
  subscribeLiquidations(options: LiquidationsSubscribeOptions): void {
    this.send('liquidations_subscribe', { ...options });
  }

  /**
   * Stop the liquidations stream.
   */
  unsubscribeLiquidations(): void {
    this.send('liquidations_unsubscribe', {});
  }

  // ---- Event handling ----

  /**
   * Register an event listener.
   */
  on<K extends EventName>(event: K, listener: Listener<K>): this {
    if (!this.listeners.has(event)) {
      this.listeners.set(event, new Set());
    }
    this.listeners.get(event)!.add(listener);
    return this;
  }

  /**
   * Remove an event listener.
   */
  off<K extends EventName>(event: K, listener: Listener<K>): this {
    this.listeners.get(event)?.delete(listener);
    return this;
  }

  /**
   * Register a one-time event listener.
   */
  once<K extends EventName>(event: K, listener: Listener<K>): this {
    const wrapper = ((data: SocketEventMap[K]) => {
      this.off(event, wrapper as Listener<K>);
      listener(data);
    }) as Listener<K>;
    return this.on(event, wrapper);
  }

  /**
   * Wait for a specific event. Useful for awaiting acknowledgements.
   */
  waitFor<K extends EventName>(event: K, timeoutMs = 5000): Promise<SocketEventMap[K]> {
    return new Promise((resolve, reject) => {
      const timer = setTimeout(() => {
        this.off(event, handler);
        reject(new Error(`Timeout waiting for '${event}'`));
      }, timeoutMs);
      const handler = ((data: SocketEventMap[K]) => {
        clearTimeout(timer);
        resolve(data);
      }) as Listener<K>;
      this.once(event, handler);
    });
  }

  // ---- Internals ----

  private send(type: string, data: Record<string, unknown>): void {
    if (!this.ws || !this._connected) {
      throw new Error('Not connected');
    }
    this.ws.send(JSON.stringify({ type, data }));
  }

  private emit(event: string, data: unknown): void {
    const set = this.listeners.get(event);
    if (set) {
      for (const fn of set) {
        try { fn(data); } catch { /* listener error */ }
      }
    }
  }
}

/**
 * Normalize PascalCase keys from server to camelCase.
 */
function normalize(obj: unknown): any {
  if (obj === null || obj === undefined) return obj;
  if (Array.isArray(obj)) return obj.map(normalize);
  if (typeof obj !== 'object') return obj;
  const out: Record<string, unknown> = {};
  for (const [k, v] of Object.entries(obj as Record<string, unknown>)) {
    const camel = k.charAt(0).toLowerCase() + k.slice(1);
    out[camel] = normalize(v);
  }
  return out;
}
