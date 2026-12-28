# MetaScalp SDK

Official SDK for [MetaScalp](https://metascalp.io) API — connect your trading bots and scripts to the MetaScalp terminal via REST and WebSocket.

MetaScalp exposes a local API that lets you query exchange data, execute trades, and stream real-time market data (trades, order book, mark/index price, funding) and account updates (orders, positions, balances) — plus manage signal levels, plain levels, chart annotations, the notification feed and the terminal UI itself, and stream the MetaBroker analytics feeds (density map, large trades, liquidations).

## Available SDKs

| Language | Directory | Install |
|----------|-----------|---------|
| **JavaScript / TypeScript** | [`js/`](./js) | `npm install metascalp` |
| **Python** | [`python/`](./python) | `pip install metascalp` |
| **C# / .NET** | [`dotnet/`](./dotnet) | `dotnet add package MetaScalp.Sdk` |

## Quick Start

### JavaScript / TypeScript

```typescript
import { MetaScalpClient, MetaScalpSocket } from 'metascalp';

// REST — discover MetaScalp and query data
const client = await MetaScalpClient.discover();
const { connections } = await client.getConnections();
const conn = connections[0];

// Place a limit buy order
await client.placeOrder(conn.id, {
  ticker: 'BTCUSDT',
  side: 1,
  price: 65000,
  size: 0.01,
  type: 0
});

// WebSocket — stream real-time updates
const socket = await MetaScalpSocket.discover();

// Connection-level: orders, positions, balances for ALL tickers on this connection
socket.subscribe(conn.id);
socket.on('order_update', (data) => console.log('Order:', data));
socket.on('position_update', (data) => console.log('Position:', data));
socket.on('balance_update', (data) => console.log('Balance:', data));

// Market data: trades and order book for a SPECIFIC ticker (independent from subscribe)
socket.subscribeTrades(conn.id, 'BTCUSDT');
socket.on('trade_update', (data) => console.log('Trade:', data));

socket.subscribeOrderBook(conn.id, 'BTCUSDT');
socket.on('orderbook_snapshot', (data) => console.log('OB Snapshot:', data));
socket.on('orderbook_update', (data) => console.log('OB Update:', data));
```

### Python

```python
import asyncio
from metascalp import MetaScalpClient, MetaScalpSocket

async def main():
    # REST
    client = await MetaScalpClient.discover()
    connections = await client.get_connections()
    conn = connections['connections'][0]

    # Place order
    await client.place_order(conn['id'], ticker='BTCUSDT', side=1, price=65000, size=0.01)

    # WebSocket
    socket = await MetaScalpSocket.discover()

    # Connection-level events (from subscribe) — all tickers
    @socket.on('order_update')
    def on_order(data):
        print(f"Order: {data['ticker']} {data['side']} {data['status']}")

    @socket.on('balance_update')
    def on_balance(data):
        print(f"Balance: {data}")

    # Market data events (from subscribe_trades / subscribe_order_book) — specific ticker
    @socket.on('trade_update')
    def on_trade(data):
        print(f"Trade: {data}")

    @socket.on('orderbook_snapshot')
    def on_snapshot(data):
        print(f"Snapshot: {len(data['asks'])} asks, {len(data['bids'])} bids")

    # Connection-level: orders, positions, balances for ALL tickers
    socket.subscribe(conn['id'])

    # Market data: trades and order book for a SPECIFIC ticker (independent from subscribe)
    socket.subscribe_trades(conn['id'], 'BTCUSDT')
    socket.subscribe_order_book(conn['id'], 'BTCUSDT')

    await socket.listen_forever()

asyncio.run(main())
```

### C# / .NET

```csharp
using MetaScalp.Sdk;

// REST
var client = await MetaScalpClient.DiscoverAsync();
var connections = await client.GetConnectionsAsync();
var conn = connections.First();

await client.PlaceOrderAsync(conn.Id, new PlaceOrderRequest
{
    Ticker = "BTCUSDT",
    Side = 1,
    Price = 65000m,
    Size = 0.01m,
    Type = 0
});

// WebSocket
var socket = await MetaScalpSocket.DiscoverAsync();

// Connection-level events (from Subscribe) — all tickers
socket.OnOrderUpdate += (data) => Console.WriteLine($"Order: {data.Ticker} {data.Side} {data.Status}");
socket.OnBalanceUpdate += (data) => Console.WriteLine($"Balance updated");

// Market data events (from SubscribeTrades / SubscribeOrderBook) — specific ticker
socket.OnTradeUpdate += (data) => Console.WriteLine($"Trade: {data.Ticker} {data.Trades.Count} trades");
socket.OnOrderBookSnapshot += (data) => Console.WriteLine($"OB: {data.Asks.Count} asks, {data.Bids.Count} bids");

// Connection-level: orders, positions, balances for ALL tickers
socket.Subscribe(conn.Id);

// Market data: trades and order book for a SPECIFIC ticker (independent from Subscribe)
socket.SubscribeTrades(conn.Id, "BTCUSDT");
socket.SubscribeOrderBook(conn.Id, "BTCUSDT");
```

## API Overview

Full reference with request/response shapes: [MetaScalp API docs](https://metascalp.github.io/metascalp-sdk/) ([markdown](./docs/MetaScalp-Api.md)).

### REST Endpoints

| Method | Endpoint | Description |
|--------|----------|-------------|
| `GET` | `/ping` | Discover running MetaScalp instance |
| `GET` | `/api/connections` | List active exchange connections, then the configured ones that are not connected (`State: 0`) |
| `GET` | `/api/connections/{id}` | Get single connection details |
| `GET` | `/api/connections/{id}/tickers` | List available tickers (`?Refresh=true` re-fetches from the exchange); rows carry the price / size steps and limits, market type, description, short permission, price band, expiry and listing date |
| `GET` | `/api/connections/{id}/orders?Ticker=X` | Get open orders (without `Ticker`: every open order of the account, as the Orders window reads them) |
| `GET` | `/api/trades` | Trades history of the Trades window (filters `connectionIds`, `ticker`, `direction`, `closeDateFrom`, `closeDateTo`, `page`, `pageSize` 1-100) with `totalProfit` / `totalCommission` of the whole filter; no exchange request |
| `GET` | `/api/trades/{tradeId}/orders` | The orders (fills) the Trades window shows under one trade |
| `GET` | `/api/finres` | PnL snapshot of the Finres window: result, fee, funds, available, blocked per connection and coin (`known: false` with a reason when nothing is held); no exchange request |
| `GET` | `/api/connections/{id}/positions` | Get open positions |
| `GET` | `/api/connections/{id}/balance` | Get account balances |
| `GET` | `/api/connections/{id}/orderbook-snapshot?Ticker=X` | One-shot fresh order book snapshot from the exchange REST endpoint |
| `GET` | `/api/connections/{id}/open-interest?Ticker=X` | Current open interest in base coin (derivative venues with open interest; `501` with a reason elsewhere) |
| `GET` | `/api/connections/{id}/open-interest/history?Ticker=X&TimeFrame=M5` | Open-interest history (base coin; `historyAvailable=false` on seconds/M1/M3) |
| `GET` | `/api/connections/{id}/open-interest/candles?Ticker=X&TimeFrame=S5` | Open interest by the second: open / high / low / close candles of 1–30 s for the last day, from MetaScalp's cluster service (optional `From` / `To`; `candlesAvailable=false` with a reason when the service has none) |
| `GET` | `/api/connections/{id}/cluster-snapshot?Ticker=X&TimeFrame=M5` | Cluster (volume profile) snapshot; `Columns=1..100` fills more history than the default 10 columns |
| `GET` | `/api/connections/{id}/candles?Ticker=X&TimeFrame=M15` | Price candles (OHLCV) of any ticker and timeframe, the history the chart loads (optional `From` / `To` / `Limit` up to 5000) |
| `GET` | `/api/connections/{id}/ticker-stats?Ticker=X`, `.../mark-price?Ticker=X` | 24h change % and volume; mark price, index price and funding rate now |
| `GET` | `/api/connections/{id}/leverage-limits?Ticker=X` | Max leverage / max position, live from the venue's risk-limit tiers |
| `GET` | `/api/link-groups/{groupId}/orderbook-snapshots` | Order books of every panel currently in a link group |
| `POST` | `/api/connections/{id}/orders` | Place an order |
| `POST` | `/api/connections/{id}/orders/cancel` | Cancel an order |
| `POST` | `/api/connections/{id}/orders/cancel-all` | Cancel all orders for a ticker |
| `GET/POST/PUT/DELETE` | `/api/connections/{id}/signal-levels[/{slId}]` | Full signal-level CRUD (+ `DELETE /api/signal-levels/triggered`) |
| `GET/POST/PUT/DELETE` | `/api/connections/{id}/user-levels[/{ulId}]` | Full user (plain) level CRUD |
| `GET/DELETE` | `/api/density-tasks[/{taskId}]` | Density eat tasks («Density tasks» window, MC-1261): the list (optional `connectionId` / `ticker`), delete one, delete all (`?inactiveOnly=true` = only Fired / Cancelled / Failed) |
| `POST` | `/api/connections/{id}/density-tasks`, `/api/density-tasks/{taskId}/pause`, `.../resume` | Create a density eat task as the order-book dialog does (**real money**: it places an order by itself when the density is eaten or pulled), pause a Waiting task, resume a Paused one |
| `GET/POST/PUT/DELETE` | `/api/density-task-templates[/{templateId}]` | Density task template CRUD («Density task settings»; «Default» id `-1` is read only; the template hotkey is read only) |
| `GET/PUT/POST/DELETE` | `/api/connections/{id}/annotations[/{type}[/{index}]]` | Chart annotations (`lines`, `horizontal-lines`, `horizontal-rays`, `rays`): read all four lists, replace a list, append one, delete by index, clear all |
| `GET/PUT` | `/api/connections/{id}/orderbook-settings?Ticker=X` | Read / partially update order book settings (incl. the iceberg rows, widths and digit grouping (MC-1259); `ZoomStepMode`: `Linear` / `Logarithmic` (1…9 per decade) / `Logarithmic125` (1-2-5); `ExecutedOrdersDisplayMode`: `Disabled` / `AllTrades` / `RemainingTrades` — the tape's executed-order overlay, with `ShowExecutedOrders` kept as its legacy bool; `TicksDisplayMode` — `Standard` / `Smooth` / `Animated` (the standard tape glides smoothly to its new place on each new trade); `AutoCenterThreshold` — auto-centering 0–10, `Autoscroll` kept as its legacy on/off view; `LargeAmount3` / `LargeAmount4` with their `Usd` and alert twins — large volume levels 3 and 4; `ShowSlTpPnl` — expected PnL under the SL / TP labels; `SignalLevelTriggerSource`: `TradePrice` / `BestBidAsk`; `InfoPanel` — the info panel's buttons and metrics, their order; display fields such as `ClusterBarFillMode`, `TicksDisplayMode`, `ShowLiquidationPrice`, `MaxDigitsInPriceScale`; the rows that were app-wide before MC-1278: `AmountBarFillEdge` / `ClusterBarFillEdge` / `AmountTextEdge` / `ClusterTextEdge` (`Left` / `Right`), `ShowClusterChangePercent`, `SaveClusterDataLocally`, `PriceChangePercentDecimals`, `OpenPositionPanelPosition`) |
| `POST` | `/api/notifications` | Inject a custom row into the notification feed |
| `GET` | `/api/ui/state`, `/api/ui/windows/{windowId}` | Read-only inventory of the open UI (windows, tabs, documents) |
| `POST` | `/api/ui/windows`, `.../{windowId}/close`, `.../{windowId}/activate` | Open a window at a place/size, close one, bring one to the front (also «Positions», «Orders», «Automated trading», the trade tape, the Analytics windows and the Messenger, own or docked: MC-1127) |
| `POST` | `/api/ui/tabs/{tabId}/close`, `.../{tabId}/activate` | Close one tab by id (refuses a window's only tab), switch to one tab by id — ids from `GET /api/ui/state` |
| `GET/POST/PUT/DELETE` | `/api/screener/templates[/{templateId}]` | Screener template CRUD (+ `GET .../{id}/data` for a headless full-row snapshot) |
| `GET` | `/api/screener/data?templateIds=A,B` | The joined rows of several checked templates (one screener window), each with `templateNames` |
| `GET` | `/api/arbitrage-screener/data`, `.../settings` | The Arbitrage screener's pairs as its window shows them (per-request filters), the window's settings |
| `GET` | `/api/twap-screener/data`, `.../settings` | The TWAP screener's lines as its window shows them (per-request filters), the window's settings |
| `GET/PUT` | `/api/appearance`, `/api/appearance/general`, `/api/appearance/active-theme` | Settings → Display: themes and the display options (incl. `hideExchangeIcons`, «Скрывать иконки бирж в стаканах и графиках»; `newYearAnimationOff`, «Отключить новогоднюю анимацию»; `splashSound`, «Звук заставки») (`GET .../font-families` lists the fonts) |
| `POST/PUT/DELETE` | `/api/appearance/themes[/{themeId}]` | Copy, rename, delete a theme (built-in themes are read-only: 409) |
| `GET/PUT` | `/api/appearance/themes/{themeId}/colors`, `.../text-styles` | Every colour row and every «Шрифты» row of a theme |
| `GET/PUT` | `/api/chart-settings` | Settings → Chart: read / partially update every row — the open-interest pane (`openInterestDisplayMode`: `None` / `Histogram` / `Chart`), timeframes, volume (`volumeDisplayMode`: `None` / `Histogram` / `BuySell` / `HistogramAndBuySell`; `volumeUnit`: `Currency` / `Lots`), levels, trades and orders on charts, cluster charts (`clusterChartsEnabled`), magnet, automatic levels |
| `GET/PUT` | `/api/connections/{id}/chart-settings?Ticker=X` | Chart settings of one instrument: read / partially update (header parts, magnet, timeframes, volume, open interest, levels, colours and line widths); `applyTo`: `instrument` / `connection` / `everywhere` (MC-1278) |
| `GET/PUT` | `/api/settings/general`, `/api/settings/combo`, `/api/settings/recording`, `/api/settings/sounds` | Settings → General («Общие», incl. the warning before closing with active orders or positions; the volume bar edges `amountBarFillEdge` / `clusterBarFillEdge` and the volume number edges `amountTextEdge` / `clusterTextEdge`, `Left` / `Right`), Combo (incl. `chartTimeFrames`, the combo chart's four slot timeframes), Recording, Sound notifications: read / partially update every row as the page saves it; `allowShortOnSpotMarket`, the recording folder and the microphone are read only |
| `GET` | `/api/settings/hotkeys` | Every hotkey action of the common, order book and chart pages with its key or `bound: false`, plus the page's `settings` (`mouseTradingMode`, `bestPriceLimitHotkeysFollowClosingMode`) (read only) |
| `PUT` | `/api/ui/documents/{externalId}/link-number`, `.../ticker` | Set a panel's link group / re-point a panel to another market |
| `GET/PUT` | `/api/ui/documents/{externalId}/chart`, `PUT .../timeframe`, `GET .../chart/tradingview-objects` | One open chart: its timeframe, auto levels and switches; its TradingView drawings and indicators (read only) |
| `POST` | `/api/ui/quick-layouts`, `/api/ui/combo-charts` | Open a quick layout (a tab with a grid of empty order books, rows 1–4 × columns 1–20, optionally a linked chart per book) or a combo chart (one window with 4 charts of one coin), as their buttons do; `GET /api/ui/state` marks a combo chart window `isComboChart: true` |
| `GET` | `/api/connections/{id}/replay/availability?Ticker=X` | Order book replay: is the market recorded, and which hours / periods (optional `From` / `To`) |
| `POST/GET` | `/api/ui/documents/{externalId}/replay`, `.../replay/control`, `.../replay/stop` | Order book replay on an open book: start a recorded period, read the player bar's state, play / pause / speed / seek, close it |
| `GET/POST` | `/api/workspace-layouts`, `POST .../{layoutId}/apply`, `DELETE .../{layoutId}` | Settings → General «Layouts»: list, save the current workspace by name (`409` on an existing name without `overwrite: true`), apply (replaces the open windows), delete |
| `POST/PUT` | `/api/ui/windows/{windowId}/tabs`, `/api/ui/tabs/{tabId}/documents`, `PUT /api/ui/tabs/{tabId}`, `/api/ui/tabs/{tabId}/duplicate` | Add an empty tab, add an order book / chart / book with chart to a tab, rename / colour / move a tab, duplicate a tab |
| `PUT/POST` | `/api/ui/windows/{windowId}/placement`, `/api/ui/windows/{windowId}/duplicate`, `/api/ui/documents/{externalId}/dock` | Move / resize / minimize / maximize / pin a workspace window, duplicate it; float, dock or move a book or chart |
| `POST/GET` | `/api/ui/settings-window`, `/api/app/whats-new`, `/api/app/whats-new/open`, `GET /api/app/update` | Open Settings on a page; the «What's new» catalogue and its window; the update status |
| `POST` | `/api/connections/{id}/connect`, `.../disconnect`, `.../cancel`, `/api/connections/connect-all-read-only` | Connect, disconnect, stop connecting a connection; a view-only connection to every exchange market |
| `GET/PUT` | `/api/connections/{id}/settings`, `GET /api/connections/{id}/proxy-latency` | A connection card's non-secret settings (name, colour, order, auto-connect, depth type, proxy); the latency through each proxy |
| `GET/POST/PUT/DELETE` | `/api/proxies`, `/api/proxies/{proxyId}` | Settings → Proxy: list, add, change, delete user proxies (never a login or a password) |
| `GET/PUT/DELETE` | `/api/settings/window-bar`, `/api/settings/background`, `/api/settings/background/image`, `/api/settings/title-bar` | The window bar, the background picture's transparency / removal, the title-bar toggles |
| `POST` | `/api/ui/aggregated-order-books` | Open an aggregated order book in a tab (optionally on a coin, with its merged connections in order) |
| `PUT` | `/api/ui/aggregated-order-books/{externalId}/sources` | Set an aggregated order book's merged connections (set and order) and its main connection |
| `POST` | `/api/change-ticker` | Switch ticker in MetaScalp UI |
| `POST` | `/api/combo` | Open combo layout (a `ticker` / `tickers` element of a ticker bundle — Settings → Combo window, MC-1191 — opens the books of every ticker of the bundle plus its instruments; `activate: false` opens it in the background; `connections: [ids]` opens exactly these books, in this order; `exchanges: [names]` opens every active connection of those exchanges where the ticker trades, `market` narrows them to one market, an item `{exchange, market}` gives one exchange its own market; `legs: [{exchange, market, ticker}]` opens an arbitrage pair, one book per leg in this order, and a leg that cannot open answers its `reason`) |
| `POST` | `/api/close-last-tab` | Close the main window's last tab (test surface; refuses to close the only tab) |

### WebSocket Messages

**Connection-level** — subscribe by `connectionId`:

| Subscribe | Updates received |
|-----------|-----------------|
| `subscribe` | `order_update`, `position_update`, `balance_update`, `finres_update` |

**Market data** — subscribe by `connectionId` + `ticker`:

| Subscribe | Updates received |
|-----------|-----------------|
| `trade_subscribe` | `trade_update` (aggregated ticks carry `highPrice`/`lowPrice`) |
| `orderbook_subscribe` | `orderbook_snapshot`, `orderbook_update` |
| `mark_price_subscribe` | `mark_price_update` (futures only) |
| `index_price_subscribe` | `index_price_update` (futures only) |
| `funding_subscribe` | `funding_update` (perpetual futures only) |
| `candle_subscribe` (plus `timeFrame`) | `candle_update` — the forming candle |
| `ticker_stats_subscribe` | `ticker_stats_update` — 24h change % and volume |
| `annotation_subscribe` | one-shot `annotations_snapshot` of the current chart annotations |

**App-wide** — no `connectionId` required:

| Subscribe | Updates received |
|-----------|-----------------|
| `notification_subscribe` | `notification_update` (including custom rows injected via `POST /api/notifications`) |
| `signal_level_subscribe` | `signal_levels_snapshot` (on every subscribe; optional `connectionId` / `ticker` filter), then `signal_level_placed/updated/triggered/removed/...` |
| `user_level_subscribe` | `user_levels_snapshot` (on every subscribe; optional `connectionId` / `ticker` filter), then `user_level_placed/updated/removed/...` |
| `density_tasks_subscribe` | `density_tasks_snapshot` `{count, tasks}`, then `density_tasks_update` — the whole task list after each change (coalesced ~250 ms) |
| `ui_subscribe` | `ui_snapshot`, then `ui_update` on UI changes |
| `density_map_subscribe` | `density_map_snapshot`, then `density_map_update` — MetaBroker order-book walls, one notification per wall |
| `large_trades_subscribe` | `large_trades_update` — MetaBroker aggregated large trade prints (append-only, no snapshot) |
| `liquidations_subscribe` | `liquidations_snapshot`, `liquidations_update`, `liquidations_metadata` — MetaBroker cross-exchange liquidations (no MetaBroker login needed) |

> **SDK coverage note.** The js / python / dotnet convenience wrappers currently cover the core surface (connections, orders, positions, balances, market data) plus the MetaBroker analytics streams (density map, large trades, liquidations). The newer families (levels, annotations, notifications, UI) are available through the same clients as plain REST calls / raw WS messages until dedicated wrappers ship. Level WS subscriptions already have wrappers: `subscribeSignalLevels` / `subscribeUserLevels` (js), `subscribe_signal_levels` / `subscribe_user_levels` (python), `SubscribeSignalLevels` / `SubscribeUserLevels` (dotnet), each with an optional `connectionId` / `ticker` snapshot filter. Density eat tasks (MC-1261) have full wrappers: `getDensityTasks` / `createDensityTask` / … / `subscribeDensityTasks` (js), `get_density_tasks` / `create_density_task` / … / `subscribe_density_tasks` (python), `GetDensityTasksAsync` / `CreateDensityTaskAsync` / … / `SubscribeDensityTasks` (dotnet).

> **Mass-subscribe optimization.** `orderbook_subscribe` accepts an optional `fetchSnapshot` field (default `true`). Pass `false` to skip the exchange REST snapshot fetch when subscribing — useful when subscribing to 100+ tickers at once without hitting exchange REST rate limits. Seed state separately via `GET /api/connections/{id}/orderbook-snapshot` when you need it. A later subscriber that wants a snapshot triggers a lazy fetch that fans out to all listeners.

## Connection Details

- **Host:** `127.0.0.1` (localhost only)
- **Port range:** `17845`–`17855` (first available, shared by HTTP and WebSocket)
- Both REST and WebSocket run on the same port — no separate socket port
- All SDKs include auto-discovery that scans the port range

## License

MIT
