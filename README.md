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
| `GET` | `/api/connections` | List active exchange connections |
| `GET` | `/api/connections/{id}` | Get single connection details |
| `GET` | `/api/connections/{id}/tickers` | List available tickers (`?Refresh=true` re-fetches from the exchange) |
| `GET` | `/api/connections/{id}/orders?Ticker=X` | Get open orders (without `Ticker`: every open order of the account, as the Orders window reads them) |
| `GET` | `/api/trades` | Trades history of the Trades window (filters `connectionIds`, `ticker`, `direction`, `closeDateFrom`, `closeDateTo`, `page`, `pageSize` 1-100) with `totalProfit` / `totalCommission` of the whole filter; no exchange request |
| `GET` | `/api/trades/{tradeId}/orders` | The orders (fills) the Trades window shows under one trade |
| `POST` | `/api/connections/{id}/positions/close` | Closes the position as the order book's button does. |
| `POST` | `/api/connections/{id}/positions/close-or-cancel` | Closes the position, or cancels limit and stop orders when there is none. |
| `POST` | `/api/connections/{id}/positions/reverse` | Reverses the position (close, then the same size the other way). |
| `POST` | `/api/connections/{id}/positions/break-even` | Stop-loss at the entry price. |
| `POST` | `/api/connections/{id}/positions/sync` | Re-reads the position from the exchange. Places no order. |
| `POST` | `/api/connections/{id}/positions/reset` | Spot: removes the terminal's position record. |
| `POST` | `/api/connections/{id}/smart-leverage` | Computes and sets the smart leverage. |
| `PUT` | `/api/connections/{id}/positions/sl-tp` | Places or replaces the SL / TP with the position size. |
| `POST` | `/api/positions/close-all` | Closes every position (of one connection, or all); optionally cancels orders first. |
| `POST` | `/api/connections/{id}/orders/move` | Moves an order to a new price, same size and type. |
| `POST` | `/api/connections/{id}/orders/cancel-filtered` | Cancels the orders matching the filters. |
| `POST` | `/api/orders/cancel-filtered` | The same filters across every trading connection. |
| `POST` | `/api/orders/cancel-all` | Cancels every open order (of one connection, or all). |
| `POST` | `/api/connections/{id}/orders/sized` | An order sized as the book sizes it. |
| `POST` | `/api/connections/{id}/orders/ladder` | The multi-order ladder from one price. |
| `POST` | `/api/connections/{id}/app-orders/cancel` | Cancels a stop or SL / TP the terminal holds. |
| `PUT` | `/api/ui/documents/{externalId}/trading-linkage` | Turns a book's trading linkage on or off. |
| `PUT` | `/api/connections/{id}/leverage` | Changes the leverage. |
| `PUT` | `/api/connections/{id}/risk-limit` | Changes the risk limit. |
| `POST` | `/api/connections/{id}/wallets/transfer` | Moves a coin between two wallets of one account. Real funds. |
| `POST` | `/api/finres/reset` | Resets one connection's Finres. |
| `POST` | `/api/finres/hide-coin` | Hides or shows a coin in Finres. |
| `GET` | `/api/connections/{id}/app-orders` | Stops and SL / TP the terminal holds. |
| `GET` | `/api/ui/documents/{externalId}/trading-linkage` | A book's trading linkage. |
| `GET` | `/api/connections/{id}/leverage` | Current leverage, range, max position, risk limit. |
| `GET` | `/api/connections/{id}/leverage-tiers` | The leverage tier table. |
| `GET` | `/api/connections/{id}/smart-leverage` | The computed smart leverage. |
| `GET` | `/api/connections/{id}/wallets` | Wallets and balances of an account. |
| `DELETE` | `/api/trades/{tradeId}` | Deletes one trade from the local history. |
| `DELETE` | `/api/trades` | Deletes the whole local trade history. |
| `GET` | `/api/finres` | PnL snapshot of the Finres window: result, fee, funds, available, blocked per connection and coin (`known: false` with a reason when nothing is held); no exchange request |
| `GET` | `/api/connections/{id}/positions` | Get open positions |
| `GET` | `/api/connections/{id}/balance` | Get account balances |
| `GET` | `/api/connections/{id}/orderbook-snapshot?Ticker=X` | One-shot fresh order book snapshot from the exchange REST endpoint |
| `GET` | `/api/connections/{id}/open-interest?Ticker=X` | Current open interest in base coin (derivative venues with open interest; `501` with a reason elsewhere) |
| `GET` | `/api/connections/{id}/open-interest/history?Ticker=X&TimeFrame=M5` | Open-interest history (base coin; `historyAvailable=false` on seconds/M1/M3) |
| `GET` | `/api/connections/{id}/open-interest/candles?Ticker=X&TimeFrame=S5` | Open interest by the second: open / high / low / close candles of 1–30 s for the last day, from MetaScalp's cluster service (optional `From` / `To`; `candlesAvailable=false` with a reason when the service has none) |
| `GET` | `/api/connections/{id}/cluster-snapshot?Ticker=X&TimeFrame=M5` | Cluster (volume profile) snapshot; `Columns=1..100` fills more history than the default 10 columns |
| `GET` | `/api/connections/{id}/leverage-limits?Ticker=X` | Max leverage / max position, live from the venue's risk-limit tiers |
| `GET` | `/api/link-groups/{groupId}/orderbook-snapshots` | Order books of every panel currently in a link group |
| `POST` | `/api/connections/{id}/orders` | Place an order |
| `POST` | `/api/connections/{id}/orders/cancel` | Cancel an order |
| `POST` | `/api/connections/{id}/orders/cancel-all` | Cancel all orders for a ticker |
| `GET/POST/PUT/DELETE` | `/api/connections/{id}/signal-levels[/{slId}]` | Full signal-level CRUD (+ `DELETE /api/signal-levels/triggered`) |
| `GET/POST/PUT/DELETE` | `/api/connections/{id}/user-levels[/{ulId}]` | Full user (plain) level CRUD |
| `GET/PUT/POST/DELETE` | `/api/connections/{id}/annotations[/{type}[/{index}]]` | Chart annotations: read all three lists, replace a list, append one, delete by index, clear all |
| `GET/PUT` | `/api/connections/{id}/orderbook-settings?Ticker=X` | Read / partially update order book settings (incl. the iceberg rows, widths and digit grouping (MC-1259); `ZoomStepMode`: `Linear` / `Logarithmic`; `ExecutedOrdersDisplayMode`: `Disabled` / `AllTrades` / `RemainingTrades` — the tape's executed-order overlay, with `ShowExecutedOrders` kept as its legacy bool; `TicksDisplayMode` — `Standard` / `Smooth` / `Animated` (the standard tape glides smoothly to its new place on each new trade); `AutoCenterThreshold` — auto-centering 0–10, `Autoscroll` kept as its legacy on/off view; `LargeAmount3` / `LargeAmount4` with their `Usd` and alert twins — large volume levels 3 and 4; `ShowSlTpPnl` — expected PnL under the SL / TP labels; `SignalLevelTriggerSource`: `TradePrice` / `BestBidAsk`; `InfoPanel` — the info panel's buttons and metrics, their order; display fields such as `ClusterBarFillMode`, `TicksDisplayMode`, `ShowLiquidationPrice`, `MaxDigitsInPriceScale`) |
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
| `GET/PUT` | `/api/chart-settings` | Settings → Chart: read / partially update every row — the open-interest pane (`openInterestDisplayMode`: `None` / `Histogram` / `Chart`), timeframes, volume, levels, trades and orders on charts, cluster charts (`clusterChartsEnabled`), magnet, automatic levels |
| `GET/PUT` | `/api/settings/general`, `/api/settings/combo`, `/api/settings/recording`, `/api/settings/sounds` | Settings → General («Общие», incl. the warning before closing with active orders or positions; the volume bar edges `amountBarFillEdge` / `clusterBarFillEdge` and the volume number edges `amountTextEdge` / `clusterTextEdge`, `Left` / `Right`), Combo, Recording, Sound notifications: read / partially update every row as the page saves it; `allowShortOnSpotMarket`, the recording folder and the microphone are read only |
| `GET` | `/api/settings/hotkeys` | Every hotkey action of the common, order book and chart pages with its key or `bound: false`, plus the page's `settings` (`mouseTradingMode`, `bestPriceLimitHotkeysFollowClosingMode`) (read only) |
| `PUT` | `/api/ui/documents/{externalId}/link-number`, `.../ticker` | Set a panel's link group / re-point a panel to another market |
| `POST` | `/api/ui/quick-layouts`, `/api/ui/combo-charts` | Open a quick layout (a tab with a grid of empty order books, rows 1–4 × columns 1–20, optionally a linked chart per book) or a combo chart (one window with 4 charts of one coin), as their buttons do; `GET /api/ui/state` marks a combo chart window `isComboChart: true` |
| `GET` | `/api/connections/{id}/replay/availability?Ticker=X` | Order book replay: is the market recorded, and which hours / periods (optional `From` / `To`) |
| `POST/GET` | `/api/ui/documents/{externalId}/replay`, `.../replay/control`, `.../replay/stop` | Order book replay on an open book: start a recorded period, read the player bar's state, play / pause / speed / seek, close it |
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
| `annotation_subscribe` | one-shot `annotations_snapshot` of the current chart annotations |

**App-wide** — no `connectionId` required:

| Subscribe | Updates received |
|-----------|-----------------|
| `notification_subscribe` | `notification_update` (including custom rows injected via `POST /api/notifications`) |
| `signal_level_subscribe` | `signal_levels_snapshot` (on every subscribe; optional `connectionId` / `ticker` filter), then `signal_level_placed/updated/triggered/removed/...` |
| `user_level_subscribe` | `user_levels_snapshot` (on every subscribe; optional `connectionId` / `ticker` filter), then `user_level_placed/updated/removed/...` |
| `ui_subscribe` | `ui_snapshot`, then `ui_update` on UI changes |
| `density_map_subscribe` | `density_map_snapshot`, then `density_map_update` — MetaBroker order-book walls, one notification per wall |
| `large_trades_subscribe` | `large_trades_update` — MetaBroker aggregated large trade prints (append-only, no snapshot) |
| `liquidations_subscribe` | `liquidations_snapshot`, `liquidations_update`, `liquidations_metadata` — MetaBroker cross-exchange liquidations (no MetaBroker login needed) |

> **SDK coverage note.** The js / python / dotnet convenience wrappers currently cover the core surface (connections, orders, positions, balances, market data) plus the MetaBroker analytics streams (density map, large trades, liquidations). The newer families (levels, annotations, notifications, UI) are available through the same clients as plain REST calls / raw WS messages until dedicated wrappers ship. Level WS subscriptions already have wrappers: `subscribeSignalLevels` / `subscribeUserLevels` (js), `subscribe_signal_levels` / `subscribe_user_levels` (python), `SubscribeSignalLevels` / `SubscribeUserLevels` (dotnet), each with an optional `connectionId` / `ticker` snapshot filter.

> **Mass-subscribe optimization.** `orderbook_subscribe` accepts an optional `fetchSnapshot` field (default `true`). Pass `false` to skip the exchange REST snapshot fetch when subscribing — useful when subscribing to 100+ tickers at once without hitting exchange REST rate limits. Seed state separately via `GET /api/connections/{id}/orderbook-snapshot` when you need it. A later subscriber that wants a snapshot triggers a lazy fetch that fans out to all listeners.

## Connection Details

- **Host:** `127.0.0.1` (localhost only)
- **Port range:** `17845`–`17855` (first available, shared by HTTP and WebSocket)
- Both REST and WebSocket run on the same port — no separate socket port
- All SDKs include auto-discovery that scans the port range

## License

MIT
