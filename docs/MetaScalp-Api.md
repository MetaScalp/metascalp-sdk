# MetaScalp API

Connect your scripts and bots to MetaScalp to interact with exchange connections. Use **HTTP REST** to query data and execute trades, or **WebSocket** to receive real-time order, position, balance, trade, and order book updates.

- **Host:** `127.0.0.1` (localhost only)
- **Port range:** `17845`–`17855` (first available port is used, shared by HTTP and WebSocket)
- **Content-Type:** `application/json`
- **CORS:** All HTTP responses include `Access-Control-Allow-Origin: *`. OPTIONS preflight is supported on all routes.

## Overview

### HTTP REST endpoints

Use HTTP to discover connections, query data, and execute trades:

| Endpoint | Purpose |
|---|---|
| `GET /ping` | Find the running MetaScalp instance and check its version |
| `POST /api/change-ticker` | Switch the active ticker in the MetaScalp UI |
| `POST /api/combo` | Open a combo layout for a ticker (`Activate: false` opens it in the background; `Connections` or `Exchanges` (+ `Market`) picks the books and their order; `Legs` opens an arbitrage pair, one book per leg) |
| `POST /api/close-last-tab` | Close the main window's last tab (test surface; refuses to close the only tab) |
| `POST /api/ui/tabs/{tabId}/close` | Close ONE tab by id (ids from `GET /api/ui/state`; refuses a window's only tab) |
| `POST /api/ui/tabs/{tabId}/activate` | Switch to ONE tab by id |
| `GET /api/connections` | List all active exchange connections |
| `GET /api/connections/{id}/...` | Query tickers, orders, positions, balances for a connection |
| `POST /api/connections/{id}/orders` | Place an order on a connection |
| `POST /api/connections/{id}/orders/cancel` | Cancel a single order |
| `POST /api/connections/{id}/orders/cancel-all` | Cancel all orders for a ticker |
| `GET /api/connections/{id}/orderbook-snapshot?Ticker=` | One-shot fresh order book snapshot from the exchange REST endpoint |
| `GET /api/link-groups/{groupId}/orderbook-snapshots` | Read-only order books of every panel currently in link group N (live membership; per-entry `reason` on partial failure) |
| `GET /api/connections/{id}/open-interest` | Current open interest in base coin (derivative venues with open interest; `501` + reason elsewhere) |
| `GET /api/connections/{id}/open-interest/history` | Open-interest history per timeframe (base coin; `historyAvailable=false` on seconds/M1/M3) |
| `GET /api/connections/{id}/open-interest/candles` | Open interest by the second: open / high / low / close candles of 1–30 s for the last day, from MetaScalp's cluster service (`candlesAvailable=false` with a reason when the service has none) |
| `GET /api/connections/{id}/cluster-snapshot` | Get cluster (volume profile) snapshot data |
| `GET /api/connections/{id}/candles?Ticker=&TimeFrame=` | Price candles (OHLCV) of any ticker and timeframe, the history the chart loads (`From` / `To` / `Limit` optional) |
| `GET /api/connections/{id}/ticker-stats?Ticker=` | 24h price change % and volume in USDT, as the watchlist shows them |
| `GET /api/connections/{id}/mark-price?Ticker=` | Mark price, index price, funding rate and funding time now |
| `GET /api/connections/{id}/leverage-limits?Ticker=` | Max leverage and max position size, live from the venue's own risk-limit tiers |
| `GET /api/connections/{id}/signal-levels?Ticker=` | List signal levels for a ticker |
| `POST /api/connections/{id}/signal-levels` | Place a signal level |
| `DELETE /api/connections/{id}/signal-levels/{slId}` | Remove a single signal level |
| `DELETE /api/connections/{id}/signal-levels?Ticker=` | Remove all signal levels for a ticker |
| `DELETE /api/signal-levels/triggered` | Remove all triggered signal levels |
| `PUT /api/connections/{id}/signal-levels/{slId}` | Modify an existing signal level in place (partial) |
| `GET /api/connections/{id}/user-levels?Ticker=` | List user (plain) levels for a ticker |
| `POST /api/connections/{id}/user-levels` | Place a user level |
| `PUT /api/connections/{id}/user-levels/{ulId}` | Modify an existing user level in place (partial) |
| `DELETE /api/connections/{id}/user-levels/{ulId}` | Remove a single user level |
| `DELETE /api/connections/{id}/user-levels?Ticker=` | Remove all user levels for a ticker |
| `GET /api/connections/{id}/annotations?Ticker=` | Read all four chart-annotation lists for a ticker |
| `PUT /api/connections/{id}/annotations/{type}?Ticker=` | Replace the whole annotation list for one type |
| `POST /api/connections/{id}/annotations/{type}?Ticker=` | Append one annotation of a type |
| `DELETE /api/connections/{id}/annotations/{type}/{index}?Ticker=` | Remove one annotation by zero-based index |
| `DELETE /api/connections/{id}/annotations?Ticker=` | Clear all four annotation lists for a ticker |
| `POST /api/notifications` | Inject a custom row into the notification feed |
| `GET /api/ui/state` | Full read-only inventory of the open UI (windows, tabs, documents) |
| `GET /api/ui/windows/{windowId}` | The same inventory object for one window |
| `POST /api/ui/windows` | Open a terminal window of a given type at an explicit place/size/monitor |
| `POST /api/ui/windows/{windowId}/close` | Close one terminal window through the app's own close path |
| `POST /api/ui/windows/{windowId}/activate` | Bring one terminal window to the front |
| `PUT /api/ui/documents/{externalId}/link-number` | Set one panel's link (binding-group) number |
| `PUT /api/ui/documents/{externalId}/ticker` | Re-point one addressed panel (any book or chart, linked, unlinked or empty) to a different market, as a manual pick does |
| `PUT /api/ui/documents/{externalId}/timeframe` | Change one open chart's timeframe |
| `GET /api/ui/documents/{externalId}/chart` | One open chart: engine, timeframe, auto levels (and the levels drawn), switches |
| `PUT /api/ui/documents/{externalId}/chart` | Switch one open chart's auto levels, trades, orders, levels, side toolbar, open interest on or off (partial) |
| `GET /api/ui/documents/{externalId}/chart/tradingview-objects` | The drawings and indicators of TradingView's own tools on one chart (read only) |
| `POST /api/ui/quick-layouts` | Open a quick layout: a tab with a grid of empty order books (rows 1–4, columns 1–20), optionally a linked chart per book, as the «+» menu does |
| `POST /api/ui/combo-charts` | Open a combo chart: one window with 4 charts of one coin, as the order book's «Open combo chart» does |
| `GET /api/connections/{id}/replay/availability?Ticker=` | Is the market recorded by the order book replay, and which hours / periods |
| `POST /api/ui/documents/{externalId}/replay` | Start a replay of a recorded period on an open order book |
| `GET /api/ui/documents/{externalId}/replay` | The replay's state, time, speed and period, as its player bar shows them |
| `POST /api/ui/documents/{externalId}/replay/control` | Play / pause, speed, seek |
| `POST /api/ui/documents/{externalId}/replay/stop` | Close the replay: the book is live again |
| `GET /api/workspace-layouts` | List the saved workspace layouts (Settings → General «Layouts») |
| `POST /api/workspace-layouts` | Save the current workspace as a named layout (`409` on an existing name without `overwrite: true`) |
| `POST /api/workspace-layouts/{layoutId}/apply` | Apply a saved layout: the open windows are replaced by the layout's |
| `DELETE /api/workspace-layouts/{layoutId}` | Delete a saved layout |
| `POST /api/ui/windows/{windowId}/tabs` | Add an empty tab to a workspace window, as its «+» menu does |
| `POST /api/ui/tabs/{tabId}/documents` | Add an order book, a chart, a TradingView chart or a book with a chart to a tab |
| `PUT /api/ui/tabs/{tabId}` | Rename, colour or move a tab |
| `POST /api/ui/tabs/{tabId}/duplicate` | Duplicate a tab |
| `PUT /api/ui/windows/{windowId}/placement` | Move, resize, minimize / maximize or pin a workspace window |
| `POST /api/ui/windows/{windowId}/duplicate` | Duplicate a workspace window |
| `POST /api/ui/documents/{externalId}/dock` | Float a book or chart out of its tab, dock it back, or move it into another tab |
| `POST /api/ui/settings-window` | Open Settings on a page |
| `GET /api/app/whats-new`, `POST /api/app/whats-new/open` | The «What's new» catalogue; open its window |
| `POST /api/connections/{id}/connect`, `.../disconnect`, `.../cancel` | Connect, disconnect, or stop connecting a connection, as its card's button does |
| `POST /api/connections/connect-all-read-only` | Create a view-only connection to every exchange market (optional `excludedMarketIds`) |
| `GET/PUT /api/connections/{id}/settings` | A connection card's non-secret settings: name, colour, order, auto-connect, depth type, proxy |
| `GET /api/connections/{id}/proxy-latency` | Latency to the venue without a proxy and through each proxy |
| `GET/POST /api/proxies`, `PUT/DELETE /api/proxies/{proxyId}` | Settings → Proxy: list, add, change, delete user proxies (never a login or a password) |
| `GET/PUT /api/settings/window-bar` | Settings → Display «Window bar»: the top menu, the «+» menu, the title-bar icons |
| `GET/PUT /api/settings/background`, `DELETE /api/settings/background/image` | The workspace background picture: transparency, remove the picture |
| `GET/PUT /api/settings/title-bar` | Window activation sync, the clock's time zone, the New Year snow |
| `GET /api/app/update` | The update status (installed / offered version, status, download progress) |
| `POST /api/ui/aggregated-order-books` | Open an aggregated order book in a workspace tab (optionally on a coin, with its merged connections in order) |
| `PUT /api/ui/aggregated-order-books/{externalId}/sources` | Set an open aggregated order book's merged connections (set and order) and its main connection |
| `GET /api/connections/{id}/orderbook-settings?Ticker=` | Get order book settings for a ticker |
| `PUT /api/connections/{id}/orderbook-settings?Ticker=` | Update order book settings (partial) |
| `GET /api/connections/{id}/chart-settings?Ticker=` | Chart settings of one instrument, every key as in effect |
| `PUT /api/connections/{id}/chart-settings?Ticker=` | Change chart settings of one instrument, its connection or everywhere (partial) |
| `GET /api/screener/templates` | List saved screener templates (the synthetic Default, id `-1`, is always first) |
| `GET /api/screener/templates/{templateId}` | Read one template's resolved configuration |
| `POST /api/screener/templates` | Create a template (name + optional settings blob) |
| `PUT /api/screener/templates/{templateId}` | Update a template (partial) |
| `DELETE /api/screener/templates/{templateId}` | Delete a template |
| `GET /api/screener/templates/{templateId}/data` | One headless snapshot of a template's full row set — no screener window is opened |
| `GET /api/screener/data?templateIds=` | The joined rows of several checked templates (one screener window), each with `templateNames` |
| `GET /api/arbitrage-screener/data` | The Arbitrage screener's pairs as its window shows them (per-request filters) |
| `GET /api/arbitrage-screener/settings` | The Arbitrage screener window's saved settings + filter names |
| `GET /api/twap-screener/data` | The TWAP screener's lines as its window shows them (per-request filters) |
| `GET /api/twap-screener/settings` | The TWAP screener window's saved settings + filter names |
| `GET /api/appearance` | Settings → Display: the active theme, every theme (`isBuiltIn`, `isActive`) and the nine display options |
| `GET /api/appearance/font-families` | Font families the `font` display option accepts |
| `PUT /api/appearance/general` | Change display options (partial; applied at once) |
| `PUT /api/appearance/active-theme` | Switch the active theme (applied at once, kept after a restart) |
| `POST /api/appearance/themes` | Create an editable copy of a theme (default: the active one) |
| `PUT /api/appearance/themes/{themeId}` | Rename an own theme |
| `DELETE /api/appearance/themes/{themeId}` | Delete an own theme (the active one hands over to its neighbour) |
| `GET/PUT /api/appearance/themes/{themeId}/colors` | Read / write every colour row of the four Display colour sections |
| `GET/PUT /api/appearance/themes/{themeId}/text-styles` | Read / write every «Шрифты» row (size, bold, italic, colour) |
| `GET /api/chart-settings` | Settings → Chart: every row of the page and its allowed values — the open-interest pane (`openInterestDisplayMode`), timeframes, volume, levels, trades and orders on charts, magnet, automatic levels |
| `PUT /api/chart-settings` | Change Settings → Chart rows (partial; returns the rows after the change plus `changed`) |
| `GET /api/settings/general` | Settings → General («Общие»): every row and its allowed values, `allowShortOnSpotMarket` read only |
| `PUT /api/settings/general` | Change General rows (partial; applied at once as on the page; returns the rows plus `changed`) |
| `GET /api/settings/combo` | Settings → General → Combo: every row and the exchange list |
| `PUT /api/settings/combo` | Change Combo rows (partial; the next combo window uses them) |
| `GET /api/settings/recording` | Settings → General → Recording: every row (folder and microphone read only) |
| `PUT /api/settings/recording` | Change frames per second, quality, the instant-replay buffer |
| `GET /api/settings/sounds` | Settings → Sound notifications: per event repeat, duration, sound; the built-in sounds |
| `PUT /api/settings/sounds` | Change sound notifications per event (built-in sounds only) |
| `GET /api/settings/hotkeys` | Every hotkey action of the three hotkey pages with its key or unbound (read only) |
| `GET /api/trades` | Trades history of the Trades window with its filters, paging and the totals of the whole filter (no exchange request) |
| `GET /api/trades/{tradeId}/orders` | The orders (fills) of one trade, as the Trades window shows them |
| `GET /api/finres` | PnL snapshot of the Finres window per connection and coin (no exchange request) |
| `GET /api/density-tasks` | Density eat tasks of the «Density tasks» window (optional `connectionId` / `ticker`) |
| `POST /api/connections/{id}/density-tasks` | Create a density eat task as the order-book dialog does (**real money**: it places an order by itself) |
| `POST /api/density-tasks/{taskId}/pause`, `.../resume` | Pause a Waiting task / resume a Paused one (re-armed with a fresh baseline) |
| `DELETE /api/density-tasks/{taskId}`, `DELETE /api/density-tasks[?inactiveOnly=true]` | Delete one task / all tasks (or only the Fired, Cancelled and Failed ones) |
| `GET/POST /api/density-task-templates`, `PUT/DELETE .../{templateId}` | Density task templates («Default», id `-1`, read only; the hotkey is read only) |

### WebSocket streaming

Connect via WebSocket to receive **real-time updates** for your exchange connections.

- Connect to `ws://127.0.0.1:{port}/` (same port as HTTP — scan ports `17845`–`17855`)
- **Connection-level subscriptions:** Send a `subscribe` message with a connection ID to receive order, position, balance, and finres updates
- **Market data subscriptions:** Send `trade_subscribe`, `orderbook_subscribe`, `mark_price_subscribe`, `index_price_subscribe`, `funding_subscribe`, `ticker_stats_subscribe`, or `candle_subscribe` (plus a `timeFrame`) with a connection ID + ticker to receive trade, order book, mark price, index price, funding, 24h value, or candle updates for a specific symbol
- **Notification subscriptions:** Send `notification_subscribe` to receive app-wide notification events (no connection ID required)
- **Signal level subscriptions:** Send `signal_level_subscribe` to receive signal level events (no connection ID required; optional `connectionId` / `ticker` narrow the initial snapshot)
- **User level subscriptions:** Send `user_level_subscribe` to receive user (plain) level lifecycle events (no connection ID required; optional `connectionId` / `ticker` narrow the initial snapshot)
- **Density task subscriptions:** Send `density_tasks_subscribe` to receive the whole density eat task list on subscribe and after each change (no connection ID required)
- **Chart annotation subscriptions:** Send `annotation_subscribe` with a connection ID + ticker to receive a one-shot `annotations_snapshot` of the current shapes
- **UI change subscriptions:** Send `ui_subscribe` to receive a `ui_snapshot` of the open UI followed by `ui_update` events (no connection ID required)
- **MetaBroker analytics subscriptions:** Send `density_map_subscribe`, `large_trades_subscribe`, or `liquidations_subscribe` to stream the MetaBroker density map / large trades / liquidations feeds — the same data the terminal's analytics windows show (no connection ID required; no MetaBroker login needed)
- You can subscribe to multiple connections and tickers simultaneously
- All subscriptions are automatically cleaned up when you disconnect

## Getting started

1. **Launch MetaScalp** — both the HTTP and WebSocket servers start automatically.
2. **Discover the HTTP port** — scan `17845`–`17855` with `GET /ping` to find the running instance.
3. **List connections** — call `GET /api/connections` to see available exchange connections.
4. **Execute operations** — use a connection ID for REST queries, trading, or WebSocket subscriptions.

### Typical REST client flow

```
GET /ping                                         → find MetaScalp
GET /api/connections                              → list active connections
GET /api/connections/{id}/tickers                 → get available tickers
GET /api/connections/{id}/balance                 → check balances
GET /api/connections/{id}/orders?Ticker=BTCUSDT   → view open orders
POST /api/connections/{id}/orders                 → place an order
POST /api/connections/{id}/orders/cancel          → cancel an order
POST /api/connections/{id}/orders/cancel-all      → cancel all orders for a ticker
GET  /api/connections/{id}/orderbook-snapshot?Ticker=BTCUSDT  → fresh order book snapshot (single REST call)
GET  /api/connections/{id}/cluster-snapshot        → get cluster snapshot data
GET  /api/connections/{id}/signal-levels?Ticker=   → list signal levels
POST /api/connections/{id}/signal-levels           → place a signal level
DELETE /api/connections/{id}/signal-levels/{slId}  → remove a signal level
PUT  /api/connections/{id}/signal-levels/{slId}    → modify a signal level in place
GET  /api/connections/{id}/user-levels?Ticker=     → list user levels
POST /api/connections/{id}/user-levels             → place a user level
GET  /api/connections/{id}/annotations?Ticker=     → read all chart annotations
PUT  /api/connections/{id}/annotations/lines?Ticker= → replace the trend-line list
POST /api/notifications                            → inject a custom notification
GET  /api/ui/state                                 → inventory of the open UI
PUT  /api/ui/documents/{externalId}/ticker         → re-point one panel
GET  /api/connections/{id}/orderbook-settings?Ticker= → get orderbook settings
PUT  /api/connections/{id}/orderbook-settings?Ticker= → update orderbook settings
GET  /api/connections/{id}/chart-settings?Ticker= → chart settings of one instrument
PUT  /api/connections/{id}/chart-settings?Ticker= → change chart settings of one instrument
```

### Typical WebSocket client flow

```
1. Connect
   ws = new WebSocket("ws://127.0.0.1:17845/")

2. Subscribe to a connection (orders, positions, balances, finres)
   → {"Type":"subscribe","Data":{"connectionId":1}}
   ← {"Type":"subscribed","Data":{"ConnectionId":1}}

3. Subscribe to market data for a specific ticker
   → {"Type":"trade_subscribe","Data":{"connectionId":1,"ticker":"BTCUSDT","zoomIndex":1}}
   ← {"Type":"trade_subscribed","Data":{"ConnectionId":1,"Ticker":"BTCUSDT","ZoomIndex":1}}
   → {"Type":"orderbook_subscribe","Data":{"connectionId":1,"ticker":"BTCUSDT","zoomIndex":0,"depthLevels":50,"depthPercent":0.5}}
   ← {"Type":"orderbook_subscribed","Data":{"ConnectionId":1,"Ticker":"BTCUSDT","ZoomIndex":0,"DepthLevels":50,"DepthPercent":0.5}}

4. Subscribe to notifications (app-wide, no connection ID needed)
   → {"Type":"notification_subscribe","Data":{}}
   ← {"Type":"notification_subscribed","Data":{}}
   ← {"Type":"notification_snapshot","Data":{"notifications":[...]}}

5. Subscribe to signal levels, user levels, annotations, UI events
   → {"Type":"signal_level_subscribe","Data":{}}
   ← {"Type":"signal_level_subscribed","Data":{}}
   ← {"Type":"signal_levels_snapshot","Data":{"signalLevels":[...]}}
   → {"Type":"user_level_subscribe","Data":{}}
   ← {"Type":"user_level_subscribed","Data":{}}
   ← {"Type":"user_levels_snapshot","Data":{"userLevels":[...]}}
   → {"Type":"annotation_subscribe","Data":{"connectionId":1,"ticker":"BTCUSDT"}}
   ← {"Type":"annotation_subscribed","Data":{"ConnectionId":1,"Ticker":"BTCUSDT"}}
   ← {"Type":"annotations_snapshot","Data":{"connectionId":1,"ticker":"BTCUSDT","lineAnnotations":[...],...}}
   → {"Type":"ui_subscribe","Data":{}}
   ← {"Type":"ui_subscribed","Data":{}}
   ← {"Type":"ui_snapshot","Data":{"windows":[...],"standaloneCharts":[...]}}

6. Receive real-time updates
   ← {"Type":"order_update","Data":{"connectionId":1,"orderId":123,...}}
   ← {"Type":"position_update","Data":{"connectionId":1,...}}
   ← {"Type":"balance_update","Data":{"connectionId":1,"balances":[...]}}
   ← {"Type":"finres_update","Data":{"connectionId":1,"finreses":[...]}}
   ← {"Type":"trade_update","Data":{"connectionId":1,"ticker":"BTCUSDT","trades":[...]}}
   ← {"Type":"orderbook_snapshot","Data":{"connectionId":1,"ticker":"BTCUSDT","asks":[...],"bids":[...],...}}
   ← {"Type":"orderbook_update","Data":{"connectionId":1,"ticker":"BTCUSDT","updates":[...]}}
   ← {"Type":"notification_update","Data":{"notifications":[...]}}
   ← {"Type":"signal_level_placed","Data":{"id":1,"connectionId":1,"ticker":"BTCUSDT","price":95000,...}}
   ← {"Type":"signal_level_triggered","Data":{"id":1,"triggerTime":"2026-04-13T..."}}
   ← {"Type":"ui_update","Data":{"kind":"tabAdded","windowId":3,"window":{...}}}

7. Unsubscribe when done
   → {"Type":"signal_level_unsubscribe","Data":{}}
   ← {"Type":"signal_level_unsubscribed","Data":{}}
   → {"Type":"notification_unsubscribe","Data":{}}
   ← {"Type":"notification_unsubscribed","Data":{}}
   → {"Type":"trade_unsubscribe","Data":{"connectionId":1,"ticker":"BTCUSDT"}}
   ← {"Type":"trade_unsubscribed","Data":{"ConnectionId":1,"Ticker":"BTCUSDT"}}
   → {"Type":"orderbook_unsubscribe","Data":{"connectionId":1,"ticker":"BTCUSDT"}}
   ← {"Type":"orderbook_unsubscribed","Data":{"ConnectionId":1,"Ticker":"BTCUSDT"}}
   → {"Type":"unsubscribe","Data":{"connectionId":1}}
   ← {"Type":"unsubscribed","Data":{"ConnectionId":1}}
```

> **Field-name casing.** The envelope keys `Type` / `Data` are PascalCase. **Inbound** `Data` field names are matched case-insensitively — `connectionId` and `ConnectionId` are both accepted. **Outbound**, the server emits two casings: real-time *update/snapshot* payloads use **camelCase** field names, while subscribe/unsubscribe *acknowledgement* echoes (`subscribed`, `trade_subscribed`, `orderbook_subscribed`, …) use **PascalCase** field names. The examples throughout this document show the exact casing the server emits.

---

## Endpoint Reference

> **Request/response casing.** Request body and query field names are matched **case-insensitively** — `ticker` and `Ticker` are both accepted. Responses are emitted with a fixed casing: envelope/wrapper keys (`status`, `error`, `connections`, `connectionId`, `count`, `tickers`, `orders`, …) are **camelCase**, while the objects inside the typed list fields (connection, ticker, order, position, balance, signal-level and user-level items) are **PascalCase**. The JSON examples below show the exact casing the server emits.

### Request body parsing — applies to every endpoint with a JSON body

| Condition | HTTP | Error message |
|---|---|---|
| Body is not valid JSON | `400` | `Malformed request body: not valid JSON.` |
| Unknown property in body | `400` | `Unknown field '{field}' in request body.` |

Two endpoint families answer with their own fixed wording instead of the shared text:
`POST /api/ui/windows/{windowId}/close` and `/activate` answer `Malformed request body.`, and the
screener-template routes answer `Request body is not valid JSON.`

#### ⚠️ Breaking change for clients that send extra fields

An unrecognised property used to be accepted and silently dropped. It is now a **`400`**, on *every*
body endpoint — **including `POST /api/connections/{id}/orders` and the cancel routes**. An SDK or
script that sends a field this reference does not list will stop working, and **no order will be
placed**. Send only the documented fields.

#### Read-modify-write is supported

The identity and server-owned fields a `GET` emits are **accepted and ignored** on the matching
`PUT`/`POST`, so a client can send back the object it just read:

| Object | Accepted-and-ignored on write |
|---|---|
| User level | `id`, `connectionId`, `ticker` |
| Signal level | `id`, `connectionId`, `ticker`, `isTriggered`, `triggerTime` |
| Screener template | `id` |
| Annotations (all three types) | `index` |

A value supplied in one of these fields never re-keys, moves or re-triggers anything — the route
parameters remain authoritative.

Two known objects are **not** round-trippable verbatim: a user level whose `date` is non-null (`GET`
emits ISO-8601, `PUT` takes raw epoch seconds — a deliberate, long-standing asymmetry), and the
order-book settings `PUT`, which takes the bare settings object rather than the
`{connectionId, ticker, settings}` envelope that `GET` returns.

### Discovery

#### Ping

```
GET http://127.0.0.1:{port}/ping
```

**Response `200 OK`:**
```json
{ "app": "MetaScalp", "version": "1.0.2860" }
```

---

### Ticker

#### Change Ticker

Switches the active ticker in MetaScalp. A named binding addresses that binding's linked panels; omit it and the call reaches no panel. Panels bound to **Active window** are **not** notified — the active window follows user actions inside the terminal only (MC-720).

```
POST http://127.0.0.1:{port}/api/change-ticker
Content-Type: application/json
```

**Request body**

The endpoint accepts two request formats. Include **either** `TickerPattern` **or** the `Exchange` + `Market` + `Ticker` fields.

**Option A — Ticker pattern**

| Field           | Type   | Required | Description                                                                 |
|-----------------|--------|----------|-----------------------------------------------------------------------------|
| `TickerPattern` | string | yes      | Pattern string (see [Ticker pattern format](#ticker-pattern-format) below). |
| `Binding`       | string | no       | Named binding (`"001"`–`"500"`). Omit or send empty string and no panel is notified. |

**Option B — Explicit fields**

| Field      | Type    | Required | Description                                       |
|------------|---------|----------|---------------------------------------------------|
| `Exchange` | integer | yes      | Exchange identifier (see [Exchange values](#exchange-values))   |
| `Market`   | integer | yes      | Market type identifier (see [MarketType values](#markettype-values)) |
| `Ticker`   | string  | yes      | Trading pair symbol, e.g. `"BTCUSDT"`             |
| `Binding`  | string  | no       | Named binding (`"001"`–`"500"`). Omit or send empty string and no panel is notified. |

**Bindings**

A **binding** is a named group of linked panels inside MetaScalp (e.g. a chart, order book, and trade feed that should all show the same ticker). Bindings are numbered `"001"` through `"500"` and are configured by the user inside the MetaScalp UI. When you send a binding name with a request, all panels assigned to that binding will switch to the new ticker.

| `Binding` value        | Active window notified | Named binding notified |
|------------------------|:----------------------:|:----------------------:|
| omitted / empty / null | no                     | —                      |
| `"001"` … `"500"`      | no                     | yes                    |

**Response**

**`200 OK`** — ticker changed successfully:
```json
{ "status": "ok" }
```

**`400 Bad Request`** — validation error:
```json
{ "error": "..." }
```

Possible error messages:

| Condition                          | Error message                                                         |
|------------------------------------|-----------------------------------------------------------------------|
| Missing fields                     | `Invalid request body. Provide 'tickerPattern' or 'exchange'+'market'+'ticker'.` |
| Invalid pattern format             | `Invalid ticker pattern: '{pattern}'`                                 |
| Binding name not found             | `Binding '{name}' not found. Available: {list}`                       |
| No connection for exchange + market | `No connection found for exchange {exchange} and market {market}`    |
| Ticker not available on connection | `Ticker '{ticker}' not found on connection {id}`                      |

**Examples**

Using ticker pattern:
```bash
curl -X POST http://127.0.0.1:17845/api/change-ticker \
  -H "Content-Type: application/json" \
  -d '{"TickerPattern": "BINANCE:BTCUSDT.p", "Binding": "001"}'
```

Using explicit fields:
```bash
curl -X POST http://127.0.0.1:17845/api/change-ticker \
  -H "Content-Type: application/json" \
  -d '{"Exchange": 2, "Market": 2, "Ticker": "BTCUSDT", "Binding": "001"}'
```

---

### Combo

#### Open Combo

Opens a combo layout for the specified ticker.

```
POST http://127.0.0.1:{port}/api/combo
Content-Type: application/json
```

**Request body**

Two **mutually exclusive** payload shapes are accepted — the shape decides the behaviour, there is no
request flag:

| Field     | Type     | Description |
|-----------|----------|-------------|
| `Ticker`  | string   | Opens **one** combo layout for a single ticker (unchanged behaviour). Not a pattern, e.g. `"BTCUSDT"`. Which books open: see *Which books open* below. |
| `Tickers` | string[] | Opens **one combo layout per ticker, in the order given**. |
| `Activate` | bool | Optional, default `true`. Whether the newly opened combo takes focus. Accepted on **both** shapes. |
| `Connections` | integer[] | Optional. Connection ids from `GET /api/connections`. Present: the combo opens with the books of exactly these connections, in this order (for `Tickers`: in every combo). Absent or `null`: behaviour unchanged. Validated all-or-nothing before anything opens. Accepted on **both** shapes. |
| `Exchanges` | (string \| object)[] | Optional. Each item is an exchange name as `GET /api/connections` returns it in `exchange` (case-insensitive), e.g. `"Binance"`, or an object `{"Exchange": "Binance", "Market": "futures"}` that gives this exchange its own market. Present: the terminal opens every active connection of these exchanges on which the ticker trades (in the item's market when it has one); the items in this order, inside one item the connection list order (for `Tickers`: every combo with the set of its own ticker). One exchange may be listed more than once with different markets, e.g. Binance futures and Binance spot. Not together with `Connections`. Absent or `null`: behaviour unchanged. Validated all-or-nothing before anything opens. Accepted on **both** shapes. |
| `Market` | string | Optional, only with `Exchanges`. Keeps only the connections of this market on every listed exchange that has no market of its own (an item's own `Market` wins). The value is a market type **name** ([MarketType values](#markettype-values)), case-insensitive, the same names as an item's `Market` — not the `Market` display name (e.g. `"USDT Futures"`) and not the `MarketType` number that `GET /api/connections` returns. `spot` / `Spot` = Spot and Stock; `futures` / `Futures` = every futures and perpetual type; or one exact type: UsdtFutures, CoinFutures, InverseFutures, UsdtPerpetual, UsdcPerpetual, Margin, Options, Stock, Alpha, Bond, Currency, Prediction. Absent or `null`: every connected market of the exchange. Inside an item, no `Market` or `"Market": null` means "use the request's `Market`"; so once the request's `Market` is set, an item cannot ask for every market of its exchange — leave the request's `Market` out and give each item its own. |

The `Tickers` form is a write validated **all-or-nothing**: the whole list is validated first, and if
*any* ticker resolves on no eligible connection, **nothing is opened** and the request returns `400`
naming the rejected tickers.

`Activate` decides whether the newly opened combo takes focus:

- `true` or omitted — the combo opens and becomes the active/focused layout (unchanged default). On the
  `Tickers` form exactly one window (the last in the list) comes to the front, as today.
- `false` — the combo opens **in the background**: whatever window/tab you were on stays active. On the
  `Tickers` form *no* element of the list steals focus.

**Which books open.** Without `Connections` or `Exchanges` the terminal decides: every active connection on which the
ticker resolves, in the connection list order, minus the venues unchecked in Settings → Combo window, or
the top-N venues by the screener metric when the venue mode there is TOP. With `Connections` the list IS
the set and the order: the first listed connection is the first book (and, with charts on, every chart
follows its book); the venue checkboxes and the TOP mode are not applied, every other combo setting (open
mode, charts, sizes, linking, the book cap) is. The book cap splits a long list into several windows named
`BTCUSDT 1/K` … `BTCUSDT K/K`; the order runs across them (window 1 holds the first listed connections).
A listed connection is accepted only if it is an active connection and the ticker resolves on it the
way the combo resolves it (separator-tolerant, KRW pair preferred on Upbit and Bithumb); whatever passes
the check is exactly what opens.

**Ticker bundles** (Settings → Combo window → «Ticker bundles», MC-1191). When the `Ticker` (or a `Tickers`
element) belongs to a bundle — it is a bundle instrument's symbol, base asset or base + quote, and all such
matches lie in one bundle — the combo opens the same set the UI opens from any instrument of that bundle: the
books above for *every* ticker of the bundle, plus each bundle instrument on every active connection of its
market (resolved exactly), one book per connection + instrument, each book on its own ticker. The venue
checkboxes and the TOP mode filter the bundle instruments too, and the book cap splits the merged set.
`{"Ticker": "LONGXIA"}` with the bundle Aster Futures `龙虾USDT` + Aster Spot `LONGXIAUSDT` opens both Aster
books and every other book of `龙虾USDT` and `LONGXIAUSDT`. The all-or-nothing check of `Tickers` counts a
ticker as eligible when it *or* any instrument of its bundle opens a book. With `Connections` / `Exchanges`
the bundle expands inside the listed connections only (no checkboxes, no TOP). `Legs` is unchanged: every leg
is an explicit instrument. A bundle instrument that is unavailable (venue not connected, symbol not listed) is
skipped without an error. No bundles: every form behaves exactly as before.

With `Exchanges` the terminal picks the connections: every active connection of each listed exchange
(every market of it that is connected: spot, futures, …) on which the ticker resolves the same way. The
exchanges keep the request order; inside one exchange the connections keep the connection list order, the
order the combo uses without a list. As with `Connections`, the venue checkboxes and the TOP mode are not
applied and every other combo setting (the book cap and its split included) is. On the `Tickers` form every
combo gets the set of its own ticker, so two combos of one request can differ. `Market` narrows each listed
exchange to that market: `{"Ticker": "BTCUSDT", "Exchanges": ["Binance", "Gate"], "Market": "futures"}` opens
Binance USDT Futures and Gate Futures only. An object item sets the market of that exchange alone:
`{"Ticker": "BTCUSDT", "Exchanges": [{"Exchange": "Binance", "Market": "futures"}, {"Exchange": "Bybit", "Market": "spot"}, "MEXC"]}`
opens Binance futures, then Bybit spot, then every MEXC market.

**Response**

**`200 OK`:**
```json
{ "status": "ok" }
```

**`400 Bad Request`:**

| Condition              | Error message                                    |
|------------------------|--------------------------------------------------|
| Missing or empty `Ticker` | `Invalid request body. 'ticker' is required.` |
| Both `Ticker` and `Tickers` supplied, or an empty `Tickers` array with no `Ticker` | `400` |
| One or more tickers resolve on no eligible connection | `400` naming the rejected tickers (nothing is opened) |

With `Connections` the checks run in this order; the first failing one answers and nothing is opened:

| # | Condition | Error message |
|---|-----------|---------------|
| 1 | Both `Ticker` and a non-empty `Tickers`; missing `Ticker`; malformed JSON; unknown field | unchanged (as above) |
| 2 | `Connections` is an empty array | `Invalid request body. 'connections' must not be empty.` |
| 3 | The same id is listed twice or more | `Invalid request body. Duplicate connections: 4.` (every duplicated id, in request order) |
| 4 | One or more ids are not found or not active | `Combo not opened. Unknown or inactive connections: 999, 12.` (every such id, in request order) |
| 5 | A `Tickers` element is null or blank | unchanged: `Combo not opened. Rejected tickers: <names>.` |
| 6 | A ticker does not trade on one or more listed connections | `Combo not opened. Not traded: BTCUSDT on 4, 7; ETHUSDT on 4.` (every failing pair) |

With `Exchanges` the checks run in this order; the first failing one answers and nothing is opened:

| # | Condition | Error message |
|---|-----------|---------------|
| 1 | Both `Ticker` and a non-empty `Tickers`; missing `Ticker`; malformed JSON; unknown field | unchanged (as above) |
| 2 | Both `Connections` and `Exchanges` | `Provide either 'connections' or 'exchanges', not both.` |
| 3 | `Exchanges` is not an array, or an item is neither a name nor an object (e.g. a nested array) | `Invalid request body. 'exchanges' must be an array of exchange names or { "exchange", "market" } objects.` |
| 4 | `Market`, or an item's `Market`, is not a market name (a number or an empty string included) | `Invalid request body. Unknown market 'futurez'. Use one of: Spot, Futures, UsdtFutures, CoinFutures, InverseFutures, UsdtPerpetual, UsdcPerpetual, Margin, Options, Stock, Alpha, Bond, Currency, Prediction.` |
| 5 | `Exchanges` is an empty array | `Invalid request body. 'exchanges' must not be empty.` |
| 6 | An item has no exchange name (`null`, blank, or an object without `Exchange`) | `Invalid request body. Every 'exchanges' item needs an exchange name.` |
| 7 | The same exchange with the same market is listed twice or more (in any letter case) | `Invalid request body. Duplicate exchanges: MEXC.` (every duplicated item, in request order; once any item has a market of its own, every item is named with its market: `Binance (Spot)`) |
| 8 | A name has no active connection (unknown, or the exchange is not connected); with `Market`: none in that market | `Combo not opened. No active connection for exchanges: Foo.` / `Combo not opened. No active Futures connection for exchanges: Gate.` / with markets per item: `Combo not opened. No active connection for exchanges: Gate (Futures).` (every such item, in request order) |
| 9 | Two items of one exchange pick the same connection (e.g. `"Binance"` and `{"Exchange": "Binance", "Market": "spot"}`, or `futures` and `UsdtFutures`) | `Combo not opened. These exchanges pick the same connections: Binance, Binance (Spot).` (every such item, in request order) |
| 10 | A `Tickers` element is null or blank | unchanged: `Combo not opened. Rejected tickers: <names>.` |
| 11 | A ticker trades on none of the active connections (in the item's `Market`, or the request's `Market`, when given) of a listed exchange; with markets per item the exchange is named with its market: `Binance (Futures)` | `Combo not opened. Not traded: CATUSDT on Binance; ETHUSDT on MEXC, Bybit.` (every failing pair) |

`Market` without `Exchanges` (alone or with `Connections`) answers `400` `Invalid request body. 'market' is used only together with 'exchanges'.`; nothing is opened.

**An arbitrage pair — `Legs`.** The Metabroker web arbitrage screener sends each leg of a pair as `exchange` +
`market` + `ticker`; the terminal finds its own connection and instrument for each leg and opens **one combo
with one book per leg**, in the legs' order: the first leg on the left (send the buy leg first, then the sell leg). `Legs` is a form of its own: not together with
`Ticker`, `Tickers`, `Connections`, `Exchanges` or `Market`; `Activate` works as above.

| Leg field | Type | Description |
|-----------|------|-------------|
| `exchange` | string | Required. The exchange as `GET /api/connections` names it in `exchange`; case, spaces and dots do not matter (`"gate"` = `"Gate"`, `"cryptocom"` = `"Crypto.com"`). |
| `market` | string | Required. A market type name, as for `Exchanges`: `spot` (Spot and Stock), `futures` (every futures and perpetual type) or one exact type. |
| `ticker` | string | Required. The instrument, e.g. `"ZKLUSDT"`. The terminal finds the venue's own symbol (OKX `ZKL-USDT-SWAP`, KuCoin futures `…USDTM`, `1000PEPE`-style contracts). The quote is kept: a USDT leg opens only a USDT instrument, a USDC leg only a USDC one, and a coin-margined USD contract (Binance COIN-M, Bybit Inverse) never stands in for either. |

Each leg opens on the **first active connection** of its exchange and market (connection list order) where its
ticker trades. Two legs may use one exchange in different markets (Bybit Spot + Bybit Futures). At least 2 legs.
Charts, open mode, sizes and linking follow the Combo window settings. The **same pair again** brings its open combo to
the front (restored if minimized) instead of opening a second one; a double click opens exactly one.

`200`: `{"status": "ok", "opened": true, "existing": false}` (`existing: true` = the pair was already open and was
brought to the front). A leg that cannot open: `400`, nothing opens, **every** failing leg listed with its reason;
connection ids never appear:

```json
{ "opened": false,
  "error": "Combo not opened. Bybit Futures ZKLUSDT: no connection.",
  "legs": [ { "exchange": "Bybit", "market": "Futures", "ticker": "ZKLUSDT", "reason": "no_connection" } ] }
```

| `reason` | When |
|----------|------|
| `no_connection` | No saved connection of this exchange and market. |
| `connection_inactive` | A connection is saved but none is connected (disconnected, wrong or expired key, no futures permission, …). |
| `connections_loading` | A connection of this exchange and market is still connecting, or MetaScalp has just started and has not finished connecting the auto-connect connections. Try again in a few seconds. |
| `exchange_not_supported` | MetaScalp has no such exchange, or the exchange has no such market. |
| `instrument_not_found` | The ticker is not an instrument of the active connections of this exchange and market (delisted, not listed, or only with another quote). |

A bad request answers `400` `{"error": "...", "opened": false, "reason": "bad_request"}` (the first failing check, in
this order): `Invalid request body. 'legs' cannot be combined with 'ticker', 'tickers', 'connections', 'exchanges' or 'market'.` ·
`Invalid request body. 'legs' must have at least 2 legs.` · `Invalid request body. Every leg needs 'exchange', 'market' and 'ticker'.` ·
`Invalid request body. Unknown market '<value>'. Use one of: …` ·
`Invalid request body. Duplicate legs: Binance Spot ZKLUSDT.` (the same exchange, market and ticker twice). A body that
does not parse (an unknown field in a leg included) answers its usual text with `"reason": "bad_request"` too. If the
window cannot be created: `400` `{"error": "Failed to open combo layouts.", "opened": false, "reason": "open_failed"}`.

**Example**

```bash
# Single ticker
curl -X POST http://127.0.0.1:17845/api/combo \
  -H "Content-Type: application/json" \
  -d '{"Ticker": "BTCUSDT"}'

# One combo per ticker, in order
curl -X POST http://127.0.0.1:17845/api/combo \
  -H "Content-Type: application/json" \
  -d '{"Tickers": ["BTCUSDT", "ETHUSDT", "SOLUSDT"]}'

# Open in the background (the current window/tab keeps focus)
curl -X POST http://127.0.0.1:17845/api/combo \
  -H "Content-Type: application/json" \
  -d '{"Ticker": "BTCUSDT", "Activate": false}'

# Exactly these books, in this order (ids from GET /api/connections)
curl -X POST http://127.0.0.1:17845/api/combo \
  -H "Content-Type: application/json" \
  -d '{"Ticker": "BTCUSDT", "Connections": [1, 4]}'

# The same list for every combo of the request
curl -X POST http://127.0.0.1:17845/api/combo \
  -H "Content-Type: application/json" \
  -d '{"Tickers": ["BTCUSDT", "ETHUSDT"], "Connections": [1, 4]}'

# The listed books, in the background
curl -X POST http://127.0.0.1:17845/api/combo \
  -H "Content-Type: application/json" \
  -d '{"Ticker": "BTCUSDT", "Connections": [1, 4], "Activate": false}'

# Every active connection of these exchanges where the ticker trades: Bybit first, then Binance
curl -X POST http://127.0.0.1:17845/api/combo \
  -H "Content-Type: application/json" \
  -d '{"Ticker": "BTCUSDT", "Exchanges": ["Bybit", "Binance"]}'

# One combo per ticker, each with the MEXC connections its own ticker trades on
curl -X POST http://127.0.0.1:17845/api/combo \
  -H "Content-Type: application/json" \
  -d '{"Tickers": ["BTCUSDT", "ETHUSDT"], "Exchanges": ["MEXC"]}'

# An arbitrage pair: Binance spot (left), Bybit futures (right)
curl -X POST http://127.0.0.1:17845/api/combo \
  -H "Content-Type: application/json" \
  -d '{"legs": [{"exchange": "Binance", "market": "Spot", "ticker": "ZKLUSDT"}, {"exchange": "Bybit", "market": "Futures", "ticker": "ZKLUSDT"}]}'

# Futures only: Binance USDT Futures, then Gate Futures
curl -X POST http://127.0.0.1:17845/api/combo \
  -H "Content-Type: application/json" \
  -d '{"Ticker": "BTCUSDT", "Exchanges": ["Binance", "Gate"], "Market": "futures"}'

# A market per exchange: Binance futures, Bybit spot, then every MEXC market
curl -X POST http://127.0.0.1:17845/api/combo \
  -H "Content-Type: application/json" \
  -d '{"Ticker": "BTCUSDT", "Exchanges": [{"Exchange": "Binance", "Market": "futures"}, {"Exchange": "Bybit", "Market": "spot"}, "MEXC"]}'
```

---

### Close Last Tab

Closes the **last** tab of the main window through the same path a user's tab-close click takes. It is a test surface (memory-leak loops open a combo, then close it here); no request body. It is a fixed-target convenience route (no id) — to close a **specific** tab by id use [`POST /api/ui/tabs/{tabId}/close`](#close-a-tab).

```
POST http://127.0.0.1:{port}/api/close-last-tab
```

**Response**

| Field | Value |
|---|---|
| `status` | `"ok"` when a tab was closed, `"skipped"` when only one tab remained (it is never closed) |

```bash
curl -X POST http://127.0.0.1:17845/api/close-last-tab
```

---

### Connections

#### List Connections

Returns all currently active exchange connections. Use the `Id` from the response to query orders, positions, balances, or to subscribe via WebSocket.

The active connections come first, unchanged (same order, fields and values). After them (MC-1264) come the configured connections that are not open, each with `State: 0` (Disconnected) and `ApiTradingEnabled: false`, so a script can see them and connect one with [`POST /api/connections/{connectionId}/connect`](#connect-disconnect-stop-connecting). A client that wants only the active ones keeps the rows whose `State` is not 0.

```
GET http://127.0.0.1:{port}/api/connections
```

**Response `200 OK`:**
```json
{
  "connections": [
    {
      "Id": 1,
      "Name": "Binance Futures",
      "Exchange": "Binance",
      "ExchangeId": 2,
      "Market": "USDT Futures",
      "MarketType": 2,
      "State": 2,
      "ViewMode": false,
      "DemoMode": false
    },
    {
      "Id": 3,
      "Name": "Bybit Spot",
      "Exchange": "Bybit",
      "ExchangeId": 6,
      "Market": "Spot",
      "MarketType": 0,
      "State": 2,
      "ViewMode": false,
      "DemoMode": false
    }
  ]
}
```

Connection fields:

| Field        | Type    | Description |
|--------------|---------|-------------|
| `Id`         | integer | Connection ID — use this for all exchange operations |
| `Name`       | string  | User-defined connection name |
| `Exchange`   | string  | Exchange name (e.g. `"Binance"`, `"Bybit"`) |
| `ExchangeId` | integer | Exchange identifier (see [Exchange values](#exchange-values)) |
| `Market`     | string  | Market display name |
| `MarketType` | integer | Market type (see [MarketType values](#markettype-values)) |
| `State`      | integer | Connection state: `0` Disconnected, `1` Connecting, `2` Connected, `3` Reconnecting, `4` Resetting |
| `ViewMode`   | boolean | `true` = read-only, trading disabled |
| `DemoMode`   | boolean | `true` = paper trading mode |

#### Get Connection

Returns details for a single connection.

```
GET http://127.0.0.1:{port}/api/connections/{ConnectionId}
```

**Response `200 OK`:** Same object as in the list above (single connection, not wrapped in array).

**`404 Not Found`:**
```json
{ "error": "Connection {ConnectionId} not found" }
```

---

### Trading Operations

All trading endpoints require a valid `{ConnectionId}` in the URL path. If the connection is not found or not active, the API returns an error before executing the operation.

Common errors for all exchange endpoints:

| Condition             | HTTP Status | Error message |
|-----------------------|-------------|---------------|
| Invalid connection ID | `400`       | `Invalid connection ID` |
| Connection not found  | `404`       | `Connection {id} not found` |
| Connection not active | `400`       | `Connection {id} is not active` |

#### Get Tickers

Returns all available trading pairs on a connection. By default returns cached data. Set `Refresh=true` to fetch fresh ticker data from the exchange.

```
GET http://127.0.0.1:{port}/api/connections/{ConnectionId}/tickers
GET http://127.0.0.1:{port}/api/connections/{ConnectionId}/tickers?Refresh=true
```

| Query Parameter | Type   | Required | Description |
|-----------------|--------|----------|-------------|
| `Refresh`       | boolean | no      | When `true`, fetches fresh data from the exchange instead of cache. Default: `false`. |

**Response `200 OK`:**
```json
{
  "connectionId": 1,
  "count": 354,
  "tickers": [
    {
      "Name": "BTCUSDT",
      "BaseAsset": "BTC",
      "QuoteAsset": "USDT",
      "IsTradingAllowed": true,
      "PriceIncrement": 0.01,
      "SizeIncrement": 0.001,
      "MinSize": 0.001,
      "MaxSize": 1000.0,
      "Description": null,
      "MarketType": "UsdtPerpetual",
      "StepPrice": null,
      "LotVolume": null,
      "IsShortAllowed": true,
      "UpperPriceLimit": null,
      "LowerPriceLimit": null,
      "ExpiryDate": null,
      "ListingDate": null
    }
  ]
}
```

Ticker fields:

| Field              | Type    | Description |
|--------------------|---------|-------------|
| `Name`             | string  | Trading pair symbol |
| `BaseAsset`        | string  | Base asset (e.g. `"BTC"`) |
| `QuoteAsset`       | string  | Quote asset (e.g. `"USDT"`) |
| `IsTradingAllowed` | boolean | Whether trading is enabled for this pair |
| `PriceIncrement`   | decimal | Minimum price step |
| `SizeIncrement`    | decimal | Minimum size step |
| `MinSize`          | decimal | Minimum order size |
| `MaxSize`          | decimal? | Maximum order size (null if unlimited) |
| `Description`      | string? | The venue's description of the instrument; null where it gives none (MC-1262) |
| `MarketType`       | string  | Market type name (`Spot`, `UsdtPerpetual`, `Bond` …); the connection's market where the venue does not set the instrument's own |
| `StepPrice`        | decimal? | Value of one price step; null where the venue gives none |
| `LotVolume`        | decimal? | Lot volume; null where the venue gives none |
| `IsShortAllowed`   | boolean | Whether the instrument can be sold short |
| `UpperPriceLimit`  | decimal? | Upper bound of the venue's daily price band; null where it publishes none |
| `LowerPriceLimit`  | decimal? | Lower bound of the venue's daily price band; null where it publishes none |
| `ExpiryDate`       | date? | Expiry / maturity date (`yyyy-MM-dd`), the «Date» column of the instrument picker; null where the venue gives none |
| `ListingDate`      | datetime? | When the instrument was listed (ISO 8601); known for instruments listed within the last 30 days, null otherwise |

#### Get Open Orders

Returns open orders for a specific ticker on a connection. **Without `Ticker`** (MC-1131) it returns every open order of
the account, read the way the Orders window reads them after a restart: one account-wide exchange request on exchanges
that have one (`accountWide: true`), otherwise the window's own per-ticker reads over the pairs with an open position, an
order known this session or (spot) a non-zero balance. The answer is then `{ connectionId, ticker: null, accountWide,
count, orders[] }`. App-side stops and SL / TP held by the terminal are not listed. With `Ticker` nothing changes.

```
GET http://127.0.0.1:{port}/api/connections/{ConnectionId}/orders?Ticker=BTCUSDT
GET http://127.0.0.1:{port}/api/connections/{ConnectionId}/orders
```

| Query Parameter | Type   | Required | Description |
|-----------------|--------|----------|-------------|
| `Ticker`        | string | no       | Trading pair symbol; empty = every open order of the account |

**Response `200 OK`:**
```json
{
  "connectionId": 1,
  "ticker": "BTCUSDT",
  "count": 2,
  "orders": [
    {
      "Id": 123456789,
      "Ticker": "BTCUSDT",
      "ClientId": "ms_limit_1234",
      "Side": 1,
      "Price": 65000.00,
      "Size": 0.01,
      "FilledSize": 0.0,
      "FilledPrice": 0.0,
      "RemainingSize": 0.01,
      "Status": 1,
      "Type": 0,
      "TriggerPrice": null,
      "CreateDate": "2026-03-13T10:30:00+00:00"
    }
  ]
}
```

Order fields:

| Field           | Type         | Description |
|-----------------|--------------|-------------|
| `Id`            | integer      | Exchange order ID |
| `Ticker`        | string       | Trading pair |
| `ClientId`      | string?      | Client-generated order ID |
| `Side`          | integer      | `0` None, `1` Buy, `2` Sell |
| `Price`         | decimal      | Order price |
| `Size`          | decimal      | Order size |
| `FilledSize`    | decimal      | Filled amount |
| `FilledPrice`   | decimal      | Execution price (0 if not yet filled) |
| `RemainingSize` | decimal      | Remaining amount |
| `Status`        | integer      | `0` New, `1` Open, `2` Closed |
| `Type`          | integer      | `0` Limit, `1` Stop, `2` StopLoss, `3` TakeProfit, `4` Market |
| `TriggerPrice`  | decimal?     | Trigger price for stop/conditional orders |
| `CreateDate`    | string (ISO) | Order creation timestamp |

#### Get Open Positions

Returns all open positions on a connection (futures/margin markets).

```
GET http://127.0.0.1:{port}/api/connections/{ConnectionId}/positions
```

**Response `200 OK`:**
```json
{
  "connectionId": 1,
  "count": 1,
  "positions": [
    {
      "Id": 1,
      "Ticker": "BTCUSDT",
      "Side": 1,
      "Size": 0.05,
      "AvgPrice": 64500.00,
      "MarginMode": 0
    }
  ]
}
```

Position fields:

| Field        | Type    | Description |
|--------------|---------|-------------|
| `Id`         | integer | Position ID |
| `Ticker`     | string  | Trading pair |
| `Side`       | integer | `1` Buy (Long), `2` Sell (Short) |
| `Size`       | decimal | Position size |
| `AvgPrice`   | decimal | Average entry price |
| `MarginMode` | integer | `0` Cross, `1` Isolated |

#### Get Balance

Returns account balances for all assets on a connection.

```
GET http://127.0.0.1:{port}/api/connections/{ConnectionId}/balance
```

**Response `200 OK`:**
```json
{
  "connectionId": 1,
  "count": 3,
  "balances": [
    {
      "Coin": "USDT",
      "Total": 10000.00,
      "Free": 8500.00,
      "Locked": 1500.00
    }
  ]
}
```

Balance fields:

| Field    | Type    | Description |
|----------|---------|-------------|
| `Coin`   | string  | Asset symbol |
| `Total`  | decimal | Total balance |
| `Free`   | decimal | Available balance |
| `Locked` | decimal | Locked in open orders/positions |

#### Place Order

Places a new order on the exchange through a connection.

```
POST http://127.0.0.1:{port}/api/connections/{ConnectionId}/orders
Content-Type: application/json
```

**Request body:**

| Field        | Type    | Required | Default | Description |
|--------------|---------|----------|---------|-------------|
| `Ticker`     | string  | yes      |         | Trading pair symbol |
| `Side`       | integer | yes      |         | `1` Buy, `2` Sell |
| `Price`      | decimal | yes*     |         | For `Limit`: the limit price. For `Stop`/`StopLoss`/`TakeProfit`: the **trigger price**. Not required for `Market`. |
| `Size`       | decimal | yes      |         | Order size (must be > 0) |
| `Type`       | integer | no       | `0`     | `0` Limit, `1` Stop, `2` StopLoss, `3` TakeProfit, `4` Market |
| `ReduceOnly` | boolean | no       | `false` | Close position only, do not open new |

> **Stop / StopLoss / TakeProfit orders.** Pass `Price` as the trigger price (e.g. `64500` to trigger when BTC drops to $64,500).
> - `Stop` is a **stop-limit** order: once the trigger fires, MetaScalp submits a limit order at a price offset automatically by the same logic the UI uses (so the order fills reliably without you having to compute it).
> - `StopLoss` and `TakeProfit` are **stop-market** orders: once the trigger fires, the position is closed at market.
>
> If the connection's *Stop loss / Take profit* setting is `Application`, MetaScalp tracks `StopLoss` and `TakeProfit` triggers locally and only places the order on the exchange once the price is hit.

**Response `200 OK`:**
```json
{ "status": "ok", "clientId": "ms_limit_1234", "executionTimeMs": 123.45 }
```

The `clientId` is auto-generated by MetaScalp and can be used to track the order. The `executionTimeMs` field indicates how long the exchange request took to execute, in milliseconds.

**`400 Bad Request`:**

| Condition           | Error message |
|---------------------|---------------|
| Missing fields      | `Invalid request body. 'ticker', 'side', 'price', and 'size' are required.` |
| Size <= 0           | `Size must be greater than zero` |
| Price <= 0 (non-market) | `Price must be greater than zero for non-market orders` |
| Exchange rejected   | *(exchange-specific error message)* |

> **Note:** Error responses from exchange rejection also include `executionTimeMs`.

**Example:**
```bash
curl -X POST http://127.0.0.1:17845/api/connections/1/orders \
  -H "Content-Type: application/json" \
  -d '{"Ticker": "BTCUSDT", "Side": 1, "Price": 65000.00, "Size": 0.01, "Type": 0}'
```

#### Cancel Order

Cancels an existing order on the exchange.

```
POST http://127.0.0.1:{port}/api/connections/{ConnectionId}/orders/cancel
Content-Type: application/json
```

**Request body:**

| Field     | Type    | Required | Default | Description |
|-----------|---------|----------|---------|-------------|
| `Ticker`  | string  | yes      |         | Trading pair symbol |
| `OrderId` | integer | yes      |         | Exchange order ID to cancel |
| `Type`    | integer | no       | `0`     | Order type: `0` Limit, `1` Stop, etc. |

**Response `200 OK`:**
```json
{ "status": "ok" }
```

**Response `400`** for an app-side stop or SL/TP (stop / SL/TP location «Application», MC-868): such an order lives in the terminal, not on the exchange, and carries a negative `OrderId` below −2^40. The local API never sends that id to the exchange and answers `{ "error": "Order {OrderId} is an app-side stop or SL/TP held by the terminal; the local API cannot cancel it — cancel it in the order book." }`.

**Example:**
```bash
curl -X POST http://127.0.0.1:17845/api/connections/1/orders/cancel \
  -H "Content-Type: application/json" \
  -d '{"Ticker": "BTCUSDT", "OrderId": 123456789, "Type": 0}'
```

#### Cancel All Orders

Cancels all open orders for a given ticker on the exchange.

```
POST http://127.0.0.1:{port}/api/connections/{ConnectionId}/orders/cancel-all
Content-Type: application/json
```

**Request body:**

| Field    | Type   | Required | Description |
|----------|--------|----------|-------------|
| `Ticker` | string | yes      | Trading pair symbol |

**Response `200 OK`:**
```json
{ "status": "ok", "cancelledCount": 5 }
```

Returns `cancelledCount: 0` if there are no open orders for that ticker.

**Example:**
```bash
curl -X POST http://127.0.0.1:17845/api/connections/1/orders/cancel-all \
  -H "Content-Type: application/json" \
  -d '{"Ticker": "BTCUSDT"}'
```

#### Get Leverage Limits

Read-only. Reports, **live from the venue**, the maximum leverage the venue allows and the maximum
position size available for a ticker at the current (or an explicitly supplied) leverage. Values come
from the venue's own risk-limit tiers — nothing is locally computed, cached or defaulted.

```
GET http://127.0.0.1:{port}/api/connections/{ConnectionId}/leverage-limits?Ticker=BTCUSDT
```

| Query Parameter | Type    | Required | Description |
|-----------------|---------|----------|-------------|
| `Ticker`        | string  | yes      | Trading pair symbol |
| `Leverage`      | decimal | no       | Report the max position at this leverage instead of the venue's current leverage. Must be > 0. |

**Response `200 OK`:**

| Field         | Type      | Description |
|---------------|-----------|-------------|
| `connectionId`| integer   | Connection ID |
| `ticker`      | string    | Trading pair |
| `leverage`    | decimal   | The leverage the max position is reported for — the supplied `Leverage` query param if given, otherwise the venue's current leverage for this ticker |
| `maxLeverage` | decimal?  | Highest leverage the venue allows for this ticker. `null` means the venue reports no cap (e.g. a spot market with no leverage tiers) — **never `0`** |
| `maxPosition` | decimal?  | Maximum position size available at the reported `leverage` (re-read per leverage). `null` means the venue reports no cap — **never `0`** |

```bash
curl "http://127.0.0.1:17845/api/connections/1/leverage-limits?Ticker=BTCUSDT&Leverage=10"
```

---

### Market data

#### Get Order Book Snapshot

Always fetches a **fresh** order book snapshot from the exchange REST endpoint — no cache lookup, no WebSocket subscription side effects. Intended as a one-shot complement to `orderbook_subscribe` with `fetchSnapshot=false`: subscribe to deltas cheaply, then call this endpoint when (and only when) you actually need to seed the book.

```
GET http://127.0.0.1:{port}/api/connections/{ConnectionId}/orderbook-snapshot?Ticker=BTCUSDT
```

**Query parameters:**

| Field          | Type    | Required | Default | Description |
|----------------|---------|----------|---------|-------------|
| `Ticker`       | string  | yes      |         | Trading pair symbol |
| `ZoomIndex`    | integer | no       | `0`     | Price aggregation factor. When `> 1`, levels are bucketed and sizes summed (same semantics as `orderbook_subscribe`). |
| `DepthLevels`  | integer | no       |         | Top-N price levels per side after zoom + percent. Must be ≥ 1 when specified. |
| `DepthPercent` | decimal | no       |         | Per-side band as a percentage anchored on best ask / best bid. Must be > 0 when specified. |

**Response `200 OK`:**
```json
{
  "connectionId": 1,
  "ticker": "BTCUSDT",
  "updateId": 12345678,
  "asks": [
    { "price": 65010.0, "size": 0.5, "type": "Ask" }
  ],
  "bids": [
    { "price": 65000.0, "size": 0.3, "type": "Bid" }
  ],
  "bestAsk": { "price": 65010.0, "size": 0.5, "type": "BestAsk" },
  "bestBid": { "price": 65000.0, "size": 0.3, "type": "BestBid" }
}
```

**`400 Bad Request`:**

| Condition                                  | Error message                                                  |
|--------------------------------------------|----------------------------------------------------------------|
| Invalid connection ID                      | `Invalid connection ID`                                        |
| Missing `Ticker`                           | `Query parameter 'Ticker' is required`                         |
| `DepthLevels < 1`                          | `DepthLevels must be >= 1 when specified`                      |
| `DepthPercent <= 0`                        | `DepthPercent must be > 0 when specified`                      |
| Ticker not on connection                   | `Ticker '{ticker}' not found on connection {id}`               |
| Empty snapshot from exchange               | `Exchange returned no snapshot`                                |

**`404 Not Found`** — connection not active:
```json
{ "error": "Connection {id} not found" }
```

**`501 Not Implemented`** — exchange does not expose a REST snapshot endpoint (e.g. Bybit USDT Perpetual, which only delivers snapshots over WebSocket):
```json
{ "error": "REST snapshot is not supported for this exchange" }
```

> **Rate limiting.** Each call performs **one** REST request to the exchange. The caller is responsible for not exceeding the exchange's rate limit when invoking this endpoint for many tickers in quick succession.

**Example:**
```bash
curl "http://127.0.0.1:17845/api/connections/1/orderbook-snapshot?Ticker=BTCUSDT&DepthLevels=50"
```

#### Cluster snapshot

Returns the current cluster (volume profile / footprint) data for a ticker on a connection. The response always contains 100 time columns (oldest first, newest last), each holding bid/ask volumes at every price level. By default only the newest 10 columns carry data (the cluster backend's default page); the remaining columns are empty time slots. Pass `Columns` to fill more history.

```
GET http://127.0.0.1:{port}/api/connections/{ConnectionId}/cluster-snapshot?Ticker=BTCUSDT&TimeFrame=M5&ZoomIndex=1
```

**Query parameters:**

| Parameter   | Type   | Required | Default | Description |
|-------------|--------|----------|---------|-------------|
| `Ticker`    | string | yes      |         | Trading pair symbol |
| `TimeFrame` | string | yes      |         | Cluster timeframe — see [ClusterTimeFrame values](#clustertimeframe-values) |
| `ZoomIndex` | int    | no       | `1`     | Price aggregation factor. `1` = no aggregation (raw price levels). Higher values group price levels into buckets of `ZoomIndex * PriceIncrement`. |
| `Columns`   | int    | no       | `0`     | History depth: how many columns to fill with data, counted back from the newest (1 = newest). `0` / omitted = the backend default page (10 columns). Values above 100 are clamped to 100. The history is fetched from the cluster backend in pages of 5 columns, so larger values take longer. |

**Response `200 OK`:**

```json
{
  "Ticker": "BTCUSDT",
  "TimeFrame": "M5",
  "ZoomIndex": 1,
  "PriceIncrement": 0.01,
  "Columns": [
    {
      "StartTime": "2026-04-13T10:00:00+00:00",
      "AsksSum": 123.45,
      "BidsSum": 678.90,
      "Items": [
        { "Price": 65000.02, "AskSize": 0.8, "BidSize": 1.1 },
        { "Price": 65000.01, "AskSize": 1.5, "BidSize": 2.3 },
        { "Price": 65000.00, "AskSize": 0.3, "BidSize": 0.9 }
      ]
    }
  ]
}
```

- `Columns` — always 100 time-period columns, ordered chronologically (oldest first, newest last); only the newest `Columns` (default 10) carry data, the rest are empty time slots with `AsksSum`/`BidsSum` = 0 and no `Items`
- `Items` — price levels within each column, ordered by price descending (highest first)
- `AsksSum` / `BidsSum` — total ask/bid volume for the column
- `AskSize` / `BidSize` — volume at each price level (ask = seller-initiated, bid = buyer-initiated)
- `PriceIncrement` — the ticker's minimum price step (useful for interpreting ZoomIndex)

When `ZoomIndex > 1`, prices are grouped into buckets of `ZoomIndex * PriceIncrement` and volumes are summed within each bucket.

**Errors:**

| Status | Condition |
|--------|-----------|
| `400`  | Missing `Ticker` or `TimeFrame`, invalid connection ID |
| `404`  | Connection or ticker not found |

**Example:**
```bash
# Get 5-minute clusters for BTCUSDT with default zoom
curl "http://127.0.0.1:17845/api/connections/1/cluster-snapshot?Ticker=BTCUSDT&TimeFrame=M5"

# Open interest (MC-898; derivative venues with open interest, base coin)
curl "http://127.0.0.1:17845/api/connections/1/open-interest?Ticker=BTCUSDT"
curl "http://127.0.0.1:17845/api/connections/1/open-interest/history?Ticker=BTCUSDT&TimeFrame=M5"
curl "http://127.0.0.1:17845/api/connections/1/open-interest/candles?Ticker=BTCUSDT&TimeFrame=S5"
# WS: { "Type": "open_interest_subscribe", "Data": { "connectionId": 1, "ticker": "BTCUSDT" } } -> open_interest_update { connectionId, ticker, openInterest, time, unit }

# Get 1-hour clusters with 5x price aggregation
curl "http://127.0.0.1:17845/api/connections/1/cluster-snapshot?Ticker=BTCUSDT&TimeFrame=H1&ZoomIndex=5"

# Fill the whole 100-column history (20 backend pages of 5 columns)
curl "http://127.0.0.1:17845/api/connections/1/cluster-snapshot?Ticker=BTCUSDT&TimeFrame=M5&Columns=100"
```

#### Open Interest Candles (by the second)

Open interest **by the second**: the open / high / low / close candles the chart's open-interest pane draws on seconds timeframes, in base coin. They come from MetaScalp's cluster service, not from the exchange (the exchange history of `…/open-interest/history` has no period shorter than `M5`). Same markets as the other open-interest routes: a market without open interest answers `501` with a `reason`.

```
GET http://127.0.0.1:{port}/api/connections/{ConnectionId}/open-interest/candles?Ticker=BTCUSDT&TimeFrame=S5
```

**Query parameters:**

| Parameter   | Type   | Required | Default | Description |
|-------------|--------|----------|---------|-------------|
| `Ticker`    | string | yes      |         | Contract symbol, e.g. BTCUSDT |
| `TimeFrame` | string | yes      |         | `S1`, `S5`, `S10`, `S15` or `S30`. Any other timeframe → `400` (`M5` and longer: `…/open-interest/history`) |
| `From`      | string | no       |         | Start of the range — Unix milliseconds, or an ISO 8601 time (UTC when it names no zone), e.g. `2026-11-25T10:00:00Z` |
| `To`        | string | no       | now     | End of the range, same format; needs `From` and is not earlier than it |

Without `From` / `To` the answer is the newest 1000 candles up to now; `From` alone = from that time up to now; both = that range (inclusive); `To` without `From` answers `400`. The service keeps **one day**.

**Response `200 OK`:**

```json
{
  "connectionId": 1,
  "ticker": "BTCUSDT",
  "timeFrame": "S5",
  "unit": "base",
  "candlesAvailable": true,
  "reason": null,
  "candles": [
    { "time": "2026-11-25T10:00:00+00:00", "open": 81234.5, "high": 81240.1, "low": 81230.0, "close": 81238.7 },
    { "time": "2026-11-25T10:00:05+00:00", "open": 81238.7, "high": 81239.9, "low": 81221.4, "close": 81225.3 }
  ]
}
```

- `candles` — oldest first. `time` is the candle's **start** (UTC, on the timeframe grid); `open` is the previous candle's close
- `candlesAvailable` — `false` when the service has nothing for the request (a contract it does not collect, a range with no candles, a time older than one day): `candles` is empty and `reason` says why. No candle is built from the exchange's polls instead
- A candle the service does not have is simply absent (a gap). The newest seconds may not be published yet: a 1-second candle lands about 3–4 s late, and the open candle of a longer timeframe grows until it closes

**Errors:**

| Status | Condition |
|--------|-----------|
| `400`  | Missing `Ticker`; a `TimeFrame` that is not `S1`, `S5`, `S10`, `S15` or `S30`; a `From` / `To` that is not Unix milliseconds or an ISO 8601 time; `From` later than `To`; invalid connection ID |
| `404`  | Connection not found |
| `501`  | The market has no open interest (`{ error, reason, connectionId, ticker }`) |
| `502`  | The cluster service failed (`{ error, reason }`) |

**Example:**
```bash
# The newest 1000 five-second candles
curl "http://127.0.0.1:17845/api/connections/1/open-interest/candles?Ticker=BTCUSDT&TimeFrame=S5"

# One-second candles of a five-minute range
curl "http://127.0.0.1:17845/api/connections/1/open-interest/candles?Ticker=BTCUSDT&TimeFrame=S1&From=2026-11-25T10:00:00Z&To=2026-11-25T10:05:00Z"
```

#### Candles

Price candles (OHLCV) of any ticker and timeframe, from the same history the terminal's chart loads; a timeframe the venue does not serve follows the chart's own rule (the cluster service). No chart window is needed. For the forming candle as it changes, subscribe with [`candle_subscribe`](#real-time-websocket).

```
GET http://127.0.0.1:{port}/api/connections/{ConnectionId}/candles?Ticker=BTCUSDT&TimeFrame=M15
```

| Query Parameter | Type | Required | Default | Description |
|-----------------|------|----------|---------|-------------|
| `Ticker` | string | yes | | Instrument symbol |
| `TimeFrame` | string | yes | | `S1`, `S5`, `S10`, `S15`, `S30`, `M1`, `M3`, `M5`, `M15`, `M30`, `H1`, `H4`, `D1` (or `1s` … `1d`, or the length in seconds, e.g. `900`) |
| `From` | string | no | | Start of the range: Unix milliseconds, or an ISO 8601 time (UTC when it names no zone) |
| `To` | string | no | now | End of the range, same format; not earlier than `From` |
| `Limit` | integer | no | 100 (1000 with `From`) | 1–5000, the newest candles of the request |

**Response `200 OK`:**
```json
{
  "connectionId": 1,
  "ticker": "BTCUSDT",
  "timeFrame": "M15",
  "count": 1,
  "truncated": false,
  "reason": null,
  "candles": [
    { "time": "2026-12-22T10:00:00+00:00", "open": 65000.0, "high": 65120.5, "low": 64990.0, "close": 65100.0, "volume": 1250340.5 }
  ]
}
```

Candles are oldest first; `time` is the candle's **start** (UTC) and `volume` is in the quote currency. `truncated: true` means the range from `From` holds more candles than the limit and the newest ones are returned. With no candles, `count` is 0 and `reason` says so. `reason` is also set when nothing older than the first candle came back although `From` is earlier (the source's history ends there, or an older page failed). How far back the answer reaches depends on the source: some serve only their newest page.

**Errors:** invalid connection ID, missing `Ticker`, missing or unknown `TimeFrame`, a bad `From` / `To`, `From` later than `To`, `Limit` out of range or a ticker not on the connection → `400`; unknown connection → `404`.

#### 24h Values and Mark Price

```
GET http://127.0.0.1:{port}/api/connections/{ConnectionId}/ticker-stats?Ticker=BTCUSDT
GET http://127.0.0.1:{port}/api/connections/{ConnectionId}/mark-price?Ticker=BTCUSDT
```

`ticker-stats` answers the 24h price change in percent and the 24h volume in USDT, the values the watchlist shows:

```json
{ "connectionId": 1, "ticker": "BTCUSDT", "priceChangePercent24h": 1.25, "volumeUsdt24h": 1250000000.0, "reason": null }
```

Both values are `null`, with a `reason`, when the exchange sent none within 10 s. Stream: `ticker_stats_subscribe`.

`mark-price` answers the mark price, index price, funding rate and funding time now:

```json
{ "connectionId": 1, "ticker": "BTCUSDT", "markPrice": 65123.5, "indexPrice": 65110.2, "fundingRate": 0.0001, "fundingTime": "2026-12-22T16:00:00+00:00", "reason": null }
```

The request waits up to 10 s for the first value and about 3 s more for the others; a value the venue did not send is `null` (a spot market has none: all `null`, with a `reason`). Streams: `mark_price_subscribe`, `index_price_subscribe`, `funding_subscribe`.

**Errors (both):** invalid connection ID, missing `Ticker` or a ticker not on the connection → `400`; unknown connection → `404`.

#### Order Books of a Link Group

Read-only. Returns a fresh REST order-book snapshot for **every panel currently in link group
`{groupId}`**. Membership is read **live** from the UI's own grouping — a panel unlinked or closed a
moment ago is already absent — and nothing about linking is changed by this request.

A link group is a **number** (the link value the UI shows), not a stored entity: an in-range group with
no live members is a legitimate **empty result** (`200` with an empty `members` list), *not* a `404`.
Valid group ids are `1`–`500`.

```
GET http://127.0.0.1:{port}/api/link-groups/{groupId}/orderbook-snapshots
```

**Partial failure never fails the whole response.** Each member is reported independently: a good book
carries `ok: true` and a `book` object; a member that could not be snapshotted carries `ok: false` and
a stable machine-readable `reason` token. One failing book never turns into a `500`.

| Field | Type | Description |
|---|---|---|
| `groupId` | integer | The link group (binding) id, 1–500 |
| `members` | array | One entry per panel currently live in the group (empty when the group has no live members) |
| `members[].externalId` | guid | The panel's document id |
| `members[].kind` | string? | `orderBook` or `chart` (`null` when the document could not be resolved) |
| `members[].connectionId` | integer? | The panel's connection id (`null` when unset/unresolved) |
| `members[].ticker` | string? | The panel's ticker (`null` when unset/unresolved) |
| `members[].ok` | boolean | `true` when a snapshot was returned, else `false` |
| `members[].book` | object | Present only when `ok: true`. Same shape as `orderbook-snapshot`: `updateId`, `asks`, `bids`, `bestAsk`, `bestBid` |
| `members[].reason` | string | Present only when `ok: false`. A machine-readable token (below) |

| `reason` token | Meaning |
|---|---|
| `resolve_failed` | The document could not be resolved from the layout (an aggregated order book also reports this: the route snapshots ordinary order books only) |
| `not_an_order_book` | The member is a chart (no order book to snapshot) |
| `no_connection` | The panel has no connection set |
| `no_ticker` | The panel has no ticker set |
| `connection_not_open` | The panel's connection is not currently open |
| `market_service_unavailable` | The connection has no active market service |
| `unsupported_exchange` | The exchange has no REST snapshot endpoint (e.g. the Bybit family) |
| `snapshot_unavailable` | The exchange returned no snapshot |
| `snapshot_failed` | Fetching the snapshot threw |

**Status codes:** `200` (including an empty group); `400` for a non-numeric or out-of-range `groupId`.

```bash
curl "http://127.0.0.1:17845/api/link-groups/3/orderbook-snapshots"
```

---

### Signal Levels

Signal levels are price alerts that trigger automatically when the market price crosses the specified threshold. Once triggered, the signal level is marked as triggered (not removed) and a notification is sent. Signal level updates are also pushed via WebSocket to subscribed clients.

All signal level endpoints (except "Remove all triggered") require a valid `{ConnectionId}` in the URL path, subject to the same [connection validation errors](#trading-operations) as trading endpoints.

<a name="level-note-and-appearance"></a>
##### Note and appearance (both level types)

Signal levels and user levels share one optional note + appearance block. Every field is optional on
`POST` and `PUT`, every field is returned by `GET`, and **an omitted field keeps today's behaviour** —
unset means the level is drawn exactly as the theme draws it now.

| Field           | Type                    | Description |
|-----------------|-------------------------|-------------|
| `note`          | string                  | Free-text note stored on the level. `null` when unset. |
| `lineThickness` | number                  | Stroke thickness. |
| `lineStyle`     | string \| int           | Enum name (case-insensitive) or int, e.g. `"Dashed"`. |
| `lineColor`     | string                  | Hex colour. |
| `textSize`      | number                  | Label font size. |
| `textColor`     | string                  | Hex colour. |
| `textAlignment` | string \| int           | Enum name (case-insensitive) or int. |
| `textStyle`     | string \| int           | Enum name (case-insensitive) or int. |

`GET` emits the enum-backed fields as their **string name** (e.g. `"Dashed"`), and `null` for any field
the level does not override. An invalid enum name or value on write → `400 Invalid '{field}'.` —
validated before anything is stored.

> **Where the note is drawn.** On a **signal** level the note is rendered as the level's label (a signal
> level has no `name` of its own, so the slot is free — except on a level that has already fired, whose
> label carries the trigger time instead). On a **user** level the note is currently **stored and
> returned but never drawn**: a user level has a single label slot and `name` already occupies it. The
> user-level note is an API-level attribute until that layout question is settled.

#### Get Signal Levels

Returns all signal levels for a specific ticker on a connection.

```
GET http://127.0.0.1:{port}/api/connections/{ConnectionId}/signal-levels?Ticker=BTCUSDT
```

| Query Parameter | Type   | Required | Description |
|-----------------|--------|----------|-------------|
| `Ticker`        | string | yes      | Trading pair symbol |

**Response `200 OK`:**
```json
{
  "connectionId": 1,
  "ticker": "BTCUSDT",
  "count": 2,
  "signalLevels": [
    {
      "Id": 1,
      "ConnectionId": 1,
      "Ticker": "BTCUSDT",
      "Price": 95000.00,
      "IsTriggered": false,
      "TriggerTime": null,
      "TriggerRule": "GreaterThanEqual"
    },
    {
      "Id": 2,
      "ConnectionId": 1,
      "Ticker": "BTCUSDT",
      "Price": 90000.00,
      "IsTriggered": true,
      "TriggerTime": "2026-04-13T10:30:00+00:00",
      "TriggerRule": "LessThanEqual"
    }
  ]
}
```

Signal level fields:

| Field         | Type         | Description |
|---------------|--------------|-------------|
| `Id`          | integer      | Signal level ID |
| `ConnectionId`| integer      | Connection this signal level belongs to |
| `Ticker`      | string       | Trading pair symbol |
| `Price`       | decimal      | Price threshold |
| `IsTriggered` | boolean      | Whether the signal has been triggered |
| `TriggerTime` | string (ISO)?| When the signal was triggered (null if not triggered) |
| `TriggerRule` | string       | `"LessThanEqual"` or `"GreaterThanEqual"` |

Each level additionally carries `Note` and the seven appearance fields — see
[Note and appearance](#level-note-and-appearance). They are `null` when unset.

> **Read-modify-write.** `Id`, `ConnectionId`, `Ticker`, `IsTriggered` and `TriggerTime` are
> *accepted and ignored* by `PUT`, so the object returned here can be edited and PUT straight back.
> Trigger state is owned by the signal engine and is never settable over the API.

#### Place Signal Level

Places a new signal level at a specific price. When no `TriggerRule` is supplied, the trigger rule is determined automatically from the current order book best ask — in that case the order book must be active for this ticker, and the request fails if no market data is available.

```
POST http://127.0.0.1:{port}/api/connections/{ConnectionId}/signal-levels
Content-Type: application/json
```

**Request body:**

| Field         | Type    | Required | Description |
|---------------|---------|----------|-------------|
| `Ticker`      | string  | yes      | Trading pair symbol |
| `Price`       | decimal | yes      | Price threshold (must be > 0) |
| `TriggerRule` | string  | no       | Firing direction: `"LessThanEqual"` (fires when a trade price ≤ `Price`) or `"GreaterThanEqual"` (fires when ≥ `Price`), case-insensitive. Omitted → derived from the best ask: `Price ≤ bestAsk ? LessThanEqual : GreaterThanEqual`. |
| `Note` + appearance | — | no | The optional note + 7 appearance fields — see [Note and appearance](#level-note-and-appearance). Omitted → unset. |

**Response `200 OK`:**
```json
{ "status": "ok" }
```

**`400 Bad Request`:**

| Condition | Error message |
|-----------|---------------|
| Missing `Ticker`/`Price` | `Invalid request body. 'ticker' and 'price' are required.` |
| Price <= 0 | `Price must be greater than zero` |
| Unknown `TriggerRule` | `Invalid 'triggerRule'. Allowed values: LessThanEqual, GreaterThanEqual.` |
| No order book data (rule omitted) | `No market data for 'BTCUSDT'. Subscribe to order book data for this ticker first.` |

**Example:**
```bash
curl -X POST http://127.0.0.1:17845/api/connections/1/signal-levels \
  -H "Content-Type: application/json" \
  -d '{"Ticker": "BTCUSDT", "Price": 95000.00}'
```

#### Update Signal Level

Partial in-place update of an existing signal level. Only the supplied fields are applied; the level keeps its identity (the same `Id` row is modified — no delete + re-create). At least one of `Price` / `TriggerRule` must be present.

```
PUT http://127.0.0.1:{port}/api/connections/{ConnectionId}/signal-levels/{Id}
Content-Type: application/json
```

**Request body:**

| Field         | Type    | Required | Description |
|---------------|---------|----------|-------------|
| `Price`       | decimal | no       | New trigger price (must be > 0). Leaves `TriggerRule` untouched. |
| `TriggerRule` | string  | no       | `"LessThanEqual"` / `"GreaterThanEqual"`, case-insensitive. Leaves `Price` untouched. |
| `Note` + appearance | — | no | The optional note + 7 appearance fields — see [Note and appearance](#level-note-and-appearance). Supplied → overwritten; omitted → left untouched. |
| `Id`, `ConnectionId`, `Ticker`, `IsTriggered`, `TriggerTime` | — | no | **Accepted and ignored** so a `GET` object can be PUT straight back. |

> **Re-arm on price move.** If the level had already fired (`IsTriggered = true`) and its `Price` is changed, it is re-armed (`IsTriggered` back to `false`, `TriggerTime` cleared) so it can fire again at the new price.

**Response `200 OK`:**
```json
{ "status": "ok" }
```

**Errors:**

| Condition | HTTP Status | Error message |
|-----------|-------------|---------------|
| Invalid signal level ID | `400` | `Invalid signal level ID` |
| Empty body / all fields null | `400` | `Request body must set at least one of 'price', 'triggerRule', 'note' or an appearance field.` |
| Price <= 0 | `400` | `Price must be greater than zero` |
| Unknown `TriggerRule` | `400` | `Invalid 'triggerRule'. Allowed values: LessThanEqual, GreaterThanEqual.` |
| Invalid appearance value | `400` | `Invalid '{field}'.` |
| Level not found | `404` | `Signal level {id} not found` |

#### Remove Signal Level

Removes a single signal level by ID.

```
DELETE http://127.0.0.1:{port}/api/connections/{ConnectionId}/signal-levels/{Id}
```

**Response `200 OK`:**
```json
{ "status": "ok" }
```

#### Remove All Signal Levels (by ticker)

Removes all signal levels for a specific ticker on a connection.

```
DELETE http://127.0.0.1:{port}/api/connections/{ConnectionId}/signal-levels?Ticker=BTCUSDT
```

**Response `200 OK`:**
```json
{ "status": "ok" }
```

#### Remove All Triggered Signal Levels

Removes all triggered signal levels across all connections and tickers.

```
DELETE http://127.0.0.1:{port}/api/signal-levels/triggered
```

**Response `200 OK`:**
```json
{ "status": "ok" }
```

---

### Density Tasks

A **density eat task** (MC-1261; the «Density tasks» window, MET-2311) watches one order-book density — the volume
resting at `densityPrice` (or a row `priceFrom`..`priceTo`) on one side — and **places an order by itself** when that
volume is eaten by `thresholdPercent` (or, with `fireWhenPulled`, when it is pulled). ⚠️ **Real money:** creating or
resuming a task arms a live order on the connection. A task created over the API is the same task the order-book
dialog creates: it appears in the «Density tasks» window and is pushed to `density_tasks_subscribe` subscribers.

Responses are camelCase; enum values travel as names (strings). Errors: `400 { "error": "...", "reason"?: "..." }`,
`404 { "error": "..." }`.

<a name="density-task-info"></a>
##### Density task fields (`DensityTaskInfo`)

| Field | Type | Description |
|---|---|---|
| `id` | integer | Task ID |
| `connectionId` | integer | Connection the task trades on |
| `ticker` | string | Trading pair symbol |
| `densitySide` | string | `"Buy"` (a bid density) or `"Sell"` (an ask density) |
| `priceFrom`, `priceTo` | decimal | The watched row (both equal `densityPrice` when the task watches one price) |
| `densityPrice` | decimal | The density's price level |
| `thresholdPercent` | integer | 1–100: the share of the baseline volume that must be eaten |
| `fireWhenPulled` | boolean | Fire when the density is pulled instead of eaten |
| `action` | string | `"Enter"`, `"Close"` or `"Reverse"` |
| `direction` | string | `"None"`, `"Buy"` or `"Sell"` (Enter only) |
| `sizeUsdt` | decimal | Entry size in USDT (Enter) |
| `maxSlippagePercent` | decimal? | Max slippage, `null` = no limit |
| `baselineUsd` | decimal | The density's volume (USD) when the task was armed |
| `eatenPercent` | integer | How much of the baseline is eaten now |
| `status` | string | `"Waiting"`, `"Paused"`, `"Fired"`, `"Cancelled"` or `"Failed"` |
| `reason` | string | `"None"`, `"Manual"`, `"Restart"`, `"FeedInterrupted"`, `"Pulled"`, `"LevelGone"`, `"OrderRejected"` or `"NoPosition"` |
| `failureText` | string? | The failure text (`null` unless failed) |
| `createDate` | string (ISO-8601) | When the task was created |

#### Get Density Tasks

```
GET http://127.0.0.1:{port}/api/density-tasks[?connectionId=1&ticker=BTCUSDT]
```

| Query Parameter | Type | Required | Description |
|---|---|---|---|
| `connectionId` | integer | no | Only this connection's tasks (non-numeric → `400 Invalid connection ID`) |
| `ticker` | string | no | Only this ticker's tasks (case-insensitive) |

**Response `200 OK`:**
```json
{
  "count": 1,
  "tasks": [
    {
      "id": 12,
      "connectionId": 1,
      "ticker": "BTCUSDT",
      "densitySide": "Buy",
      "priceFrom": 95000.0,
      "priceTo": 95000.0,
      "densityPrice": 95000.0,
      "thresholdPercent": 70,
      "fireWhenPulled": false,
      "action": "Enter",
      "direction": "Sell",
      "sizeUsdt": 100.0,
      "maxSlippagePercent": null,
      "baselineUsd": 1250000.0,
      "eatenPercent": 18,
      "status": "Waiting",
      "reason": "None",
      "failureText": null,
      "createDate": "2026-12-21T10:30:00+00:00"
    }
  ]
}
```

#### Create Density Task

⚠️ **Real money.** Creates a task as the order-book dialog does; once `Waiting` it places an order by itself.

```
POST http://127.0.0.1:{port}/api/connections/{ConnectionId}/density-tasks
Content-Type: application/json
```

**Request body (`CreateDensityTaskRequest`):**

| Field | Type | Required | Description |
|---|---|---|---|
| `ticker` | string | yes | Trading pair symbol |
| `densityPrice` | decimal | yes | The density's price (> 0); it must have live volume on its side now |
| `densitySide` | string | no | `"Buy"` (bid density) or `"Sell"` (ask density). Omitted → from the best prices |
| `priceFrom`, `priceTo` | decimal | no | The row (> 0). Omitted → the density price only |
| `thresholdPercent` | integer | no | 1–100, default `70` |
| `action` | string | no | `"Enter"` (default), `"Close"` or `"Reverse"` |
| `direction` | string | Enter | `"Buy"` or `"Sell"`; Enter only |
| `sizeUsdt` | decimal | Enter | Entry size in USDT (> 0); Enter only |
| `maxSlippagePercent` | decimal | no | 0–100; omitted = no limit; not for Close |
| `fireWhenPulled` | boolean | no | Default `false` |

Enum names are case-insensitive. Unknown body fields → `400`.

**Response `200 OK`:**
```json
{ "status": "ok", "task": { "id": 12, "connectionId": 1, "ticker": "BTCUSDT", "status": "Waiting", "...": "..." } }
```

**Errors:**

| Condition | HTTP Status | Error message |
|---|---|---|
| Missing `ticker` / `densityPrice` ≤ 0 | `400` | `Invalid request body. 'ticker' and 'densityPrice' (greater than zero) are required.` |
| `priceFrom` / `priceTo` ≤ 0 | `400` | `'priceFrom' and 'priceTo' must be greater than zero` |
| Unknown `densitySide` / `action` / `direction` | `400` | `Invalid '{field}'. Allowed values: ...` |
| View-only or not connected connection; no direction / size for Enter; slippage outside 0..100; threshold outside 1..100; unknown ticker; no market data (book not open); `densityPrice` outside `priceFrom..priceTo` or no volume at `densityPrice` (the density is gone); size below the instrument minimum | `400` | The dialog's own text in `error` (UI language) and an English `reason` |
| Unknown connection | `404` | `Connection {id} not found` |

**Example:**
```bash
curl -X POST http://127.0.0.1:17845/api/connections/1/density-tasks \
  -H "Content-Type: application/json" \
  -d '{"ticker": "BTCUSDT", "densityPrice": 95000, "densitySide": "Buy", "action": "Enter", "direction": "Sell", "sizeUsdt": 100, "thresholdPercent": 70}'
```

#### Pause Density Task

```
POST http://127.0.0.1:{port}/api/density-tasks/{taskId}/pause
```

Only a `Waiting` task can be paused. **Response `200 OK`:** `{ "status": "ok", "task": { ... } }`.
Another status → `400 Density task {id} is {status}: only a Waiting task can pause`; unknown id → `404 Density task {id} not found`.

#### Resume Density Task

⚠️ **Real money:** the task is armed again.

```
POST http://127.0.0.1:{port}/api/density-tasks/{taskId}/resume
```

Only a `Paused` task can be resumed; it re-arms with a fresh baseline. **Response `200 OK`:** `{ "status": "ok", "task": { ... } }`.
Another status → `400 Density task {id} is {status}: only a Paused task can resume`; unknown id → `404`.

#### Delete Density Task

```
DELETE http://127.0.0.1:{port}/api/density-tasks/{taskId}
```

**Response `200 OK`:** `{ "status": "ok", "task": null }`. Unknown id → `404 Density task {id} not found`.

#### Delete Density Tasks (all / inactive)

```
DELETE http://127.0.0.1:{port}/api/density-tasks[?inactiveOnly=true]
```

The window's «Delete all» / «Delete inactive». `inactiveOnly=true` deletes only the `Fired`, `Cancelled` (pulled) and
`Failed` tasks; without it every task is deleted. A value other than `true` / `false` → `400`.

**Response `200 OK`:**
```json
{ "status": "ok", "deleted": 3 }
```

#### Density Task Templates

The templates of the «Density task settings» window. The **«Default»** template (`id` `-1`, `isDefault: true`) is
virtual and **read only** (PUT / DELETE → `400 The Default template is read only`).

<a name="density-task-template-info"></a>
Template fields (`DensityTaskTemplateInfo`):

| Field | Type | Description |
|---|---|---|
| `id` | integer | Template ID (`-1` = Default) |
| `name` | string | Template name |
| `isDefault` | boolean | `true` for the virtual Default |
| `wholeRow` | boolean | Watch the whole row, not only the density price |
| `thresholdPercent` | integer | 1–100 |
| `action` | string | `"Enter"`, `"Close"` or `"Reverse"` |
| `direction` | string | `"None"`, `"Buy"` or `"Sell"` |
| `sizeMode` | string | `"WorkingVolume"` (the book's selected working volume) or `"Fixed"` (`sizeUsdt`) |
| `sizeUsdt` | decimal | Fixed size in USDT |
| `maxSlippagePercent` | decimal? | `null` = no limit |
| `fireWhenPulled` | boolean | Fire when pulled instead of eaten |
| `hotkey` | string? | **Read only** — the template's hotkey (`null` = unassigned) |
| `hotkeyEnabled` | boolean | **Read only** |

Request body (`DensityTaskTemplateRequest`, POST and PUT): `name` (required on POST), `wholeRow`, `thresholdPercent`,
`action`, `direction`, `sizeMode`, `sizeUsdt`, `maxSlippagePercent`, `clearMaxSlippage` (`true` = remove the limit; not
together with `maxSlippagePercent`), `fireWhenPulled` — all optional otherwise. **The hotkey is read only:** a body with
`hotkey` or `hotkeyEnabled` is refused with `400` (hotkeys ship unassigned; a remote binding would arm a live-trading key).

| Method | Path | Response | Errors |
|---|---|---|---|
| `GET` | `/api/density-task-templates` | `{ "count": 2, "templates": [ ... ] }` | — |
| `POST` | `/api/density-task-templates` | `{ "status": "ok", "template": { ... } }` | missing name → `400 Invalid request body. 'name' is required.` |
| `PUT` | `/api/density-task-templates/{templateId}` | `{ "status": "ok", "template": { ... } }` (only the given fields change) | `-1` → `400`; unknown → `404 Density task template {id} not found` |
| `DELETE` | `/api/density-task-templates/{templateId}` | `{ "status": "ok" }` | `-1` → `400`; unknown → `404` |

The template editor's checks answer `400` with the window's text: empty name, duplicate name, `Fixed` size mode with
`sizeUsdt` ≤ 0, slippage outside 0..100, threshold outside 1..100. An unknown `action` / `direction` / `sizeMode` →
`400 Invalid '{field}'. Allowed values: ...`.

**Example:**
```bash
curl -X POST http://127.0.0.1:17845/api/density-task-templates \
  -H "Content-Type: application/json" \
  -d '{"name": "Scalp 50%", "thresholdPercent": 50, "action": "Enter", "direction": "Sell", "sizeMode": "Fixed", "sizeUsdt": 100}'
```

---

### User Levels

User levels are the plain price levels a trader draws by hand in the order book and on the chart (a horizontal price line with a text label). They are attached to a `(connectionId, ticker)`. A level created via the API is indistinguishable from one drawn by hand: same table, same label default, same visibility in every window showing that instrument. User level changes are also pushed via WebSocket to `user_level_subscribe` subscribers.

All user level endpoints require a valid `{ConnectionId}` in the URL path, subject to the same [connection validation errors](#trading-operations) as trading endpoints.

> **Note on `Date`.** The value is stored as epoch seconds; it is **returned** as a nullable ISO-8601 timestamp but **accepted on input** as the raw epoch-seconds integer (to preserve fidelity with the hand-drawn horizontal-ray path, which stores the raw chart time). A plain level has `Date = null`.

#### Get User Levels

Returns all user levels for a specific ticker on a connection.

```
GET http://127.0.0.1:{port}/api/connections/{ConnectionId}/user-levels?Ticker=BTCUSDT
```

| Query Parameter | Type   | Required | Description |
|-----------------|--------|----------|-------------|
| `Ticker`        | string | yes      | Trading pair symbol |

**Response `200 OK`:**
```json
{
  "connectionId": 1,
  "ticker": "BTCUSDT",
  "count": 1,
  "userLevels": [
    {
      "Id": 1,
      "ConnectionId": 1,
      "Ticker": "BTCUSDT",
      "Price": 95000.00,
      "Name": "13.04.2026",
      "Note": "watch this one",
      "Date": null,
      "LineThickness": 2.0,
      "LineStyle": "Dashed",
      "LineColor": "#FFAA00",
      "TextSize": null,
      "TextColor": null,
      "TextAlignment": null,
      "TextStyle": null
    }
  ]
}
```

User level fields:

| Field         | Type         | Description |
|---------------|--------------|-------------|
| `Id`          | integer      | User level ID |
| `ConnectionId`| integer      | Connection this level belongs to |
| `Ticker`      | string       | Trading pair symbol |
| `Price`       | decimal      | Level price |
| `Name`        | string       | Label text |
| `Note`        | string?      | The level's own free-text note (`null` when unset). **Distinct from `Name`** — see [Note and appearance](#level-note-and-appearance). |
| `Date`        | string (ISO)?| Optional timestamp (null for a plain level) |

Each level additionally carries the seven appearance fields — see
[Note and appearance](#level-note-and-appearance). They are `null` when unset.

> **Read-modify-write.** `Id`, `ConnectionId` and `Ticker` are *accepted and ignored* by `PUT`, so the
> object returned here can be edited and PUT straight back. One exception: a level whose `Date` is
> non-null is not round-trippable verbatim — `GET` emits ISO-8601 while `PUT` takes raw epoch seconds.

#### Place User Level

Creates a user level for a ticker. Unlike signal levels there is no market-data precondition — the hand-drawn path has none, so the API does not add one.

```
POST http://127.0.0.1:{port}/api/connections/{ConnectionId}/user-levels
Content-Type: application/json
```

**Request body:**

| Field    | Type    | Required | Description |
|----------|---------|----------|-------------|
| `Ticker` | string  | yes      | Trading pair symbol |
| `Price`  | decimal | yes      | Level price (must be > 0) |
| `Name`   | string  | no       | Label. Omitted → the exact hand-drawn default the app uses: today's date as `dd.MM.yyyy`. |
| `Date`   | integer (epoch seconds) | no | Optional timestamp (the hand-drawn horizontal ray stores the chart time here). Omitted → `null` (a plain level). |
| `Note` + appearance | — | no | The optional note + 7 appearance fields — see [Note and appearance](#level-note-and-appearance). Omitted → unset. `Note` is a real stored field, **not** an alias of `Name`. |

**Response `200 OK`:**
```json
{ "status": "ok" }
```

**`400 Bad Request`:**

| Condition | Error message |
|-----------|---------------|
| Missing `Ticker`/`Price` | `Invalid request body. 'ticker' and 'price' are required.` |
| Price <= 0 | `Price must be greater than zero` |

#### Update User Level

Partial in-place update of an existing user level. Only the supplied fields are applied; the level keeps its identity (the same `Id` row is modified — no delete + re-create). At least one of `Price` / `Name` / `Date` must be present.

```
PUT http://127.0.0.1:{port}/api/connections/{ConnectionId}/user-levels/{Id}
Content-Type: application/json
```

**Request body:**

| Field    | Type    | Required | Description |
|----------|---------|----------|-------------|
| `Price`  | decimal | no       | New price (must be > 0). Leaves `Name` / `Date` untouched. |
| `Name`   | string  | no       | New label. Leaves `Price` / `Date` untouched. |
| `Date`   | integer (epoch seconds) | no | New timestamp. Leaves `Price` / `Name` untouched. |
| `Note` + appearance | — | no | The optional note + 7 appearance fields — see [Note and appearance](#level-note-and-appearance). Supplied → overwritten; omitted → left untouched. |
| `Id`, `ConnectionId`, `Ticker` | — | no | **Accepted and ignored** so a `GET` object can be PUT straight back. A different value never re-keys or moves the level. |

**Response `200 OK`:**
```json
{ "status": "ok" }
```

**Errors:**

| Condition | HTTP Status | Error message |
|-----------|-------------|---------------|
| Invalid user level ID | `400` | `Invalid user level ID` |
| Empty body / all fields null | `400` | `Request body must set at least one of 'price', 'name', 'date', 'note' or an appearance field.` |
| Price <= 0 | `400` | `Price must be greater than zero` |
| Invalid appearance value | `400` | `Invalid '{field}'.` |
| Level not found | `404` | `User level {id} not found` |

#### Remove User Level

Removes a single user level by ID.

```
DELETE http://127.0.0.1:{port}/api/connections/{ConnectionId}/user-levels/{Id}
```

**Response `200 OK`:**
```json
{ "status": "ok" }
```

#### Remove All User Levels (by ticker)

Removes all user levels for a specific ticker on a connection.

```
DELETE http://127.0.0.1:{port}/api/connections/{ConnectionId}/user-levels?Ticker=BTCUSDT
```

**Response `200 OK`:**
```json
{ "status": "ok" }
```

---

### Chart Annotations

Chart annotations are the free-form shapes a trader draws on the chart, attached to a `(connectionId, ticker)`. There are four separate lists — trend **`lines`**, **`horizontal-lines`**, **`horizontal-rays`** and **`rays`** (MC-1262: the two-point ray). A shape created via the API is indistinguishable from a hand-drawn one by construction: every write (API and chart sidebar alike) goes through the same annotation service, so an API-created shape appears identically in every chart environment showing that instrument (both the SciChart and TradingView engines read the same rows — the store is per-`(connectionId, ticker)`, not per-engine). A write redraws every already-open chart of that `(connectionId, ticker)` immediately, without reopening. Shapes a trader draws by hand on the TradingView chart (`horizontal_line`, `horizontal_ray`, `trend_line` and `ray` tools) are written back into the same shared store and appear in `GET` exactly like API-created shapes.

> **No per-item identity.** Annotations carry no id — the only handle is the **zero-based index** within its own list. `GET` stamps each item with its `index`; `POST` appends one; `DELETE .../{type}/{index}` removes by that index (out of range → `404`, list unchanged). The primary write is `PUT .../{type}`, a whole-list replace for one type. Because addressing is by index and every edit replaces the list, concurrent editors are **last-writer-wins** (inherent to the id-less model, not a defect) — read immediately before you `PUT` to minimise the window.

`{type}` is one of `lines` / `horizontal-lines` / `horizontal-rays` / `rays`. Geometry by type:

| `{type}` | Item geometry |
|----------|---------------|
| `lines` | `{ "x1": ISO-8601 datetime, "x2": ISO-8601 datetime, "y1": number, "y2": number }` |
| `horizontal-lines` | `{ "y": number }` |
| `horizontal-rays` | `{ "y": number, "x1": ISO-8601 datetime }` |
| `rays` | `{ "x1": ISO-8601 datetime, "x2": ISO-8601 datetime, "y1": number, "y2": number }` — starts at point 1 and goes on through point 2 |

> **Prices are venue prices — in both directions.** The `y` / `y1` / `y2` fields are the instrument's real market price (e.g. `0.2` for ADAUSDT). POST/PUT a venue price and the shape lands on the chart at that price; GET returns the on-screen venue price of every shape, including hand-drawn ones. The conversion (the chart internally scales its price axis per instrument) is done per `(connectionId, ticker)` from that instrument's own price increment. Timestamp fields (`x1` / `x2`) are passed through unchanged.
>
> **Unknown / zero-increment instrument.** The conversion needs the instrument's price increment. If the `Ticker` is not known on the connection, or its price increment is ≤ 0, GET/PUT/POST are rejected with `400 Ticker '{ticker}' not found on connection {connectionId}` — the API never silently falls back to raw axis units.

The `?Ticker=` query parameter is required on **every** annotation route. All routes are subject to the same [connection validation errors](#trading-operations) as trading endpoints.

#### Get Annotations

Returns all four annotation lists for a ticker. Each item carries its geometry plus its zero-based `index` in its own list — the only handle usable for `DELETE .../{type}/{index}`.

```
GET http://127.0.0.1:{port}/api/connections/{ConnectionId}/annotations?Ticker=BTCUSDT
```

**Response `200 OK`:**
```json
{
  "connectionId": 1,
  "ticker": "BTCUSDT",
  "lineAnnotations": [
    { "index": 0, "x1": "2026-04-13T10:00:00", "x2": "2026-04-13T12:00:00", "y1": 95000.0, "y2": 96500.0 }
  ],
  "horizontalLineAnnotations": [
    { "index": 0, "y": 94000.0 }
  ],
  "horizontalRayAnnotations": [
    { "index": 0, "y": 97000.0, "x1": "2026-04-13T11:30:00" }
  ],
  "rayAnnotations": [
    { "index": 0, "x1": "2026-04-13T10:00:00", "x2": "2026-04-13T11:00:00", "y1": 94500.0, "y2": 95200.0 }
  ]
}
```

| List | Item fields |
|------|-------------|
| `lineAnnotations` | `index`, `x1`, `x2` (ISO-8601 datetime), `y1`, `y2` (venue price) |
| `horizontalLineAnnotations` | `index`, `y` (venue price) |
| `horizontalRayAnnotations` | `index`, `y` (venue price), `x1` (ISO-8601 datetime) |
| `rayAnnotations` | `index`, `x1`, `x2` (ISO-8601 datetime), `y1`, `y2` (venue price) |

#### Replace Annotations (whole list, one type)

The primary write: replaces the **entire** list for `{type}` with the posted array. The body is a JSON array of items of that type's geometry (a null / empty body clears the list). This is how a client persists edits — read with `GET`, mutate the array client-side, `PUT` it back.

```
PUT http://127.0.0.1:{port}/api/connections/{ConnectionId}/annotations/{type}?Ticker=BTCUSDT
Content-Type: application/json
```

**Request body** (example for `lines`):
```json
[
  { "x1": "2026-04-13T10:00:00", "x2": "2026-04-13T12:00:00", "y1": 95000.0, "y2": 96500.0 }
]
```

**Response `200 OK`:**
```json
{ "status": "ok" }
```

#### Append Annotation

Appends a single annotation to the `{type}` list. The body is **one item** (not an array) of that type's geometry. Implemented as read-modify-write inside the one action (read the current list, append, replace the whole list) — the list is never cached across requests. The appended item lands at the last index.

```
POST http://127.0.0.1:{port}/api/connections/{ConnectionId}/annotations/{type}?Ticker=BTCUSDT
Content-Type: application/json
```

**Request body** (example for `horizontal-rays`):
```json
{ "y": 97000.0, "x1": "2026-04-13T11:30:00" }
```

**Response `200 OK`:**
```json
{ "status": "ok" }
```

#### Remove Annotation (by index)

Removes the annotation at the given zero-based `{index}` in the `{type}` list. An out-of-range index is a `404` and the stored list is left unchanged. The `index` is the value stamped on each item by `GET`.

```
DELETE http://127.0.0.1:{port}/api/connections/{ConnectionId}/annotations/{type}/{index}?Ticker=BTCUSDT
```

**Response `200 OK`:**
```json
{ "status": "ok" }
```

#### Remove All Annotations

Clears all four annotation lists (lines, horizontal-lines, horizontal-rays, rays) for the `(connectionId, ticker)` in one call — the same action the «clear all shapes» sidebar command performs.

```
DELETE http://127.0.0.1:{port}/api/connections/{ConnectionId}/annotations?Ticker=BTCUSDT
```

**Response `200 OK`:**
```json
{ "status": "ok" }
```

#### Annotation errors

| Condition | HTTP Status | Error message |
|-----------|-------------|---------------|
| Unknown `{type}` | `400` | `Unknown annotation type '{type}'. Allowed values: lines, horizontal-lines, horizontal-rays, rays.` |
| Missing `Ticker` query | `400` | `Query parameter 'Ticker' is required` |
| Unknown ticker or price increment ≤ 0 | `400` | `Ticker '{ticker}' not found on connection {connectionId}` |
| Empty / wrong-shape POST body | `400` | `Request body must be a {type} annotation.` |
| A field of the type is missing in a `POST` body or a `PUT` item (all are required; nothing is stored or replaced) | `400` | `Field 'y2' is required in the request body.` |
| Non-numeric index | `400` | `Invalid annotation index` |
| Index out of range | `404` | `{Type} annotation index {index} not found` |
| Unknown connection | `404` | `Connection {id} not found` |

---

### Custom Notifications

Push your own row into MetaScalp's notification feed (the «Line notifications» window). An injected notification is indistinguishable from a native one except for its event-type label: it shares the same feed, the same 200-row cap, the same ordering, and is delivered live over the WebSocket as `notification_update`. **Every field is optional** — a field you do not send renders as an empty cell. Nothing is persisted (in-memory only). The feed's sound and the settings checkboxes do not apply to an injected row.

#### Inject Notification

```
POST http://127.0.0.1:{port}/api/notifications
Content-Type: application/json
```

**Request body** (all fields optional):

| Field          | Type    | Required | Description |
|----------------|---------|----------|-------------|
| `Time`         | string (ISO-8601) | no | Notification timestamp. Omitted → the request time (server UTC now). |
| `ConnectionId` | integer | no       | When supplied, fills the exchange icon + S/F badge and the exchange/market/colour cells from that connection. Omitted → those cells stay empty. Unknown id → `404`. |
| `Ticker`       | string  | no       | Instrument label. Omitted → empty cell. |
| `EventType`    | string  | no       | Free-text label shown in the Event Type column, verbatim (no fixed enum). Omitted → empty cell. |
| `Size`         | decimal | no       | Size cell. Omitted → empty (null, no sentinel). |
| `Price`        | decimal | no       | Price cell. Omitted → empty (null, no sentinel). |
| `TabName`      | string  | no       | Tab-name cell. Omitted → empty cell. |

**Response `200 OK`:**
```json
{ "status": "ok" }
```

The row is broadcast to subscribed WebSocket clients as a `notification_update` whose `type` is the supplied `EventType` (or, for native notifications, the notification-type name as before).

> **Notifications globally disabled still answers `200`.** This endpoint injects directly into the in-memory feed and its WebSocket broadcast; it does not consult the user's global «show notifications» toggle or the per-type settings checkboxes. A request therefore succeeds (and is delivered to subscribed WS clients) even when the desktop UI would suppress the equivalent native pop-up. Treat delivery as feed-level, not UI-visibility-level.

**Errors:**

| Condition | HTTP Status | Error message |
|-----------|-------------|---------------|
| Unknown `ConnectionId` | `404` | `Connection {id} not found` |

**Example:**
```bash
curl -X POST http://127.0.0.1:17845/api/notifications \
  -H "Content-Type: application/json" \
  -d '{"ConnectionId": 1, "Ticker": "BTCUSDT", "EventType": "My bot signal", "Price": 95000.0, "Size": 0.5}'
```

---

### UI Inventory & Control

Two read-only endpoints describe the whole open interface — every window, its tabs, and the order books and charts inside each — plus standalone chart windows. The tree is rebuilt entirely from the saved layout in the database, never by reading the live on-screen windows (each runs on its own UI thread and cannot be touched from the API). Every field is always present: a value the system does not store, or that only exists at runtime, is reported as `null`, never omitted. The two `PUT` control routes below address one panel by its stable GUID.

> All UI endpoints use **camelCase** field names throughout (responses and request bodies).

#### Get UI State

Returns the whole open UI as `{ "windows": [ ... ], "standaloneCharts": [ ... ] }`. Each window carries its geometry, monitor and tabs; each tab its documents (order books and charts); each document its identity, connection, ticker, link number and docking position, plus kind-specific fields.

```
GET http://127.0.0.1:{port}/api/ui/state
```

**Window fields:**

| Field | Type | Nullable | Description |
|-------|------|----------|-------------|
| `id` | integer | no | Persisted window id. |
| `type` | string | no | Window type (`Workspace` / `MainWorkspace` / `LightWorkspace`). A window has no title and no persisted focus flag — the «title» is a tab concept (`tab.name`) and the «active» signal is `tab.isSelected`. |
| `geometry` | object | no | `{ top, left, width, height, isFullScreen, pinOnTop, isTopBarHidden }`. `pinOnTop` is nullable (tri-state in the model). |
| `monitor` | integer | always null | Would be computed from geometry vs the screen list, but screen enumeration lives in a UI assembly the API does not reference — reported as `null`. |
| `tabs` | array | no | The window's tabs (see below). |
| `isComboChart` | boolean | absent | `true` on a combo chart window («Open combo chart», `POST /api/ui/combo-charts`); absent on every other window. |

**Tab fields:**

| Field | Type | Nullable | Description |
|-------|------|----------|-------------|
| `id` | integer | no | Persisted tab id. |
| `name` | string | yes | Tab name (the «title»). |
| `orderId` | integer | no | Tab ordering index. |
| `isSelected` | boolean | no | Whether this is the active tab in its window (the only persisted «active» signal). |
| `color` | string | yes | Tab colour, when set. |
| `documents` | array | no | The order books and charts on this tab. |

**Document fields (common):**

| Field | Type | Nullable | Description |
|-------|------|----------|-------------|
| `id` | integer | no | Persisted document id. |
| `externalId` | string (GUID) | no | The stable id the docking layout XML joins on (its `ContentId`) — use it for the `PUT /api/ui/documents/{externalId}/...` routes. |
| `kind` | string | no | `orderBook` or `chart`; `aggregatedOrderBook` for an aggregated order book (MC-1128, listed after the tab's other documents). |
| `connectionId` | integer | yes | Owning connection; `null` when the document is not bound to a connection. For an aggregated order book: the connection it trades on («Основная»). |
| `ticker` | string | yes | Instrument label; `null` when unset. |
| `linkNumber` | integer | yes | The link/binding group id read from the runtime binding bus. `null` when the document is not a binding source. |
| `layoutPosition` | object | yes | `{ paneGroupIndex, documentIndex, orientation }` parsed from the tab's AvalonDock layout XML (matched by `externalId` == `ContentId`). `null` for standalone charts and for documents absent from the layout XML. |
| `orderBook` | object | yes | Order-book details (below); `null` when `kind != orderBook`. |
| `chart` | object | yes | Chart details (below); `null` when `kind != chart`. |
| `aggregatedOrderBook` | object | — | **Only on a `kind: "aggregatedOrderBook"` row** (absent from every other row; MC-1128): `{ sourceConnectionIds }` — the merged connections («Биржи») in the order the book shows them; empty = no set chosen yet (the book merges its default set). Such a row also carries `orderBook` (the main connection's instrument); its `id` is the aggregated book's own row id and `ticker` is `null` while the book is empty. |

**Order-book details (`document.orderBook`):**

| Field | Type | Nullable | Description |
|-------|------|----------|-------------|
| `baseAsset` | string | yes | Base asset. |
| `quoteAsset` | string | yes | Quote asset. |
| `priceIncrement` | decimal | no | Price tick size. |
| `sizeIncrement` | decimal | no | Size step. |
| `minSize` | decimal | no | Minimum order size. |
| `maxSize` | decimal | yes | Maximum order size, when defined. |
| `stepPrice` | decimal | yes | Step price, when defined. |
| `state` | string | no | Order-book state (`Open` / `Closing`). |
| `isTradingAllowed` | boolean | no | Whether trading is enabled on this book. |
| `pinMarketType` | boolean | no | Whether the market type is pinned. |
| `zoomIndex` | integer | yes | The order-book zoom (aggregation) index, resolved from the persisted order-book settings set. `null` only when the document has no connection/ticker or no settings row exists. This is **not** the market-data per-WS-subscription `zoomIndex`. |

**Chart details (`document.chart`):**

| Field | Type | Nullable | Description |
|-------|------|----------|-------------|
| `timeFrame` | string | no | Chart time frame enum name (`None`, `M1`, …). |
| `engine` | string | no | Chart engine: `Regular` or `TradingView`. |
| `xVisibleRangeDiff` | integer | no | Visible x-range span. |
| `pinMarketType` | boolean | no | Whether the market type is pinned. |
| `geometry` | object | yes | Own window geometry for standalone charts; `null` for charts docked inside a tab. |

`standaloneCharts` is a top-level array of chart documents (same document shape) for chart windows not attached to any tab; each includes its own `chart.geometry` and never appears under a tab.

**«Trades» windows (MC-704, MET-2229).** `userTrades` keeps its `{ id, isOpen, geometry }` shape and describes
the open «Trades» window (`id` 0 and `isOpen: false` when none is open; for a docked window `geometry`
is its stored rect, not where it floats on screen — the open response carries where it landed). `userTradesWindows` lists
every open one, oldest first, each `{ id, externalId, tabId }` — `tabId` is the workspace tab it is docked
in, `null` for a standalone window. Since MET-2229 there is one «Trades» window (a terminal upgraded from a
multi-window build may still restore several; `userTrades` is then the newest); a closed window keeps its row
and id but is not listed until it is opened again.

**The newer windows (MC-1127).** Added keys, existing ones unchanged:

| Key | Type | Description |
|---|---|---|
| `positionsWindows`, `ordersWindows`, `densityTasksWindows` | array | The open «Positions» / «Orders» / «Automated trading» window(s), each a *panel window* `{ id, type, isOpen, geometry, docked, dockedWindowId, dockedTabId, connectionId, ticker }`. `id` is the one the open / close / activate / `GET ?windowType=` routes take; a closed window is not listed. |
| `timeAndSalesWindows` | array | Every open trade tape (panel windows); `connectionId` / `ticker` are its instrument, `null` for an empty tape. |
| `densityMap`, `liquidations`, `largeTrades`, `arbitrageScreener`, `twapScreener` | object | The one-per-app Analytics windows (panel windows): `id` is the window's row; `isOpen` is `true` while it is shown, on its own or docked in a workspace tab. `null` if the family could not be read. |
| `messenger` | object | The Messenger (panel window): `id` is its own window's id, or its chat row's id when docked in a tab; with none open `id` is `0` and `isOpen` `false`. |

Every window that can dock into a workspace tab carries `docked` and, when docked, `dockedWindowId` / `dockedTabId` (else
`null`): the keys above and, added to their objects, `lineNotifications`, `finres`, `userTrades`, `userTradesWindows`,
`listing`, `watchlists` and `screeners`. Each `userTradesWindows` row also carries `showFilterBar` — the window's «Show
filters in the window» checkbox, read only.

#### Get One Window

Returns exactly the same single-window object as that window's entry in `/api/ui/state` — same geometry, tabs and documents.

```
GET http://127.0.0.1:{port}/api/ui/windows/{windowId}
```

Optional `?windowType=` (`chart`, `tradingViewChart`, `watchlist`, `screener`, `userTrades`) resolves the id
within that surface — the address `POST /api/ui/windows` returned. The response is then
`{ id, type, document | watchlist | screener | userTrades }`; for `userTrades` the block is
`{ id, externalId, tabId }`.

**Errors:**

| Condition | HTTP Status | Error message |
|-----------|-------------|---------------|
| Non-numeric `windowId` | `400` | `Invalid window ID` |
| Unknown window | `404` | `Window {id} not found` |

#### Open an Aggregated Order Book

Adds an aggregated order book («Агрегированный стакан»: one ladder that merges the books of one coin from several connections) to a workspace tab — what the «+» menu item does in that tab, in a docking or a light workspace window (the tab is selected first). With `connectionId` + `ticker` the book takes that coin through its own instrument picker, and with `sourceConnectionIds` the set and order its «Биржи» list would apply. Without a coin the book stays empty until a ticker is set. No order is placed. (MC-1128)

```
POST http://127.0.0.1:{port}/api/ui/aggregated-order-books
Content-Type: application/json

{ "tabId": 1, "connectionId": 1, "ticker": "ETHUSDT", "sourceConnectionIds": [3, 1, 2] }
```

| Field | Type | Required | Description |
|-------|------|----------|-------------|
| `tabId` | integer | yes | A workspace or light-workspace tab id from `GET /api/ui/state`. |
| `connectionId` | integer | with `ticker` | The connection the book trades on («Основная»). |
| `ticker` | string | with `connectionId` | The coin on that connection, found by search. |
| `sourceConnectionIds` | integer[] | no (needs the coin) | The merged connections in the order the book shows them; only connections the book's list offers for the coin. The main connection is always merged (put in front when missing; an empty list = the main alone). Omitted = the default set. |

**Response `200 OK`:** `{ "status": "ok", "externalId", "id", "kind": "aggregatedOrderBook", "tabId", "connectionId", "ticker", "sourceConnectionIds" }`; `warning` is added when the book was added but a later step did not land in time.

| Condition | HTTP Status | Error message |
|-----------|-------------|---------------|
| Missing `tabId` | `400` | `tabId is required: ...` |
| `connectionId` without `ticker` / the reverse | `400` | `ticker is required with connectionId: ...` / `connectionId is required with ticker: ...` |
| `sourceConnectionIds` without the coin | `400` | `sourceConnectionIds needs connectionId and ticker: ...` |
| Unknown field | `400` | `Unknown field '...' in request body.` |
| Ticker not on the connection | `400` | `ticker: '{ticker}' not found on connection {id}` |
| A source the book does not offer for the coin | `400` | `sourceConnectionIds: connection {id} ... Allowed for {ticker}: ...` |
| No window holds the tab | `404` | `Tab {tabId} not found` |

Everything is checked before the book is added: nothing changes on an error.

#### Set an Aggregated Order Book's Exchanges

```
PUT http://127.0.0.1:{port}/api/ui/aggregated-order-books/{externalId}/sources
Content-Type: application/json

{ "sourceConnectionIds": [5, 2, 1, 4], "mainConnectionId": 2 }
```

Changes the merged connections («Биржи»: set and order) and/or the connection the open book trades on («Основная»). The open book applies it at once, as closing its own exchange list does, and keeps it after a restart. A new main connection is what the list's «Основная» radio does: the book switches to that connection's instrument of the same coin. No order is placed.

| Field | Type | Required | Description |
|-------|------|----------|-------------|
| `sourceConnectionIds` | integer[] | no | The merged connections in the order to show them; becomes the book's own order. The main connection is always merged. Omitted = keep. |
| `mainConnectionId` | integer | no | The connection to trade on: an open connection that lists the coin; one of `sourceConnectionIds` when both are given. Omitted = keep. |

**Response `200 OK`:** the book after the change, same shape as the open route.

| Condition | HTTP Status | Error message |
|-----------|-------------|---------------|
| Non-GUID id | `400` | `Invalid document ID` |
| Empty body | `400` | `Request body must set 'sourceConnectionIds' and/or 'mainConnectionId'.` |
| Book without a ticker | `400` | `The aggregated order book has no ticker yet: ...` |
| A connection the book does not offer | `400` | `sourceConnectionIds: connection {id} ...` / `mainConnectionId: connection {id} ...` |
| Main not in the given list | `400` | `mainConnectionId: connection {id} must be one of sourceConnectionIds ...` |
| Not an open aggregated book | `404` | `Aggregated order book {externalId} not found` |

The book's ticker and link group change through `PUT /api/ui/documents/{externalId}/ticker` and `.../link-number`: since MC-1128 both work on an open aggregated book (they answered `404` for it before), through its own instrument picker and its own link menu (it follows its group at once).

#### Set Link Number

Sets the link (binding-group) number of one addressed panel — the same `linkNumber` reported by `GET /api/ui/state`. `{externalId}` is the document's GUID.

```
PUT http://127.0.0.1:{port}/api/ui/documents/{externalId}/link-number
Content-Type: application/json
```

**Request body:**
```json
{ "linkNumber": 3 }
```

| Field | Type | Required | Description |
|-------|------|----------|-------------|
| `linkNumber` | integer | yes | Binding-group id: `1` = active window, `2`–`500` = a user link, `9999` = cancel link. Must be positive. The screen shows one less for a user link: `5` is «Link 004». |

An open order book or chart takes the number through its own link menu (since MET-2848): it shows the number and follows its group at once. As after a pick in that menu, it takes the ticker of the group's order book that was created first (the first chart, when the group has no order book). The document itself counts too: when it is the first one, it keeps its own ticker, and the group moves together from the next ticker change. A document that has not loaded yet gets the link when it loads. Changes the link of only the addressed document.

**Response `200 OK`:**
```json
{ "status": "ok" }
```

**Errors:**

| Condition | HTTP Status | Error message |
|-----------|-------------|---------------|
| Non-GUID `externalId` | `400` | `Invalid document ID` |
| Missing `linkNumber` | `400` | `Request body must set 'linkNumber'.` |
| `linkNumber` outside 1-500 and not 9999 (9999 removes the document's link, as the link menu's cancel item does) | `400` | `linkNumber must be a binding-group id 1-500, or 9999 to cancel the link.` |
| Unknown document | `404` | `Document {externalId} not found` |
| The open document did not take the number (it keeps its link) | `400` | `Document {externalId} did not take link number {linkNumber}; it keeps its link` |

#### Re-ticker a Panel

Re-points one addressed panel (order book or chart) to a different market, exactly as the user's own pick in the panel's header does. It works for **any open panel**: one in no link group, an empty one (no instrument yet — give `connectionId`), and a linked one. A panel in a link group moves its **whole group** with it (every book and chart of that link number), as a manual pick does, and the tab holding it takes the new ticker when the tab is named after the old one (a combo tab, `SOLUSDT` or `SOLUSDT / BTCUSDT`; a tab the user named keeps its name). The link number itself never changes. Unlike `POST /api/change-ticker` you address the panel, not the group. `{externalId}` is the document's GUID (from `GET /api/ui/state`).

```
PUT http://127.0.0.1:{port}/api/ui/documents/{externalId}/ticker
Content-Type: application/json
```

**Request body:**
```json
{ "ticker": "ETHUSDT", "connectionId": 77 }
```

| Field | Type | Required | Description |
|-------|------|----------|-------------|
| `ticker` | string | yes | The instrument to switch the panel to. |
| `connectionId` | integer | no | Target connection. Omit to keep the panel's current connection (a plain re-ticker on the same venue). Required for an empty panel, which has none yet. |

Asynchronous with respect to the UI thread: the API resolves the document and the ticker (by search on the connection), then hands the pick to that panel's own instrument picker on its own window dispatcher; the visible change, the link-group follow and the persistence happen inside the terminal. Read `GET /api/ui/state` to see the panel's new ticker. Since MC-1086 (before it, only a panel in a link group took the change, and its group's charts stayed on the old ticker).

**Response `200 OK`:**
```json
{ "status": "ok" }
```

**Errors:**

| Condition | HTTP Status | Error message |
|-----------|-------------|---------------|
| Non-GUID `externalId` | `400` | `Invalid document ID` |
| Missing `ticker` | `400` | `Request body must set 'ticker'.` |
| No connection to inherit | `400` | `connectionId is required: the document has no current connection to inherit.` |
| Ticker not found on the connection | `400` | `Ticker '{ticker}' not found on connection {connectionId}` |
| The open panel did not take the ticker (its picker found no such instrument; it keeps the one it shows) | `400` | `Document {externalId} did not take ticker '{ticker}' on connection {connectionId}` |
| Unknown document | `404` | `Document {externalId} not found` |

#### Change a Chart's Timeframe

Switches one open chart (SciChart or TradingView, a combo chart's slot too) to another timeframe, as the user does on the chart. `{externalId}` is the chart document's GUID from `GET /api/ui/state`.

```
PUT http://127.0.0.1:{port}/api/ui/documents/{externalId}/timeframe
Content-Type: application/json

{ "timeFrame": "M15" }
```

`timeFrame` is `S1` … `D1` (or `1s` … `1d`, or seconds). **Response `200 OK`:** `{ "status": "ok", "chart": { … } }`, `chart` as the next route gives it.

#### Get / Update One Chart

```
GET http://127.0.0.1:{port}/api/ui/documents/{externalId}/chart
PUT http://127.0.0.1:{port}/api/ui/documents/{externalId}/chart
```

**Response `200 OK` of `GET`:**
```json
{
  "engine": "TradingView",
  "connectionId": 1,
  "ticker": "BTCUSDT",
  "timeFrame": "M15",
  "autoLevels": true,
  "showTrades": true,
  "showOrders": true,
  "showSignalUserLevels": true,
  "showSideToolbar": false,
  "showOpenInterest": null,
  "levels": {
    "swingHighs": [ { "price": 65800.0, "time": "2026-12-22T08:15:00+00:00" } ],
    "swingLows": [ { "price": 64200.0, "time": "2026-12-22T05:45:00+00:00" } ],
    "dayHigh": 66100.0,
    "dayLow": 63900.0
  }
}
```

| Field | Type | Description |
|-------|------|-------------|
| `engine` | string | `Regular` (SciChart) or `TradingView` |
| `timeFrame` | string | `S1` … `D1` |
| `autoLevels` | boolean | The automatic levels (swing levels, day high / low) are drawn |
| `showTrades`, `showOrders` | boolean | The user's trades; the user's orders and position |
| `showSignalUserLevels`, `showSideToolbar` | boolean? | Signal and user levels; TradingView's side toolbar. `null` on a SciChart chart |
| `showOpenInterest` | boolean? | The open-interest series is shown (its «eye»); `null` when the chart has no open-interest pane, or a TradingView page did not answer |
| `levels` | object? | The levels auto levels draws now, in venue prices; a swing level's `time` is the candle it starts at (UTC). `null` when auto levels are off or a TradingView page did not answer |

`PUT` takes at least one of `autoLevels`, `showTrades`, `showOrders`, `showSignalUserLevels`, `showSideToolbar`, `showOpenInterest` (booleans); only the fields given are applied, each as its hotkey does. `autoLevels` and `showOpenInterest` belong to this chart; `showTrades`, `showOrders`, `showSignalUserLevels` and `showSideToolbar` belong to its instrument, so other charts of it follow. `showSignalUserLevels` and `showSideToolbar` exist on TradingView charts only. It answers `{ "status": "ok", "chart": { … } }`.

#### Get TradingView Drawings and Indicators

```
GET http://127.0.0.1:{port}/api/ui/documents/{externalId}/chart/tradingview-objects
```

The drawings the user made with TradingView's own tools and the indicators of one TradingView chart. Read only; the terminal's stored drawings are the [annotation routes](#chart-annotations).

```json
{
  "externalId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "drawings": [
    { "id": "a1B2c3", "type": "trend_line", "points": [ { "price": 64200.0, "time": "2026-12-22T05:45:00+00:00" }, { "price": 65800.0, "time": "2026-12-22T08:15:00+00:00" } ], "text": null }
  ],
  "indicators": [
    { "id": "d4E5f6", "name": "Moving Average", "visible": true, "inputs": { "in_0": 9 } }
  ]
}
```

**Errors of the chart routes:**

| Condition | HTTP Status |
|-----------|-------------|
| Non-GUID `externalId`; a document that is not a chart; a chart with no instrument yet | `400` |
| Missing / unknown `timeFrame`; a `PUT` with no switch or an unknown field | `400` |
| A switch or read the chart does not have (the TradingView switches and drawings on a SciChart chart, `showOpenInterest` without an open-interest pane), nothing changed | `400` |
| Unknown document | `404` |
| The chart is not open on screen (its tab was not shown since the start: `POST /api/ui/tabs/{tabId}/activate`, then retry), or a TradingView page did not answer the drawings read | `409` |

#### Window addressing

The three window lifecycle routes below address a window by **`{windowId}` *plus* `windowType`**.
Window ids are **per-surface, not global**: a workspace, a chart, a screener and a watchlist can all be
id `1`, so the body's `windowType` is what routes the id to the correct window.

`windowType` is one of: `workspace`, `lightWorkspace`, `chart`, `tradingViewChart`, `watchlist`,
`screener`, `lineNotifications`, `finres`, `userTrades`, `listing`, and since MC-1127 `positions`, `orders`, `densityTasks`, `timeAndSales`, `densityMap`, `liquidations`, `largeTrades`, `arbitrageScreener`, `twapScreener`, `messenger`.

**Changed in MC-1127:** activate on a window docked in a workspace tab («Positions», «Orders», the tape, the Analytics
windows, the Messenger, `finres`, `lineNotifications`, `listing`, `watchlist`, `screener`) selects its tab, raises its
workspace and answers `200` (before, `404`). Close works on them, own window or docked, with the id `/api/ui/state` reports.

The three **singleton** surfaces (`lineNotifications`, `finres`, `listing`) ignore the
path id entirely — each has one fixed row. `userTrades` takes the path id (MC-704): its `windowId`
addresses the «Trades» window. Since MET-2229 there is one «Trades» window: a closed one keeps its id, and the
next open brings it back.

#### Open a Window

Opens ONE terminal window of the requested type at an explicit position and size, on an explicit
monitor. **Geometry is entirely optional**: omit `top` / `left` / `height` / `width` and the window
lands exactly where it lands today for that type — including MetaScalp's open-at-the-cursor placement
where the app does that today. A supplied rect is **clamped** to fit the target monitor. Position is in
virtual-desktop coordinates; `monitor` (0-based) selects the screen.

```
POST http://127.0.0.1:{port}/api/ui/windows
Content-Type: application/json
```

| Field | Type | Required | Description |
|---|---|---|---|
| `windowType` | string | yes | One of the types above. |
| `top` | number | no | Virtual-desktop Y. Omit for today's default placement. |
| `left` | number | no | Virtual-desktop X. Omit for today's default placement. |
| `height` | number | no | Window height. Omit for the type's default. |
| `width` | number | no | Window width. Omit for the type's default. |
| `monitor` | integer | no | 0-based target screen. Omit to place by virtual-desktop coordinate. |
| `templateId` | integer | no | **Screener only.** Open the screener already showing this saved template's filters and rows. Omit for today's Default view. The synthetic Default (`-1`) is accepted. Ignored for any non-screener `windowType`. |
| `connectionId` | integer | no | **`chart` / `tradingViewChart` / `timeAndSales` (MC-1127) only, with `ticker`.** The connection (`GET /api/connections`) the chart opens on. Omit both for today's empty chart. |
| `ticker` | string | no | **`chart` / `tradingViewChart` / `timeAndSales` (MC-1127) only, with `connectionId`.** The instrument the chart opens on, found by search on that connection (`ETH` finds `ETHUSDT`). One call gives a chart with candles; no empty chart to switch afterwards. |

**Response `200 OK`:** `{ windowId, windowType, top, left, height, width }` — where the window
*actually* landed (post-clamp). For the three singleton types `windowId` is `null`: each has a single
fixed row (id `1`, which would collide with the main workspace) and its close/activate routes ignore
the id, so there is no addressable per-surface id to return.

> **`userTrades` (changed in MC-704, MET-2229).** Opens THE «Trades» window — the window the toolbar
> «Trades» button opens. There is one: while it is open, a call brings it to the front where it is (supplied
> geometry is ignored) and returns the same `windowId`; a window closed earlier comes back with the user's last
> size, position, columns, sort and filters (supplied geometry places it); only the very first call creates it
> (at the cursor when geometry is omitted). `windowId` is that window's id (it was `null` while «Your trades»
> was a singleton); pass it to close / activate and to `GET /api/ui/windows/{windowId}?windowType=userTrades`.
> The former standalone «Your trades» window no longer exists.

> **The newer windows (MC-1127).** `positions` («Positions»), `orders` («Orders»), `densityTasks` («Automated
> trading»), `densityMap`, `liquidations`, `largeTrades`, `arbitrageScreener`, `twapScreener` and `messenger` each open
> exactly what their menu item opens, one window per kind: while it is shown (own window or docked) a call brings it to the
> front and returns its `windowId`; a closed one comes back where the user left it (a supplied geometry places it).
> `timeAndSales` opens an empty tape, or with `connectionId` + `ticker` the tape of that instrument (one tape per
> instrument). A Messenger turned off in the terminal answers `400` with the reason. None of these trades.

> **Opening the screener on a template.** For `windowType: "screener"` a supplied `templateId` is
> threaded onto the window so it loads that template exactly as picking it by hand would; because the
> choice is persisted with the window, it also becomes the window's template on the next launch.
> Omitting `templateId` is bit-for-bit today's behaviour.

> **Opening a chart on an instrument (MC-1086).** `{"windowType": "chart", "connectionId": 2, "ticker": "ETHUSDT"}`
> opens one chart window already showing ETHUSDT of connection 2, with candles - the same chart the screener's
> «open chart» adds. Without `connectionId` + `ticker` the chart opens empty, bit-for-bit as before; to switch a chart or
> book that is already open use `PUT /api/ui/documents/{externalId}/ticker`.

**Errors:** malformed body → `400 Malformed request body.`; missing `windowType` → `400` with the
supported list; an unknown or unsupported-standalone type (e.g. `settings`, which opens on a page through
`POST /api/ui/settings-window`, or the full-screen chart, which needs an existing chart) → `400` naming the supported list; an unknown screener
`templateId` → `404 Screener template {templateId} not found`. `connectionId` or `ticker` alone → `400 Give 'connectionId' and 'ticker' together.`; either on a type other than `chart` / `tradingViewChart` → `400` (an order book on a connection opens with `POST /api/combo` and `connections`); a ticker not found on the connection → `400 Ticker '{ticker}' not found on connection {connectionId}`. All validated **before** any window opens.

```bash
curl -X POST http://127.0.0.1:17845/api/ui/windows \
  -H "Content-Type: application/json" \
  -d '{"windowType": "watchlist", "top": 100, "left": 200, "height": 450, "width": 300, "monitor": 0}'
```

#### Close a Window

Closes ONE terminal window through the app's **own** close path (the same path a manual ✕ uses, so it
inherits today's close-confirmation-popup behaviour). `finres` is **hidden** rather than destroyed,
matching its manual toggle.

```
POST http://127.0.0.1:{port}/api/ui/windows/{windowId}/close
Content-Type: application/json
```

| Field | Type | Required | Description |
|---|---|---|---|
| `windowType` | string | yes | One of the types above. |

**Response `200 OK`:** `{ windowType, windowId, closed, outcome }`.

With "Show confirmation popup when closing windows, tabs and updating the terminal" on, a `workspace`,
`lightWorkspace` or `watchlist` window asks the user first and the call waits for the answer. "Yes" →
`closed: true`; "No" → `closed: false`, `outcome: 3`, and the window stays open. Another close of the same
window while the question is on screen answers `closed: false` at once.

> **The main workspace can never be closed through the API** — it would quit the terminal. A `windowId`
> that resolves to the main workspace → `400 The main workspace cannot be closed through the API.`

**Errors:** non-numeric `{windowId}` → `400 Invalid window ID`; malformed body →
`400 Malformed request body.`; missing / unknown / unsupported `windowType` → `400` naming the
supported list; unknown window id → `404`. All validated **before** any window is closed.

#### Activate a Window

Brings ONE terminal window to the front on its own window thread. Same id-addressing as close.

```
POST http://127.0.0.1:{port}/api/ui/windows/{windowId}/activate
Content-Type: application/json
```

| Field | Type | Required | Description |
|---|---|---|---|
| `windowType` | string | yes | One of the types above. |

**Response `200 OK`:** `{ windowType, windowId, activated, outcome }`.

**Errors:** non-numeric `{windowId}` → `400 Invalid window ID`; malformed body → `400`; missing /
unknown / unsupported `windowType` → `400` naming the supported list; the main workspace → `400`;
unknown window id → `404`.

#### Close a Tab

Closes the ONE tab addressed by `{tabId}` through the app's **own** tab-close path (the same teardown
the tab's own ✕ runs — every document in the tab is torn down and its DB rows deleted). `{tabId}` is
the `id` a tab carries under `GET /api/ui/state` (Window → Tab). Tab ids are **globally unique**, so no
window type is needed: the id alone addresses the tab, and the window it belongs to and its sibling tabs
stay open.

```
POST http://127.0.0.1:{port}/api/ui/tabs/{tabId}/close
```

**No request body is required** (an empty body or `{}` is accepted; a malformed body or an unknown
property → `400`).

**Response `200 OK`:** `{ tabId, closed, outcome }`.

> **Unlike a hand-close, the API path raises NO confirmation prompt** (a modal would block the HTTP
> response); the interactive prompt — and its «Show a warning when closing windows and tabs» setting —
> is unchanged.

> **A window's ONLY tab cannot be closed** → `400` with a message (it would leave an empty workspace);
> there is no silent no-op.

**Errors:** non-numeric `{tabId}` → `400 Invalid tab ID`; malformed body / unknown body property →
`400`; an id no open window hosts → `404 Tab {tabId} not found.` All validated **before** any tab is
closed.

```bash
curl -X POST http://127.0.0.1:17845/api/ui/tabs/42/close
```

#### Activate a Tab

Makes the tab addressed by `{tabId}` the selected one in its window, by driving the SAME header
selection a user's tab click drives (which also persists it). Same id-addressing as close; no request
body is required. Idempotent when the tab is already selected.

```
POST http://127.0.0.1:{port}/api/ui/tabs/{tabId}/activate
```

**Response `200 OK`:** `{ tabId, activated, outcome }`.

**Errors:** non-numeric `{tabId}` → `400 Invalid tab ID`; malformed body / unknown body property →
`400`; an id no open window hosts → `404 Tab {tabId} not found.`

```bash
curl -X POST http://127.0.0.1:17845/api/ui/tabs/42/activate
```

#### Still-deferred UI lifecycle routes

Opening/closing an individual **panel** (a single order book or chart inside a tab) is still not
available. Whole-window lifecycle and per-**tab** close/activate ARE available (see above); only the
panel-level routes below remain deferred — faking them by writing the database directly would diverge
the on-screen layout from the saved model. These routes do **not** exist:

| Route | Intent |
|-------|--------|
| `POST /api/ui/windows/{windowId}/order-books` | Open an order book in a window's active tab |
| `POST /api/ui/windows/{windowId}/charts` | Open a chart in a window's active tab |
| `DELETE /api/ui/documents/{externalId}` | Close one addressed panel |

---

### Quick Layout, Combo Chart, Replay

Three terminal actions over the API, each doing what its button does: the «+» menu's **quick layout** (a tab of N×M empty order books, optionally a linked chart per book), the order book's **«Open combo chart»** (one window with 4 charts of one coin) and the order book's **History replay** (a recorded period played over an open book with its player bar). Nothing here places, moves or cancels an order; a replay's paper trading is not reachable through the API. Every field is checked before anything opens; an unknown body field is `400`. Times are Unix milliseconds or ISO 8601 (UTC unless a zone is named). Field names are camelCase, as on the other UI routes.

#### Open a Quick Layout

Opens what the «+» menu's quick layout opens: a tab with a grid of empty order books, each with its own linked chart when `withCharts` is on.

```
POST http://127.0.0.1:{port}/api/ui/quick-layouts
Content-Type: application/json
```

**Request body:**
```json
{ "rows": 2, "columns": 3, "withCharts": true, "windowId": 12, "tabName": "Scalp" }
```

| Field | Type | Required | Description |
|-------|------|----------|-------------|
| `rows` | integer | yes | 1–4, the picker's rows. |
| `columns` | integer | yes | 1–20, the picker's columns. |
| `withCharts` | boolean | no | Each book with its own linked chart. Omitted → the saved «With charts» choice of the picker; the route never changes that saved value. |
| `windowId` | integer | no | An open workspace window (`GET /api/ui/state`): the grid becomes a new tab there. Omitted → a new workspace window, placed and sized as the menu's «new window» item does. |
| `tabName` | string | no | Omitted → the menu's name (`Tab N`). |

**Response `200 OK`:**
```json
{
  "windowId": 12, "tabId": 345, "tabName": "Scalp", "newWindow": false,
  "rows": 2, "columns": 3, "withCharts": true,
  "cells": [
    { "row": 0, "column": 0, "orderBook": "5b0c6f0e-…", "chart": "a1d2e3f4-…" }
  ]
}
```

`cells` are in grid order (row by row, 0-based); `orderBook` and `chart` are document `externalId`s (`chart` is `null` without charts). Fill a book with [`PUT /api/ui/documents/{externalId}/ticker`](#re-ticker-a-panel); its linked chart follows.

**Errors:**

| Condition | HTTP Status | Error message |
|-----------|-------------|---------------|
| `rows` missing or out of 1–4 | `400` | `'rows' is required: 1 to 4, the quick-layout picker's rows.` (with `field` and `limits`) |
| `columns` missing or out of 1–20 | `400` | `'columns' is required: 1 to 20, the quick-layout picker's columns.` (with `field` and `limits`) |
| Empty `tabName` | `400` | `'tabName' must not be empty; omit it for the menu's name.` |
| `windowId` is not an open workspace window | `404` | `Workspace window {windowId} is not open. Omit 'windowId' for a new window; GET /api/ui/state lists the windows.` |

#### Open a Combo Chart

Opens what the order book's «Open combo chart» button opens: one window, one tab named after the ticker, 4 charts on their remembered timeframes, at the remembered size. `GET /api/ui/state` marks the window with `isComboChart: true`.

```
POST http://127.0.0.1:{port}/api/ui/combo-charts
Content-Type: application/json
```

**Request body:**
```json
{ "connectionId": 1, "ticker": "BTCUSDT" }
```

| Field | Type | Required | Description |
|-------|------|----------|-------------|
| `connectionId` | integer | yes | An open connection (`GET /api/connections`). |
| `ticker` | string | yes | The instrument, found by search on the connection. |

**Response `200 OK`:** `{ windowId, tabId, connectionId, ticker, charts[] }` — `charts` are the 4 charts' `externalId`s in slot order.

**Errors:**

| Condition | HTTP Status | Error message |
|-----------|-------------|---------------|
| Missing `connectionId` | `400` | `'connectionId' is required (GET /api/connections lists them).` |
| Missing `ticker` | `400` | `'ticker' is required, e.g. BTCUSDT.` |
| Ticker not found on the connection | `400` | `Ticker '{ticker}' not found on connection {connectionId}` |
| Connection not open | `404` | `Connection {connectionId} not found` |

#### Replay Availability

Is the market recorded by the order book replay, and which periods are recorded — what the replay picker shows.

```
GET http://127.0.0.1:{port}/api/connections/{connectionId}/replay/availability?Ticker=BTCUSDT&From=…&To=…
```

| Parameter | Type | Required | Description |
|-----------|------|----------|-------------|
| `Ticker` | string | yes | The instrument, found by search on the connection. |
| `From` | string | no | Range start: Unix milliseconds or ISO 8601. |
| `To` | string | no | Range end, same format. Omitted `From` / `To`: the last 31 days up to now; at most 93 days. |

**Response `200 OK` (a recorded market):**
```json
{
  "connectionId": 1, "ticker": "BTCUSDT", "supported": true,
  "from": 1764000000000, "to": 1766678400000,
  "minLengthMs": 60000, "maxLengthMs": 86400000,
  "speeds": [0.25, 0.5, 1, 2, 4, 10],
  "hours": [1766570400000, 1766574000000],
  "periods": [ { "from": 1766570400000, "to": 1766577600000 } ]
}
```

`hours` are the starts of the recorded hours the replay picker offers, `periods` the runs of consecutive recorded hours `{ from, to }`, never past now. `minLengthMs` / `maxLengthMs` are the shortest and the longest replay, `speeds` the player bar's speeds. A market the replay does not record: `{ connectionId, ticker, supported: false, reason }`.

**Errors:** no `Ticker`, a bad time or range, an unknown ticker → `400`; a connection that is not open → `404`; the replay service unreachable → `502` with the picker's line `Recorded days unavailable: …`.

#### Start a Replay

Does what the replay picker's Play does on one open order book: the book shows the replay with its player bar (a replay already shown there is replaced). `{externalId}` is the order book's GUID (from `GET /api/ui/state` or a quick layout's `cells`).

```
POST http://127.0.0.1:{port}/api/ui/documents/{externalId}/replay
Content-Type: application/json
```

**Request body:**
```json
{ "from": 1766570400000, "to": 1766574000000, "speed": 1, "autoPlay": true }
```

| Field | Type | Required | Description |
|-------|------|----------|-------------|
| `from` | string / integer | yes | Period start: Unix milliseconds or ISO 8601. |
| `to` | string / integer | yes | Period end: 1 minute to 24 hours after `from`, not in the future. |
| `speed` | number | no | One of `0.25, 0.5, 1, 2, 4, 10` (default 1). |
| `autoPlay` | boolean | no | Default `true` = it plays once downloaded; `false` = paused at the start. |

**Response `200 OK`:** the replay state (see [Replay Status](#replay-status)).

**Errors:** a bad field → `400` with `field` (and `allowed` for `speed`); a chart, or a book without the History button (no ticker, a market the replay does not record) → `400`; a period with no recorded hour → `400` `Nothing recorded in this range`; an unknown document → `404`; a book on a tab not shown yet → `404` (activate its tab with [`POST /api/ui/tabs/{tabId}/activate`](#activate-a-tab)).

#### Replay Status

The replay state, as its player bar shows it (it follows clicks on the bar too).

```
GET http://127.0.0.1:{port}/api/ui/documents/{externalId}/replay
```

**Response `200 OK`:**
```json
{ "state": "playing", "reason": null, "time": 1766571234000, "speed": 1, "from": 1766570400000, "to": 1766574000000, "progress": 1 }
```

| Field | Type | Description |
|-------|------|-------------|
| `state` | string | `loading` (downloading; `progress` 0–1), `playing`, `paused`, `ended` (paused at the end), `failed`. |
| `reason` | string? | On `failed`: the bar's line, e.g. `Nothing recorded in this range` or `Replay failed: …`; otherwise `null`. |
| `time` | integer | The replay clock, Unix milliseconds. |
| `speed` | number | The current speed. |
| `from` / `to` | integer | The period, Unix milliseconds. |
| `progress` | number | Download progress, 0–1. |

**Errors (the same on status, control and stop):** no replay on that book → `409`; an unknown document or a book not shown → `404`; a chart → `400`.

#### Control a Replay

The player bar's play / pause button, its speed menu and a click on its strip.

```
POST http://127.0.0.1:{port}/api/ui/documents/{externalId}/replay/control
Content-Type: application/json
```

**Request body** (any of them, at least one):
```json
{ "playing": true, "speed": 2, "seek": 1766572000000 }
```

| Field | Type | Required | Description |
|-------|------|----------|-------------|
| `playing` | boolean | no | `true` = play, `false` = pause. |
| `speed` | number | no | One of `0.25, 0.5, 1, 2, 4, 10`. |
| `seek` | string / integer | no | A moment inside the period: Unix milliseconds or ISO 8601. |

**Response `200 OK`:** the replay state after the change. While the period still downloads the bar takes no command: `409` with the state in `replay`.

#### Stop a Replay

The bar's close button: the bar is gone, the replay is freed and the book shows the live market again. No request body.

```
POST http://127.0.0.1:{port}/api/ui/documents/{externalId}/replay/stop
```

**Response `200 OK`:**
```json
{ "stopped": true, "externalId": "5b0c6f0e-…" }
```

---

### Workspace Layouts, Tabs, Windows, Docking

The workspace over the API, each route doing what its click does (MC-1264): Settings → General «Layouts» (save, apply, delete a workspace layout), the «+» menu's new tab and add items, tab rename / colour / reorder / duplicate, window placement and duplicate, float / dock / move of a book or chart, Settings opened on a page, and «What's new». The page's confirmations are not asked: the caller asked for the action. Every field is checked before anything changes; an unknown body field is `400`; the client never receives raw exception text. Nothing here places, moves or cancels an order. Window, tab and document ids come from [`GET /api/ui/state`](#get-ui-state). Field names are camelCase, as on the other UI routes.

#### List Workspace Layouts

```
GET http://127.0.0.1:{port}/api/workspace-layouts
```

**Response `200 OK`:** `{ "layouts": [ { "id": 3, "name": "Morning", "savedAt": "…" } ] }` — the rows of Settings → General «Layouts».

#### Save a Workspace Layout

Saves the current workspace (all windows, tabs, books and charts) under a name.

```
POST http://127.0.0.1:{port}/api/workspace-layouts
```

```json
{ "name": "Morning", "overwrite": false }
```

| Field | Type | Required | Description |
|-------|------|----------|-------------|
| `name` | string | yes | 1–100 characters (trimmed), as the page's name box takes. |
| `overwrite` | boolean | no | `true` = replace a layout of the same name (case-insensitive); the page asks the same. |

**Response `200 OK`:** `{ id, name, savedAt, overwritten }`.

| Condition | HTTP Status | Error message |
|-----------|-------------|---------------|
| `name` missing, blank or longer than 100 | `400` | `'name' is required: 1 to 100 characters, as the page's name box takes.` (with `field: "name"`) |
| A layout of that name exists and `overwrite` is not `true` | `409` | `A layout named '{name}' exists. Send overwrite: true to replace it (the page asks the same).` (with `field: "name"` and `existingId`) |

#### Apply a Workspace Layout

Runs the page's «Apply»: the current windows are replaced by the layout's. No request body.

```
POST http://127.0.0.1:{port}/api/workspace-layouts/{layoutId}/apply
```

**Response `200 OK`:** `{ id, name, applied: true, incomplete, unmatched: [ { exchange, marketType, ticker } ], unboundLinkGroups }` — `unmatched` are the books whose connection or ticker was not found; `incomplete` is `null`, or the reason the layout opened only in part.

**Errors:** a non-numeric id → `400 Invalid layout ID`; an unknown id → `404 Layout {layoutId} not found. GET /api/workspace-layouts lists them.`; another apply is still running → `409 { error: "Another workspace layout is being applied. Wait for it to finish, then send the apply again.", busy: true }` (one apply at a time, as the page's; refused, not queued); the apply failed → `500 The layout was not applied; the current workspace stays as it was. See the terminal log.` (also reported to Sentry).

#### Delete a Workspace Layout

```
DELETE http://127.0.0.1:{port}/api/workspace-layouts/{layoutId}
```

**Response `200 OK`:** `{ id, name, deleted: true }`. A non-numeric id → `400`; an unknown id → `404`.

#### Add a Tab

The «+» menu's new empty tab in a workspace window.

```
POST http://127.0.0.1:{port}/api/ui/windows/{windowId}/tabs
```

```json
{ "name": "Scalp" }
```

`name` is optional: 1–100 characters, not blank; omitted → the menu's `Tab N`. **Response `200 OK`** (the tab shape, also of the next two routes): `{ windowId, tabId, tabName, color, position, documents: [externalId…] }`. A bad `name` → `400` with `field`; a window that is not an open workspace window → `404`; a window without tabs → `400`.

#### Add an Order Book or Chart to a Tab

The tab's «+» menu add items.

```
POST http://127.0.0.1:{port}/api/ui/tabs/{tabId}/documents
```

```json
{ "kind": "orderBookWithChart", "chartPosition": "above", "chartType": "tradingViewChart", "orderBooks": 2 }
```

| Field | Type | Required | Description |
|-------|------|----------|-------------|
| `kind` | string | yes | `orderBook`, `chart`, `tradingViewChart` or `orderBookWithChart`. |
| `chartPosition` | string | no | `orderBookWithChart` only: `above` or `below` (default `below`). |
| `chartType` | string | no | `orderBookWithChart` only: `chart` or `tradingViewChart` (default `chart`). |
| `orderBooks` | integer | no | `orderBookWithChart` only: 1 or 2 (default 1). |

**Response `200 OK`:** the tab shape; fill a new book with [`PUT /api/ui/documents/{externalId}/ticker`](#re-ticker-a-panel). A missing / unknown `kind`, a chart option with another kind, or a bad option value → `400` with `field` and `allowed`; an unknown tab → `404`; `orderBookWithChart` in a light workspace → `400`.

#### Update a Tab

Rename, colour or move a tab. Give at least one field.

```
PUT http://127.0.0.1:{port}/api/ui/tabs/{tabId}
```

| Field | Type | Required | Description |
|-------|------|----------|-------------|
| `name` | string | no | 1–100 characters, not blank. |
| `color` | string | no | `"#RRGGBB"`, or `""` to remove the colour. |
| `position` | integer | no | The 0-based place among the window's tabs. |

**Response `200 OK`:** the tab shape. No field → `400 Give at least one of 'name', 'color', 'position'.`; a bad field → `400` with `field`; an unknown tab → `404`.

#### Duplicate a Tab

The tab's «Duplicate tab». No request body.

```
POST http://127.0.0.1:{port}/api/ui/tabs/{tabId}/duplicate
```

**Response `200 OK`:** `{ sourceTabId, windowId, tabId, tabName }`. An unknown tab → `404`; a tab that cannot be duplicated → `400`.

#### Window Placement

Move, resize, minimize / maximize / restore or pin a workspace (or light workspace) window. Give at least one field.

```
PUT http://127.0.0.1:{port}/api/ui/windows/{windowId}/placement
```

| Field | Type | Required | Description |
|-------|------|----------|-------------|
| `top`, `left` | number | no | Screen coordinates within ±20000 pixels. |
| `width`, `height` | number | no | 100–20000 pixels. |
| `state` | string | no | `normal`, `minimized` or `maximized`. |
| `pinOnTop` | boolean | no | Always on top. |

**Response `200 OK`** (the window shape): `{ windowId, windowType, top, left, width, height, state, pinOnTop }`. No field → `400`; a value out of range → `400` with `field` (and `allowed` for `state`); a window that is not an open workspace window → `404`.

#### Duplicate a Window

«Duplicate window». No request body.

```
POST http://127.0.0.1:{port}/api/ui/windows/{windowId}/duplicate
```

**Response `200 OK`:** `{ sourceWindowId, window }` with the new window's shape. An unknown window → `404`; a window that cannot be duplicated → `400`.

#### Float, Dock or Move a Document

```
POST http://127.0.0.1:{port}/api/ui/documents/{externalId}/dock
```

```json
{ "action": "move", "tabId": 345 }
```

| Field | Type | Required | Description |
|-------|------|----------|-------------|
| `action` | string | yes | `float` (out of its tab, which is shown first), `dock` (back into it) or `move` (into another tab, beside what is there; a move that does not arrive leaves the document where it was). |
| `tabId` | integer | with `move` | The tab the document goes into; taken only by `move`. |

**Response `200 OK`:** `{ externalId, action, windowId, tabId, floating, changed }` (`changed: false` when it already was so). A non-GUID `externalId` → `400`; a missing / unknown `action`, a missing or extra `tabId` → `400` with `field`; a document not open in a workspace tab → `404`; an action the document cannot do → `400`.

#### Open Settings on a Page

Settings is not modal: it opens (or comes to the front) on the page.

```
POST http://127.0.0.1:{port}/api/ui/settings-window
```

```json
{ "page": "proxy" }
```

`page` is optional: `connections` (default), `hotkeys`, `proxy`, `display`, `displayGeneral`, `themes`, `windowBar`, `general`, `recording`. **Response `200 OK`:** `{ opened: true, page }`. An unknown page → `400` with `field: "page"` and `allowed`.

#### What's New

```
GET http://127.0.0.1:{port}/api/app/whats-new
POST http://127.0.0.1:{port}/api/app/whats-new/open
```

`GET` answers `{ available, installedVersion, offeredVersion, entries: [ { version, key, title, text, where } ] }`. `POST …/open` (no body) opens the «What's new» window: `{ opened: true }`; with nothing to show → `400` (the control panel hides its button then).

---

### Connection Control and Proxies

A connection card's buttons and non-secret settings, and Settings → Proxy (MC-1264). API keys, passwords, a proxy's login and password and the view-only / demo modes are never read or written here. [`GET /api/connections`](#list-connections) lists the configured connections that are not open too, with `State: 0` (Disconnected).

#### Connect, Disconnect, Stop Connecting

The card's buttons. No request body.

```
POST http://127.0.0.1:{port}/api/connections/{connectionId}/connect
POST http://127.0.0.1:{port}/api/connections/{connectionId}/disconnect
POST http://127.0.0.1:{port}/api/connections/{connectionId}/cancel
```

**Response `200 OK`:** the connection (the `GET /api/connections` row) with its state now. `connect` takes a Disconnected connection and waits up to 20 seconds for the venue; `State: 1` (Connecting) = the connect goes on. `disconnect` takes a connected (reconnecting, resetting) one; `cancel` a connecting one.

| Condition | HTTP Status | Error message |
|-----------|-------------|---------------|
| Non-numeric id | `400` | `Invalid connection ID` |
| Unknown connection | `404` | `Connection {connectionId} not found` |
| Not in the state the action takes | `400` | e.g. `Connection {id} is Connected; connect takes a disconnected one.` (with `state`); disconnecting a connecting one names `POST /api/connections/{id}/cancel` |

#### Connect All (View Only)

Settings → Connections «Connect all (view only)»: a view-only connection to every exchange market.

```
POST http://127.0.0.1:{port}/api/connections/connect-all-read-only
```

```json
{ "excludedMarketIds": [3, 7] }
```

`excludedMarketIds` is optional: the markets left unchecked in the page's exchange filter (a connection's `marketId` is in its settings); it is saved as that filter (omitted = keep the saved one, `[]` = none left out). **Response `200 OK`:** `{ created: [connectionId…], excludedMarketIds: […] }`, sent when the connects end, or after 20 seconds at most while the connections are still connecting. An id ≤ 0 → `400` with `field: "excludedMarketIds"`.

#### Connection Settings

The non-secret settings of a connection card, open or not.

```
GET http://127.0.0.1:{port}/api/connections/{connectionId}/settings
PUT http://127.0.0.1:{port}/api/connections/{connectionId}/settings
```

`GET` answers `{ id, name, marketId, color, order, autoConnect, depthType, proxyId, proxyName, useProxyForMarketData, syncOrderBookAndTape, state }` (`state` as a name). `PUT` takes any of these fields, at least one, and answers the same shape; open windows follow at once:

| Field | Type | Description |
|-------|------|-------------|
| `name` | string | Not blank. |
| `color` | string | `"#RRGGBB"`, or `""` for no colour. |
| `order` | integer | The 1-based place in the connection list. |
| `autoConnect` | boolean | Connect at start. |
| `depthType` | string | One of the depths the connection's card offers for its venue and market (a `ConnectionDepthType` name; another one is a `400` with `allowed`). |
| `proxyId` | integer | A proxy id from `GET /api/proxies`; `0` = no proxy. A built-in proxy turns `useProxyForMarketData` off. |
| `useProxyForMarketData` | boolean | Use the proxy for market data too (not with a built-in proxy). |
| `syncOrderBookAndTape` | boolean | Binance USDⓈ-M futures only. |

**Errors:** no field → `400`; a bad value, an unknown `depthType` (with `allowed`), an unknown `proxyId`, a field the market does not have → `400` with `field`; an unknown connection → `404`.

#### Proxies

Settings → Proxy. A built-in proxy (`isDefault: true`) is listed without its address and is not edited or deleted.

```
GET    http://127.0.0.1:{port}/api/proxies
POST   http://127.0.0.1:{port}/api/proxies
PUT    http://127.0.0.1:{port}/api/proxies/{proxyId}
DELETE http://127.0.0.1:{port}/api/proxies/{proxyId}
```

`GET` answers `{ proxies: [ { id, name, ip, port, isDefault } ] }`. `POST` takes `{ "name": "Office", "ip": "10.0.0.1", "port": "8080" }` (all required; `port` 1–65535) and answers the added proxy; a login and a password are entered on the page. `PUT` takes any of `name`, `ip`, `port` (at least one; the login and password stay) and answers the proxy. `DELETE` answers `{ id, deleted: true }`; connections that used the proxy go without one.

**Errors:** a missing / blank / bad field → `400` with `field`; a non-numeric id → `400 Invalid proxy ID`; an unknown proxy → `404`; a built-in proxy → `400`.

#### Proxy Latency

The card's proxy-list latency to the connection's venue, without a proxy and through each proxy, probed in parallel (up to 15 seconds).

```
GET http://127.0.0.1:{port}/api/connections/{connectionId}/proxy-latency
```

**Response `200 OK`:** `{ connectionId, measurable, results: [ { proxyId, name, milliseconds, failure } ] }` — `proxyId: null` is «no proxy»; `measurable: false` (empty `results`) when the venue cannot be probed. An unknown connection → `404`.

---

### Window Bar, Background, Title Bar, Update

#### Window Bar

Settings → Display «Window bar».

```
GET http://127.0.0.1:{port}/api/settings/window-bar
PUT http://127.0.0.1:{port}/api/settings/window-bar
```

`GET` answers `{ isDefault, topMenu, plusMenu, titleBarIcons, knownIds }`: a list is `null` while it is the default; an item is `{ id, visible, name?, display? }` (`display`: `Icon`, `Text`, `IconText`), a top-menu group adds `items`. `PUT` takes any of `topMenu`, `plusMenu`, `titleBarIcons` (each list replaces the saved one), or `{ "reset": true }` alone for the default bar; every window follows at once. Nothing given, `reset` with a list, an entry without `id`, an unknown item id (with `known`), a bad `display`, an id listed twice, or a bar that leaves the «+» menu with no shown item → `400` with `field`.

#### Background Picture

```
GET    http://127.0.0.1:{port}/api/settings/background
PUT    http://127.0.0.1:{port}/api/settings/background
DELETE http://127.0.0.1:{port}/api/settings/background/image
```

`GET` answers `{ imageSet, transparency }` (0–100, default 50). `PUT` takes `{ "transparency": 40 }` (required, 0–100, the Display page's slider; else `400` with `field`). `DELETE …/image` is the page's «Reset»: `{ removed, imageSet, transparency }`. Choosing a picture takes a file path and is not exposed.

#### Title Bar

```
GET http://127.0.0.1:{port}/api/settings/title-bar
PUT http://127.0.0.1:{port}/api/settings/title-bar
```

`{ windowActivationSync, displayTimeZone, newYearSnow }` — window activation sync, the clock's UTC offset in hours (−12 to 12), the New Year snow. `PUT` takes any of them, at least one; no field or an out-of-range `displayTimeZone` → `400`.

#### Update Status

```
GET http://127.0.0.1:{port}/api/app/update
```

**Response `200 OK`:** `{ installedVersion, offeredVersion, status, progress }` — `status` an `UpdateStatus` name; `progress` the download percent while `Downloading`, else `null`. Read only.

---

### Order Book Settings

Read and update order book display and trading settings for a specific ticker on a connection. The update endpoint uses partial semantics — only send the fields you want to change; omitted fields keep their current values.

All order book settings endpoints require a valid `{ConnectionId}` in the URL path, subject to the same [connection validation errors](#trading-operations) as trading endpoints.

> **Working volumes are paired USD/coin mirrors.** `tradeAmountUsd1..5` ↔ `tradeAmount1..5`: writing
> **one** side recomputes the other at the **live best ask** (truncated to the ticker's size increment,
> floored at its min size), so the terminal's own volume buttons show USD and coin figures that agree
> with the current price. Writing **both** sides of a pair keeps the values you sent.
>
> The conversion needs a live price, so it needs an **open order book** for that connection + ticker.
> If none is open → **`409`** (open the order book so the conversion has a live price); unknown ticker →
> `404`. **Nothing is written in either case.**

#### Get Order Book Settings

Returns all order book settings for a specific ticker on a connection.

```
GET http://127.0.0.1:{port}/api/connections/{ConnectionId}/orderbook-settings?Ticker=BTCUSDT
```

| Query Parameter | Type   | Required | Description |
|-----------------|--------|----------|-------------|
| `Ticker`        | string | yes      | Trading pair symbol |

**Response `200 OK`:**
```json
{
  "connectionId": 1,
  "ticker": "BTCUSDT",
  "settings": {
    "NotificationTradeHasBeenMade": true,
    "OrderTypeDefault": 0,
    "DefaultOrderCoin": 0.001,
    "DefaultOrderUsd": 100.0,
    "OrderSlippageCoin": 0.0,
    "OrderSlippageUsd": 0.0,
    "CloseByMarket": false,
    "AmountBarFilledAt": 10000.0,
    "LargeAmount": 10000.0,
    "LargeAmount2": 20000.0,
    "AmountBarFilter": 0.0,
    "AmountBarFilledAtUsd": 30000.0,
    "LargeAmountUsd": 20000.0,
    "LargeAmountUsd2": 30000.0,
    "AmountBarFilterUsd": 0.0,
    "NotificationLargeAmountDetected": false,
    "NotificationLargeAmount2Detected": false,
    "LargeAmount3": 30000.0,
    "LargeAmount4": 40000.0,
    "LargeAmountUsd3": 40000.0,
    "LargeAmountUsd4": 50000.0,
    "NotificationLargeAmount3Detected": false,
    "NotificationLargeAmount4Detected": false,
    "ShowSlTpPnl": false,
    "SignalLevelTriggerSource": "TradePrice",
    "UseLargeAmountDetectionArea": false,
    "LargeAmountDetectionMinValue": 0.0,
    "LargeAmountDetectionMaxValue": 0.0,
    "ShowRuler": "Percent",
    "ZoomType": "Absolute",
    "ZoomStepMode": "Logarithmic",
    "AutoZoom": false,
    "ZoomPercent": 2.0,
    "RowHeight": 12.0,
    "SlimLevelsFactor": 10.0,
    "BasicLevelsFactor": 50.0,
    "NotificationSignalLevelTriggered": true,
    "Autoscroll": false,
    "AutoCenterThreshold": 0,
    "FullDepth": true,
    "TicksLargeAmount": 0.0,
    "TicksLargeAmountUsd": 0.0,
    "SizeType": "Coin",
    "NotificationTradeHasBeenMadeTicks": false,
    "ShowExecutedOrders": true,
    "ExecutedOrdersDisplayMode": "AllTrades",
    "ShowClusters": false,
    "ClusterTimeFrame": "M1",
    "SoundNotification": true
  }
}
```

Settings field reference:

**Trading**

| Field | Type | Description |
|-------|------|-------------|
| `NotificationTradeHasBeenMade` | boolean | Notify when a trade is executed |
| `OrderTypeDefault` | integer | Default order type (`0` Limit, `4` Market) |
| `DefaultOrderCoin` | decimal | Default order size in base asset |
| `DefaultOrderUsd` | decimal | Default order size in USD |
| `OrderSlippageCoin` | decimal | Order slippage allowance in base asset |
| `OrderSlippageUsd` | decimal | Order slippage allowance in USD |
| `CloseByMarket` | boolean | Close positions using market orders |

**Order Book**

| Field | Type | Description |
|-------|------|-------------|
| `AmountBarFilledAt` | decimal | Amount bar fill threshold (base asset) |
| `LargeAmount` | decimal | Large amount highlight threshold (base asset) |
| `LargeAmount2` | decimal | Second large amount highlight threshold (base asset) |
| `AmountBarFilter` | decimal | Minimum amount to display in order book (base asset) |
| `AmountBarFilledAtUsd` | decimal | Amount bar fill threshold (USD) |
| `LargeAmountUsd` | decimal | Large amount highlight threshold (USD) |
| `LargeAmountUsd2` | decimal | Second large amount highlight threshold (USD) |
| `AmountBarFilterUsd` | decimal | Minimum amount to display in order book (USD) |
| `NotificationLargeAmountDetected` | boolean | Notify when large amount is detected |
| `NotificationLargeAmount2Detected` | boolean | Notify when second large amount is detected |
| `LargeAmount3`, `LargeAmount4` | decimal | Large volume levels 3 and 4 (base asset) — the same rows as `LargeAmount` / `LargeAmount2` |
| `LargeAmountUsd3`, `LargeAmountUsd4` | decimal | Large volume levels 3 and 4 (USD) |
| `NotificationLargeAmount3Detected`, `NotificationLargeAmount4Detected` | boolean | Notify when a level 3 / level 4 large amount is detected |
| `ShowSlTpPnl` | boolean | Show the expected PnL in $ under the stop-loss and take-profit labels |
| `SignalLevelTriggerSource` | string | What triggers this instrument's signal levels: `"TradePrice"` (the default — a row never changed reports it) or `"BestBidAsk"`. Any other value → `400`, nothing written |
| `InfoPanel` | object | The info panel: `Enabled`, `PanelWidth` (28–220), `RowHighlightEnabled`, `RowHighlightColor`, `HideIcons` (MC-1259), `Buttons[{Kind, Enabled, Order}]`, `Metrics[{Kind, Enabled, Order, TimeFrame, Threshold, ThresholdColor}]`. GET lists every kind in the panel's order; a PUT changes only the kinds named; the open book shows it at once |
| `AmountBarFillMode`, `ClusterBarFillMode` | string | `"Manual"` / `"Automatic"`; with `AutomaticFillLargeOrdersCount` (≥ 1), `AutomaticFillMultiplicationFactor`, `ClusterAutomaticFillMultiplicationFactor` (≥ 0) |
| `TicksDisplayMode`, `SmoothTicksUpdateSpeed` | string, int | `"Standard"` / `"Smooth"` / `"Animated"` (the standard tape that glides smoothly to its new place on each new trade); speed 2–20 |
| `HighlightTicksLargeAmount`, `ShowLiquidations`, `LiquidationsMinAmount`, `LiquidationsMinAmountUsd` | boolean, decimal | Tape: large-trade highlight, liquidations and their minimum size (≥ 0) |
| `ClusterDataDisplayMode`, `StretchLevelsAcrossClusters`, `StretchHoverToClusters`, `ClusterVisibleColumns`, `CustomClusterTimeFrames` | string, boolean, int, string[] | `"Sum"` / `"Delta"` / `"BuyXSell"`; columns 1–100; up to 10 own timeframes such as `"15s"`, `"2m"`, `"2h"` |
| `MaxDigitsInPriceScale`, `ShowIndexPrice`, `ShowLiquidationPrice`, `Show24hPriceChangePercent`, `ShowMarketDataPing`, `ShowMaxPositionSize` | int, boolean | Price digits 1–15 (`0` = nothing cut) and what the book shows |
| `FindIcebergOrders`, `IcebergVisibleAmount`, `IcebergVisibleAmountUsd`, `IcebergAmountFactor`, `NotificationIcebergDetected` | boolean, decimal | Iceberg orders (MC-1259): search for them, the visible size to watch (base asset / USD, ≥ 0), the amount factor (≥ 0.01) and the sound when one is found |
| `LimitOrdersZoneWidth`, `RightMarginWidth`, `TicksPanelWidth`, `ClustersPanelWidth`, `ClusterColumnWidth` | int | Widths in pixels (MC-1259): `0` = not set (the book's own width), a negative width → `400`; the open book re-lays out at once |
| `GroupLadderDigits`, `GroupTicksDigits`, `GroupClusterDigits` | boolean | Digit grouping in the ladder, the tape and the clusters (MC-1259) |
| `AmountBarFillEdge`, `ClusterBarFillEdge` | string | The side the volume and cluster bars grow from: `"Left"` / `"Right"` (MC-1278) |
| `AmountTextEdge`, `ClusterTextEdge` | string | The side the volume numbers of the order book and of the clusters stand at: `"Left"` / `"Right"` (MC-1278) |
| `ShowClusterChangePercent`, `SaveClusterDataLocally` | boolean | The change percent over the clusters; keep the cluster data on this computer (MC-1278) |
| `PriceChangePercentDecimals` | string | Decimals of the 24h percent: `"Adaptive"` / `"Zero"` / `"One"` / `"Two"` (MC-1278) |
| `OpenPositionPanelPosition` | string | Where the panel of the open position stands: `"Top"` / `"Bottom"` (MC-1278) |
| `UseLargeAmountDetectionArea` | boolean | Use price range for large amount detection |
| `LargeAmountDetectionMinValue` | decimal | Minimum price for large amount detection area |
| `LargeAmountDetectionMaxValue` | decimal | Maximum price for large amount detection area |
| `ShowRuler` | string | Ruler display mode: `"None"`, `"Points"`, `"Percent"`, `"PercentVolume"`, `"PercentVolumeOneLine"` |
| `ZoomType` | string | Zoom type: `"Absolute"`, `"Percentage"` |
| `ZoomStepMode` | string | How one mouse-wheel notch moves the compression: `"Linear"` (by the price-step multiplier), `"Logarithmic"` (to the next rung of 1, 2, 3 … 9, 10, 20 …) or `"Logarithmic125"` (to the next rung of 1, 2, 5, 10, 20, 50 …). A settings row saved without this field reads `"Logarithmic"` |
| `AutoZoom` | boolean | Enable automatic zoom |
| `ZoomPercent` | decimal | Zoom percentage value |
| `RowHeight` | decimal | Order book row height in pixels |
| `SlimLevelsFactor` | decimal | Factor for slim price levels |
| `BasicLevelsFactor` | decimal | Factor for basic price levels |
| `NotificationSignalLevelTriggered` | boolean | Notify when a signal level is triggered |
| `Autoscroll` | boolean | Legacy auto-centering flag, kept for old clients: reads `true` when `AutoCenterThreshold` > 0; writing `false` sets `AutoCenterThreshold` = 0, writing `true` while it is 0 sets the default |
| `AutoCenterThreshold` | integer | Auto-centering threshold, whole `0`–`10`: `0` = off; `N` = the book re-centres once the spread is more than (10 − N)/10 of the way from the centre to the window edge. Outside the range or a fraction → `400`, nothing written |
| `FullDepth` | boolean | Show full order book depth |
| `SizeType` | string | Size display type: `"Coin"`, `"Usd"` |
| `SoundNotification` | boolean | Enable sound notifications |

These eight rows were app-wide before MC-1278. GET reports `null` when the book has no value of its own: it follows its connection, then the app-wide value (`/api/settings/general`). A wrong value → `400`, nothing written.

**Ticks**

| Field | Type | Description |
|-------|------|-------------|
| `TicksLargeAmount` | decimal | Large tick highlight threshold (base asset) |
| `TicksLargeAmountUsd` | decimal | Large tick highlight threshold (USD) |
| `NotificationTradeHasBeenMadeTicks` | boolean | Notify on large ticks |
| `ShowExecutedOrders` | boolean | Legacy view of `ExecutedOrdersDisplayMode` for older clients: reads `true` for `AllTrades` and `RemainingTrades`; writing `false` sets `Disabled`; writing `true` keeps `AllTrades` / `RemainingTrades` and turns only `Disabled` into `AllTrades` (an echoed `true` never changes a showing mode) |
| `ExecutedOrdersDisplayMode` | string | The tape row «Show executed orders»: `Disabled` (no overlay), `AllTrades` (every own fill as a chip + the position-size chip; default, also when the book was saved before the field existed) or `RemainingTrades` (only the entries still open, the next to close highlighted). A write also takes `off` / `all` / `remaining`; other values are HTTP 400. Wins over `ShowExecutedOrders` when both are sent |

**Clusters**

| Field | Type | Description |
|-------|------|-------------|
| `ShowClusters` | boolean | Show cluster (volume profile) data |
| `ClusterTimeFrame` | string | Cluster timeframe: `"M1"`, `"M5"`, `"M15"`, `"M30"`, `"H1"`, `"H4"`, `"D1"` |

**Enum values:**

| Field | Valid values |
|-------|-------------|
| `ShowRuler` | `"None"`, `"Points"`, `"Percent"`, `"PercentVolume"`, `"PercentVolumeOneLine"` |
| `ZoomType` | `"Absolute"`, `"Percentage"` |
| `ZoomStepMode` | `"Linear"`, `"Logarithmic"`, `"Logarithmic125"` |
| `SignalLevelTriggerSource` | `"TradePrice"`, `"BestBidAsk"` |
| `AmountBarFillEdge`, `ClusterBarFillEdge`, `AmountTextEdge`, `ClusterTextEdge` | `"Left"`, `"Right"` |
| `PriceChangePercentDecimals` | `"Adaptive"`, `"Zero"`, `"One"`, `"Two"` |
| `OpenPositionPanelPosition` | `"Top"`, `"Bottom"` |
| `SizeType` | `"Coin"`, `"Usd"` |
| `ClusterTimeFrame` | `"M1"`, `"M5"`, `"M15"`, `"M30"`, `"H1"`, `"H4"`, `"D1"` |

#### Update Order Book Settings

Partial update — only send the fields you want to change. Omitted fields keep their current values.

```
PUT http://127.0.0.1:{port}/api/connections/{ConnectionId}/orderbook-settings?Ticker=BTCUSDT
Content-Type: application/json
```

| Query Parameter | Type   | Required | Description |
|-----------------|--------|----------|-------------|
| `Ticker`        | string | yes      | Trading pair symbol |

**Request body** (only include fields to update):
```json
{
  "LargeAmountUsd": 50000,
  "RowHeight": 14,
  "Autoscroll": true
}
```

**Response `200 OK`:** Same shape as GET — returns the full updated settings object.

**`400 Bad Request`:**

| Condition | Error message |
|-----------|---------------|
| Missing ticker | `Query parameter 'Ticker' is required` |
| Invalid enum value | `Invalid ShowRuler value: 'X'` |
| No settings found | `No order book settings found for this ticker` |

**Examples:**

```bash
# Get order book settings
curl "http://127.0.0.1:17845/api/connections/1/orderbook-settings?Ticker=BTCUSDT"

# Update order book settings (partial)
curl -X PUT http://127.0.0.1:17845/api/connections/1/orderbook-settings?Ticker=BTCUSDT \
  -H "Content-Type: application/json" \
  -d '{"LargeAmountUsd": 50000, "RowHeight": 14, "Autoscroll": true}'
```

---

### Screener Templates

A screener template is a saved screener configuration — its columns, filters and market selections.
Templates are addressed by numeric id. A **synthetic Default** template with id `-1` always exists and
is always returned first by the list route; it resolves to the default configuration exactly like an
open screener window's fallback.

#### List Templates

```
GET http://127.0.0.1:{port}/api/screener/templates
```

Returns `{ count, templates[] }`. Each template is `{ id, name, settings }`, where `settings` carries
the whole configuration (`columnSettings[]`, `columnFilters[]`, `marketFilters[]`, `coinTags[]`,
`numberOfRows`, `activeFilter`, the new-coin flags, …).

#### Get One Template

```
GET http://127.0.0.1:{port}/api/screener/templates/{templateId}
```

Returns the single `{ id, name, settings }`.

**Errors:** non-numeric `{templateId}` → `400 Invalid template ID`; unknown id (including the synthetic
Default `-1`) → `404 Screener template {id} not found`.

#### Create Template

```
POST http://127.0.0.1:{port}/api/screener/templates
Content-Type: application/json
```

| Field | Type | Required | Description |
|---|---|---|---|
| `name` | string | yes | Template name. |
| `settings` | object | no | The full settings blob. Omit and the template is created with the default configuration. |

The full `settings` blob (columns / filters / market selections) is persisted, so a template created
here carries its filters and columns, not just its name. Returns the created `{ id, name, settings }`.

**Errors:** missing / blank `name` → `400 Request body must carry a non-empty 'name'.`; a body that is
not valid JSON → `400 Request body is not valid JSON.`

#### Update Template

```
PUT http://127.0.0.1:{port}/api/screener/templates/{templateId}
Content-Type: application/json
```

| Field | Type | Required | Description |
|---|---|---|---|
| `name` | string | no | A null / omitted `name` keeps the stored name. |
| `settings` | object | no | A null / omitted `settings` keeps the stored blob. |
| `id` | integer | no | **Accepted and ignored** so a `GET` object can be PUT straight back. The template is addressed by `{templateId}`. |

Returns the updated `{ id, name, settings }`.

**Errors:** non-numeric `{templateId}` → `400`; a body that is not valid JSON → `400`; unknown id →
`404 Screener template {id} not found` (checked **before** any write).

#### Delete Template

```
DELETE http://127.0.0.1:{port}/api/screener/templates/{templateId}
```

Returns `{ status: "ok" }`.

**Errors:** non-numeric `{templateId}` → `400`; unknown id (including the synthetic Default `-1`) →
`404 Screener template {id} not found`.

#### Snapshot a Template's Data (headless)

Returns **ONE headless snapshot** of the full row set of the given template — every row an open screener
window on the same template would show — **without opening a screener window**. A fresh background
screener socket is subscribed, the first complete frame captured, and the socket disposed. **There is no
streaming.** The synthetic Default (`-1`) is answered too.

```
GET http://127.0.0.1:{port}/api/screener/templates/{templateId}/data
```

**Response `200 OK`:** `{ templateId, count, rows[] }`. Each row is
`{ ticker, wireTicker, isNewCoin, exchange, listedExchanges[], columns[] }`, where `exchange` /
`listedExchanges` are screener exchange keys (`"binance_s"`, `"bybit_f"`, `"polymarket"`) and each
`columns[]` entry is `{ type, timeFrame, time, metric, value }`.

**Column numbers (`type`)** — the same in `/data` and in the `screener_frame` WebSocket rows. The value
is the terminal's internal column id, so the list is re-issued whenever the terminal adds or removes a
column. Last change: MET-1827 removed Activity (the former 7) and every later column moved down by one;
builds up to Beta 1.0.756 still send the old numbers (Funding % 8 … Price 17). Current numbers
(Dev 1.0.4357 and later, MET-1833):

| `type` | Column |
|---|---|
| 2 | Volume $ |
| 3 | Trades |
| 4 | Change % |
| 5 | NATR % |
| 6 | Spread % |
| 7 | Funding % |
| 8 | Next funding time (epoch seconds) |
| 9 | Funding interval (seconds) |
| 10 | Volume spike % |
| 11 | Trades spike % |
| 12 | OI change % |
| 13 | OI change $ |
| 14 | Δ volume % |
| 15 | Δ volume $ |
| 16 | Price |

(`0` Actions and `1` Ticker are window-only columns and carry no value.)

**Errors:** non-numeric `{templateId}` → `400 Invalid template ID`; unknown id →
`404 Screener template {id} not found` (checked **before** any subscribe). If the screener backend
produces no rows within the deadline, `rows` is an empty array (`count = 0`).

```bash
curl "http://127.0.0.1:17845/api/screener/templates/-1/data"
```

---

### Arbitrage, TWAP and multi-template screener data (MC-1130)

Read only: nothing here places, moves or cancels an order or changes a setting. With no parameter a read returns the
rows the window shows with its **saved settings**; a query parameter named like a setting of the window applies to this
read only (an absent one takes the saved value) — the saved settings and an open window never change. Names are
case-insensitive. An unknown name or a wrong value is `400 { error, field, allowed[] }`, answered before any feed is
opened. A feed that cannot be reached is `503 { error, status: "notConnected", reason }` — never an empty table that
looks like «no rows». Each read opens its own short-lived feed connection and closes it once the first table arrived.

#### `GET /api/arbitrage-screener/data`

The pairs of the Arbitrage screener window (MET-2276), in the window's order (favorites first, then the saved sort).
Response `{ status: "ok", count, searchHiddenByFilters, serverTimeOffsetMs, rows[] }`. Each row: `pairId`, `base`,
`assetClass`, `type`, `typeText`, `longLeg`, `entrySpreadPct`, `netSpreadPct`, `peakPct` (percent), `minVolumeUsd` /
`minTrades` (per timeframe), `pairStartTs`, `updatedTs` (Unix ms), `isFavorite`, `volumeTimeframe` + `volume`,
`tradesTimeframe` + `trades`, `funding` / `funding24h` (short leg rate − long leg rate), `long` / `short` legs and
`comboLegs[]`.

Each leg: `exchange` / `market` (the terminal's names, as `GET /api/connections` and the legs of `POST /api/combo` use
them), `ticker` (what the window's own combo opens), `feedExchange` / `feedMarket` / `symbol` (the feed's names),
`quote`, `bid`, `ask`, `price` (ask of the long leg, bid of the short leg), `multiplier`, `priceIncrement`, `priceTs`,
`fundingRate`, `fundingIntervalH`, `nextFundingTs`, `fund24hPct`, `fund24hEstimated`. `{"legs": row.comboLegs}` is a
`POST /api/combo` body as it is and opens both books.

**Filters** (see `GET /api/arbitrage-screener/settings`): `search`; `markets`, `excludedMarkets` (comma-separated
market keys `exchange_s` / `exchange_f`); `pairFuturesFutures`, `pairSpotSpot`, `pairSpotFutures`,
`hideSpotMoreExpensive`, `assetCrypto`, `assetStablecoins`, `assetCommodities`, `assetStocks`, `assetIndices`,
`onePairPerCoin`, `sameQuoteOnly`, `favoritesOnly`, `sortDescending` (true / false); `rows` (1–100); `volumeTimeframe`,
`tradesTimeframe` (5s … 1d); `sortColumn` (coin, funding, funding24h, entrySpread, netSpread, volume, trades, peak,
lifetime); `tradeSizeUsd`; `favorites`, `hiddenPairs`, `hiddenCoins`; `<column>Min` / `<column>Max` for funding,
funding24h, entrySpread, netSpread, volume, trades, peak, lifetime.

```bash
curl "http://127.0.0.1:17845/api/arbitrage-screener/data?netSpreadMin=1&pairSpotSpot=false&search=ETH"
```

#### `GET /api/arbitrage-screener/settings`, `GET /api/twap-screener/settings`

`{ settings, filters }`: the window's saved settings (the defaults of every read) and every filter name a read takes
with its allowed values.

#### `GET /api/twap-screener/data`

The lines of the TWAP screener window (MET-2308): the feed's rows after the window's own filter, coin grouping and sort,
no group expanded. Response `{ status: "ok", count, sourceLive, groupByCoin, serverTimeOffsetMs, rows[] }`. Each line:
`kind` (`Single` / `Group`), `key` (`coin|market`), `coin`, `ticker`, `symbol`, `market`, `dex`, `isFavorite`, `sizeUsd`,
`orderSize30sUsd`, `remainingUsd`, `startTime`, `endTime`, `wallets`, `side` (a group whose TWAPs differ: `mixed`); a
single TWAP also `id`, `twapId`, `user`, `sz`, `executedSz`, `filledPct`, `minutes`, `reduceOnly`, `randomize`, `price`;
a group its TWAPs in `twaps[]`. **Filters:** `search`, `market` (all / perp / spot), `side` (all / buy / sell),
`groupByCoin`, `favoritesOnly`, `sortDescending`, `sortColumn`, `favorites`, `hiddenCoins`, `<column>Min` / `<column>Max`
for size, order30s, remaining (USD), filled (%), timeLeft (minutes).

#### `GET /api/screener/data?templateIds=A,B`

The one table a screener window with these templates checked shows (MC-1093): the union built by the window's merge,
in the first template's sort, one row per coin when the first template's `oneRowPerCoin` is on (2+ templates).
Response `{ status: "ok", templateIds[], templateNames[], oneRowPerCoin, count, rows[] }`; each row is a
`/api/screener/templates/{templateId}/data` row plus `templateNames[]`. Errors: no / non-numeric / repeated ids → 400;
unknown id → 404; no rows within the deadline → 503.

#### Changes to existing routes

- `POST /api/ui/windows` takes `templateIds` (screener only, not with `templateId`): the templates checked in the window,
  the first is its main template.
- `GET /api/ui/state` screener rows carry `checkedTemplateIds` (one template → that one).
- Template settings (`GET` / `POST` / `PUT /api/screener/templates`) carry `oneRowPerCoin`; a `PUT` without it keeps the
  stored value.
- MC-1188: template settings carry `quotes` (upper-case list) and `quotesOtherAll` (bool) — the «Котировки» row; both
  `null` = untouched (no quote filter, the old request). A `PUT` without `quotesOtherAll` keeps the stored selection.
  `marketFilters[]` items carry the new market states `marginState`, `coinmState`, `optionsState`, `usdcState`,
  `cryptoState`, `currencyState` (0 none / 1 include / 2 exclude); 29 more venues appear in the screener picker.

#### WebSocket: `arbitrage_screener_subscribe` / `twap_screener_subscribe`

The subscribe `data` carries the same filters as JSON (`{}` = the window's settings). Ack `arbitrage_screener_subscribed`
/ `twap_screener_subscribed`, then `arbitrage_screener_frame` / `twap_screener_frame` with the whole table (the GET's
shape) after every batch / change. `*_unsubscribe` (`{}`) → `*_unsubscribed`; unsubscribe or a disconnect closes the
stream's own upstream connection. One stream per socket and feed (a repeat subscribe replaces it). A wrong filter → the
`error` frame naming it.

---

### Appearance (Settings → Display)

Everything on **Settings → Display**: the active theme, theme copies, every colour section («Цвета приложения»,
«Построчная лента сделок», «Цвета графиков», «Цвета информационной панели»), the «Шрифты» (Fonts) rows and the
general display options. A change is saved and applied by the running terminal at once — the same save + live
apply the Display page runs for the same edit. Answers are camelCase; bodies are read case-insensitively.

- **Built-in themes are read-only**, as on the Display page: an edit, rename or delete of one → `409` with
  `Theme '<name>' is built in and read-only. Copy it first (POST /api/appearance/themes with copyFromThemeId=<id>) and change the copy.`
- **All-or-nothing**: a bad key, value, range or an unknown body field → `400` naming it, and **nothing** is saved.
- Unknown theme id → `404 Theme {id} not found.`; non-numeric `{themeId}` → `400 Invalid theme ID`.
- A Display settings window that is already open shows API changes after it is reopened.

#### Get Appearance

```
GET http://127.0.0.1:{port}/api/appearance
```

Returns `{ activeThemeId, themes[], general }`. Each theme is `{ id, name, isBuiltIn, isActive }`.
`general` carries the sixteen display options («Общие» rows):

| Field | Type | Values |
|---|---|---|
| `language` | string | `ru`, `en`, `zh-Hans`, `hy-AM`, `uk-UA` |
| `font` | string | One of `GET /api/appearance/font-families` |
| `orderBookFontSize` | number | 8–20, whole |
| `highlightPricesOnBaseLevelsFactor` | bool | Highlight prices on base levels |
| `actionBarWidth` | int | 0–40 |
| `clusterColumnWidth` | int | 0–200 (a change sets the cluster width of **every** order book, as the page does) |
| `limitOrderButtonPosition` | string | `Left`, `Right` |
| `errorDisplayDuration` | int | 1–7 (seconds) |
| `designType` | string | `Standard`, `Simplified` |
| `orderSizeChipPosition` | string | `Left`, `Right` — «Объём заявок» (order-size chips) |
| `slTpChipPosition` | string | `Left`, `Right` — «Метки SL / TP» |
| `priceMarkerPosition` | string | `Left`, `Right` — «Маркеры цен MP / IP / LP» |
| `clusterColorBlendMode` | string | `Classic`, `Soft` — «Смешивание цветов кластеров» |
| `newYearAnimationOff` | bool | «Отключить новогоднюю анимацию» (default `false`): `true` removes the snow and the snow button at once, and the splash snow and the splash sound from the next launch |
| `splashSound` | string | «Звук заставки»: `ChristmasWhoosh` (default), `Chimes`, `HoHoHo`, `SantaClaus`, `NewYearSong`, `SellingBananas`, `HardYear`, `KarginShnorhavor`, `XoziBud`, `BozheMoy`, `EsKuzem`, `None`, or `Custom` — the user's own file, uploaded on the Display page only (`Custom` without an uploaded file → `400`). Heard at the next launch; silent while `newYearAnimationOff` is `true` (the value is kept) |
| `hideExchangeIcons` | bool | «Скрывать иконки бирж в стаканах и графиках»: `true` removes the exchange icon with its market badge from every order-book and chart header at once (default `false`) |

The four position / blend fields are the values the page shows, also when the row was never changed (a fresh profile: `Right`, the
cancel button's side, the cancel button's side, `Classic`); `splashSound` likewise (`ChristmasWhoosh`).

#### Get Font Families

```
GET http://127.0.0.1:{port}/api/appearance/font-families
```

Returns `{ count, fonts[] }`: custom fonts first, then the installed system fonts that pass validation — the
list of the «Шрифт» drop-down.

#### Update Display Options

```
PUT http://127.0.0.1:{port}/api/appearance/general
Content-Type: application/json
```

Any of the sixteen `general` fields above (enum values are case-insensitive); an omitted field keeps its value and
is not written. Applied at once (a new `language` switches the menu immediately; the order-size chips, SL / TP
labels, price markers and cluster colours of every open order book repaint) and saved. Changing
`limitOrderButtonPosition` moves only the cancel button: the SL / TP labels and price markers keep their side, as on
the page. Returns the sixteen options after the change.

```json
{ "orderBookFontSize": 14, "errorDisplayDuration": 3 }
```

#### Set Active Theme

```
PUT http://127.0.0.1:{port}/api/appearance/active-theme
Content-Type: application/json
```

Body `{ "themeId": 5 }` (required). The terminal switches at once and the theme stays active after a restart.
Returns `{ id, name, isBuiltIn, isActive }`.

#### Create Theme (copy)

```
POST http://127.0.0.1:{port}/api/appearance/themes
Content-Type: application/json
```

| Field | Type | Required | Description |
|---|---|---|---|
| `name` | string | no | Omitted / blank = a unique `<source> (N)`, as «Дублировать» names it. |
| `copyFromThemeId` | integer | no | Theme to copy; omitted = the active theme. A built-in theme can be copied. |

The body may be empty. The copy is always editable (`isBuiltIn: false`) and is **not** activated. Returns
`{ id, name, isBuiltIn, isActive }`.

#### Rename Theme

```
PUT http://127.0.0.1:{port}/api/appearance/themes/{themeId}
Content-Type: application/json
```

Body `{ "name": "My theme" }`; a blank name → `400`. Returns `{ id, name, isBuiltIn, isActive }`.

#### Delete Theme

```
DELETE http://127.0.0.1:{port}/api/appearance/themes/{themeId}
```

Returns `{ deleted: true, themeId }`. Deleting the **active** theme first activates its neighbour in the list (the
next one, or the previous one at the end). The last theme → `400 The last theme cannot be deleted.`

#### Get Theme Colours

```
GET http://127.0.0.1:{port}/api/appearance/themes/{themeId}/colors
```

Returns `{ themeId, colors[] }`, one row per colour row of the four Display colour sections, in page order:
`{ key, section, label, value, options }`. `section` is `application`, `timeAndSales`, `chart` or `infoPanel`;
`label` is the row's name in the terminal's current language; `value` is `#AARRGGBB`. The two choice rows
(`TradingViewMenuColor`, `MessengerThemeColor`) carry `Light` / `Dark` and list them in `options`.

#### Update Theme Colours

```
PUT http://127.0.0.1:{port}/api/appearance/themes/{themeId}/colors
Content-Type: application/json
```

Body `{ "colors": { "<key>": "<value>", ... } }` with keys from the GET (case-insensitive) and values `#RRGGBB` /
`#AARRGGBB` (`Light` / `Dark` for a choice row). Returns the whole `{ themeId, colors[] }` after the write. An
edit of the **active** theme repaints the terminal at once.

```json
{ "colors": { "Asks": "#FFFF8080", "ChartBackground": "#101418" } }
```

#### Get Theme Text Styles («Шрифты»)

```
GET http://127.0.0.1:{port}/api/appearance/themes/{themeId}/text-styles
```

Returns `{ themeId, textStyles[] }`, one row per «Шрифты» row: `{ element, group, label, size, bold, italic, color,
hasStyle }`. `group` is `orderBook`, `tapeClusters`, `windows` or `charts`; `size` / `bold` / `italic` are the
effective values. The info-panel rows' `color` is that metric's colour and large volume level 1 / 2 show the
level's colour, as on the page. The four chip-background rows (`OrderBookLimitOrderChipBackgroundBuy` / `Sell`,
`OrderBookStopOrderChipBackgroundBuy` / `Sell`) have `hasStyle: false` (colour only); not set, they show the side colour
(buy = profit, sell = loss). `OrderBookSelectedVolumeBackground` (MC-1184, «Фон выбранного объёма», right under
`OrderBookVolumeButtons`) is the plaque of the selected working volume: colour only; not set, it shows the theme highlight
colour the plaque wears today.

#### Update Theme Text Styles

```
PUT http://127.0.0.1:{port}/api/appearance/themes/{themeId}/text-styles
Content-Type: application/json
```

Body `{ "textStyles": { "<element>": { "size": 8-20, "bold": true, "italic": false, "color": "#RRGGBB" }, ... } }`;
every field is optional, at least one per element. A value equal to the element's default is stored as «not set»,
as on the page. A colour-only row (`hasStyle: false`) takes `color` only (`size` / `bold` / `italic` → `400`). Returns the whole
`{ themeId, textStyles[] }`.

```json
{ "textStyles": { "OrderBookPriceScale": { "size": 14, "bold": true } } }
```

---

### Trades history and PnL (MC-1131)

Reads of what the terminal already holds: no exchange request, nothing is placed, moved or cancelled.

#### Get Trades

```
GET http://127.0.0.1:{port}/api/trades?connectionIds=3&closeDateFrom=2026-11-25T00:00:00Z&closeDateTo=2026-11-26T00:00:00Z&page=1&pageSize=15
```

| Query Parameter | Type   | Required | Description |
|-----------------|--------|----------|-------------|
| `connectionIds` | string | no | Connection ids separated by commas; empty = every open connection |
| `ticker`        | string | no | Ticker |
| `direction`     | string | no | `Long` / `Short`, case-insensitive |
| `closeDateFrom`, `closeDateTo` | string | no | Unix milliseconds or ISO 8601 (UTC unless a zone is given) |
| `page`          | int    | no | From 1, default 1 |
| `pageSize`      | int    | no | 1-100, default 15 (the window's paging) |

`200` -> `{ page, pageSize, totalCount, totalProfit, totalCommission, notIncludedConnections[], trades[] }`: open trades
first, then closed ones newest first; `totalProfit` (profit plus funding of the closed trades) and `totalCommission`
cover the whole filter, not only the page. Each trade: `{ id, connectionId, connectionName, exchange, market,
marketType, ticker, direction, isOpen, size, sizeUsd, openPrice, closePrice, priceDiff, profit, commission, funding,
closeTime }`. Connections whose trades the exchange's own ledger keeps (prop accounts) are out of this read: named in
`connectionIds` -> `501` with a `reason`; otherwise listed in `notIncludedConnections`. Errors: `closeDateFrom` later than
`closeDateTo`, a bad `direction` (with `allowed`), `page` < 1, `pageSize` > 100 (with `maxPageSize`) -> `400`; an
unknown connection -> `404`.

#### Get Trade Orders

```
GET http://127.0.0.1:{port}/api/trades/{tradeId}/orders
```

`200` -> `{ tradeId, count, orders[] }`, each `{ id, exchangeOrderId, kind (Open / Close), side (Buy / Sell), price,
filledPrice, size, sizeUsd, commission, time }`, oldest first. Unknown trade -> `404`; a row of an exchange's own ledger
(negative id) -> `501`.

#### Get Finres

```
GET http://127.0.0.1:{port}/api/finres
GET http://127.0.0.1:{port}/api/finres?connectionId=3
```

`200` -> `{ count, connections[] }`, each `{ connectionId, connectionName, known, reason, coins[] }`, each coin
`{ currency, result, fee, funds, available, blocked }` - the numbers of the Finres window and of `finres_update`, every
coin including the hidden ones. `available` / `blocked` are `null` where the exchange does not report them. A connection
with nothing held yet (or a view-only one) has `known: false`, empty `coins` and a `reason`, never zeros. Unknown
connection -> `404`.


---

### Chart Settings (Settings → Chart)

Every row of **Settings → Chart**, the open-interest pane («Отображение открытого интереса») among them. They are
terminal-wide: one value for every chart, SciChart and TradingView. A change is saved the way the page saves it, row
by row, so open charts apply what the page's own change applies live (the open-interest pane, levels, trades and
orders on all charts, the percent label, automatic levels, order management); the other rows are read by a chart
when it opens. A Chart page that is already open shows the new values after it is reopened.

These are the app-wide values: an instrument (or a connection) can hold its own, see «Chart Settings of One
Instrument» below. A PUT here reaches every chart: instruments and connections lose their own value of each changed
row, except `showTradesOnAllCharts` and `showOrdersOnAllCharts` (MC-1278).

#### Get Chart Settings

```
GET http://127.0.0.1:{port}/api/chart-settings
```

Returns the rows as the page shows them, plus `allowed` (the names and limits each choice row takes):

| Field | Type | Row of the page |
|---|---|---|
| `openInterestDisplayMode` | `None` / `Histogram` / `Chart` | «Отображение открытого интереса»: no pane, the change of open interest per candle, or open-interest candles. The pane appears only on markets with open interest; its values are the ones `/api/connections/{id}/open-interest` serves. |
| `defaultTimeFrame` | string | Timeframe a new chart opens on (`S1` … `D1`) |
| `timeFrames` | string[] | Timeframes offered in a chart's timeframe list |
| `showVolume`, `volumeHeight` | bool, number | Volume pane and its height: `15` small, `25` medium, `30` large |
| `showTimeFrameCountdown` | bool | Time left until the candle closes |
| `showCandleParameters` | bool | Candle parameters (open, high, low, close) on hover |
| `showUserLevels`, `showSignalLevels` | bool | User levels and signal levels on charts |
| `showTradesOnAllCharts`, `showOrdersOnAllCharts` | bool | Own trades and own orders on every chart |
| `showPercentFromCurrentPrice` | bool | Percent from the current price at the crosshair |
| `volumeDisplayMode` | `None` / `Histogram` / `BuySell` / `HistogramAndBuySell` | «Отображение объёмов»: no volume pane (the same as `showVolume` = false), one volume bar per candle (default), buys up and sells down from zero, or both as two panes |
| `volumeUnit` | `Currency` / `Lots` | «Объёмы в»: money as today (default), or the instrument's own size (MOEX lots; coins or contracts on crypto) |
| `clusterChartsEnabled` | bool | «Включить кластерные графики»: zoomed-in candles of the Meta and TradingView charts show the volume per price row inside them, as the order book clusters of the instrument (default `false`) |
| `magnetEnabled`, `magnetMode` | bool, `Weak` / `Medium` / `Strong` | Drawing magnet |
| `openChartFromOrderBook` | `SeparateWindow` / `Docked` | Where a chart opened from an order book goes |
| `chartOrderManagement`, `confirmChartOrderActions` | `Off` / `On`, bool | Moving and cancelling orders and setting SL / TP by dragging on the chart, and whether each action asks first |
| `autoLevelFractalWidth`, `autoLevelHistoryDepth`, `autoLevelRenderedCap` | integer | Automatic levels: fractal width (1–10), candles scanned (100–5000), levels drawn per side (1–100) |
| `hidePriceScaleOnNarrowCharts`, `narrowChartPriceScaleMaxWidthPx` | bool, integer | Hide the price scale on charts narrower than the width given (50–2000 px, default 184) — MC-1259 |

**Response `200 OK`:**

```json
{
  "openInterestDisplayMode": "None",
  "defaultTimeFrame": "M5",
  "timeFrames": ["S1", "S5", "S10", "S15", "S30", "M1", "M3", "M5", "M15", "M30", "H1", "H4", "D1"],
  "showVolume": true,
  "volumeHeight": 25.0,
  "volumeDisplayMode": "Histogram",
  "volumeUnit": "Currency",
  "showTimeFrameCountdown": true,
  "showCandleParameters": false,
  "showUserLevels": true,
  "showSignalLevels": true,
  "showTradesOnAllCharts": false,
  "showOrdersOnAllCharts": false,
  "showPercentFromCurrentPrice": false,
  "clusterChartsEnabled": false,
  "magnetEnabled": false,
  "magnetMode": "Weak",
  "openChartFromOrderBook": "SeparateWindow",
  "chartOrderManagement": "Off",
  "confirmChartOrderActions": false,
  "autoLevelFractalWidth": 3,
  "autoLevelHistoryDepth": 1500,
  "autoLevelRenderedCap": 25,
  "hidePriceScaleOnNarrowCharts": false,
  "narrowChartPriceScaleMaxWidthPx": 184,
  "allowed": {
    "openInterestDisplayMode": ["None", "Histogram", "Chart"],
    "timeFrames": ["S1", "S5", "S10", "S15", "S30", "M1", "M3", "M5", "M15", "M30", "H1", "H4", "D1"],
    "volumeHeight": [15.0, 25.0, 30.0],
    "volumeDisplayMode": ["None", "Histogram", "BuySell", "HistogramAndBuySell"],
    "volumeUnit": ["Currency", "Lots"],
    "magnetMode": ["Weak", "Medium", "Strong"],
    "openChartFromOrderBook": ["SeparateWindow", "Docked"],
    "chartOrderManagement": ["Off", "On"],
    "autoLevelFractalWidth": { "min": 1, "max": 10 },
    "autoLevelHistoryDepth": { "min": 100, "max": 5000 },
    "autoLevelRenderedCap": { "min": 1, "max": 100 },
    "narrowChartPriceScaleMaxWidthPx": { "min": 50, "max": 2000 }
  }
}
```

#### Update Chart Settings

```
PUT http://127.0.0.1:{port}/api/chart-settings
Content-Type: application/json
```

Body: any of the fields of the GET above (not `allowed`). Omitted fields keep their value; a field sent with its
current value is not written. Choice rows take a name from `allowed`, in any letter case. `timeFrames` replaces the
whole list and needs at least one timeframe. Every field is checked before anything is saved. Returns the rows after
the change, plus `changed` — the fields this request changed.

```json
{ "openInterestDisplayMode": "Histogram" }
```

This example shows the open-interest pane on every open chart of a market with open interest, at once; `"None"`
removes it.

**Errors:** unknown field, unknown name or a number out of range → `400` naming the field and the allowed values.

**Examples:**

```bash
# Read the Settings → Chart rows
curl "http://127.0.0.1:17845/api/chart-settings"

# Show the open-interest pane as a histogram (partial update)
curl -X PUT http://127.0.0.1:17845/api/chart-settings \
  -H "Content-Type: application/json" \
  -d '{"openInterestDisplayMode": "Histogram"}'
```

### Chart Settings of One Instrument

MC-1278. The section «Chart» of an instrument's order book settings window. An instrument with no value of its own
takes its connection's, then the app-wide one (`/api/chart-settings`). Open charts of the instrument change at once.

#### Get Chart Settings of an Instrument

```
GET http://127.0.0.1:{port}/api/connections/{ConnectionId}/chart-settings?Ticker=BTCUSDT
```

Returns every key as in effect for this instrument. `null` = not set anywhere: the theme's colour, the usual width or
the default.

```json
{
  "connectionId": 1,
  "ticker": "BTCUSDT",
  "values": {
    "ShowHeaderTicker": true,
    "HeaderPercentDecimals": null,
    "TimeFrame": "M5",
    "HiddenTimeFrameOptions": [],
    "VolumeDisplayMode": "Histogram",
    "VolumeBarWidthPercent": null,
    "RayColor": null
  }
}
```

(Shortened: the answer holds all the keys below.)

| Key | Values | What it is |
|---|---|---|
| `ShowHeaderExchangeIcon`, `ShowHeaderTicker`, `ShowHeaderTimeFrame`, `ShowHeaderLink`, `ShowHeaderAutoLevels`, `ShowHeaderDayPercent` | bool | The parts of the chart's header |
| `HeaderPercentDecimals` | `Adaptive` / `Zero` / `One` / `Two` | Decimals of the day percent in the header |
| `IsMagnetEnabled`, `MagnetMode` | bool, `Weak` / `Medium` / `Strong` | Drawing magnet |
| `IsVolumeChartVisible`, `VolumeChartHeight` | bool, `15` / `25` / `30` | Volume pane and its height |
| `VolumeDisplayMode`, `VolumeUnit` | `None` / `Histogram` / `BuySell` / `HistogramAndBuySell`, `Currency` / `Lots` | How the volume is drawn and counted. `VolumeDisplayMode` and `IsVolumeChartVisible` are kept in step |
| `VolumeBarWidthPercent` | 10–100 | Width of a volume bar in its candle's slot |
| `TimeFrame`, `HiddenTimeFrameOptions` | `S1` … `D1`, string[] | Timeframe a new chart opens on; timeframes hidden from the list (at least one stays shown) |
| `IsTimeFrameCountdownVisible`, `ShowCandleParameters`, `ShowPercentFromCurrentPrice` | bool | Time left in the candle, candle values on hover, percent at the crosshair |
| `ShowUserLevels`, `ShowSignalLevels`, `ShowOrders`, `ShowTrades` | bool | Levels, own orders and own trades on the chart |
| `AutoLevelFractalWidth`, `AutoLevelHistoryDepth`, `AutoLevelRenderedCap` | 1–10, 100–5000, 1–100 | Automatic levels |
| `OpenInterestDisplayMode` | `None` / `Histogram` / `Chart` | The open-interest pane |
| `ClusterChartsEnabled` | bool | Cluster charts on zoomed-in candles |
| `OpenChartFromOrderBookMode` | `SeparateWindow` / `Docked` | Where a chart opened from the order book goes |
| `ChartOrderManagement`, `ConfirmChartOrderActions` | `Off` / `On`, bool | Moving orders by dragging on the chart, and whether each action asks first |
| `HidePriceScaleOnNarrowCharts`, `NarrowChartPriceScaleMaxWidthPx` | bool, 50–2000 | Hide the price scale on narrow charts |
| `VolumeHistogramColor`, `VolumeBuyColor`, `VolumeSellColor`, `OpenInterestGrowthColor`, `OpenInterestFallColor`, `OpenInterestCandleUpColor`, `OpenInterestCandleDownColor` | `#RRGGBB` / `#AARRGGBB` | Colours of the volume and open-interest panes |
| `LineColor`, `HorizontalLineColor`, `RayColor`, `HorizontalRayColor`, `UserLevelColor`, `SignalLevelColor`, `RulerColor` | `#RRGGBB` / `#AARRGGBB` | Colours of the drawing tools |
| `LineThickness`, `HorizontalLineThickness`, `RayThickness`, `HorizontalRayThickness`, `UserLevelThickness`, `SignalLevelThickness`, `RulerThickness` | 1–10 | Line widths of the drawing tools |

#### Update Chart Settings of an Instrument

```
PUT http://127.0.0.1:{port}/api/connections/{ConnectionId}/chart-settings?Ticker=BTCUSDT
Content-Type: application/json
```

| Field | Type | Description |
|---|---|---|
| `values` | object | The keys to change, in any letter case. A key left out keeps its value; `null` = not set |
| `applyTo` | string | `instrument` (default), `connection` (every instrument of the connection) or `everywhere` — the three apply icons of the window |

Every value is checked before the first one is stored. Returns the same body as the GET, after the change.

```bash
curl -X PUT "http://127.0.0.1:17845/api/connections/1/chart-settings?Ticker=BTCUSDT" \
  -H "Content-Type: application/json" \
  -d '{"values": {"VolumeBarWidthPercent": 60, "RayColor": "#FF00FF00"}, "applyTo": "instrument"}'
```

**Errors:** a connection that is not open → `404`; an unknown ticker, key, value or `applyTo`, or no `values` → `400`,
nothing written.

### Settings Pages (General, Combo, Recording, Sound notifications, Hotkeys)

The pages Settings → General («Общие», Combo, Recording), Sound notifications and the hotkeys. Terminal-wide. Every
field of a PUT is optional and checked before the first one is saved: a wrong field among right ones → `400` naming the
field and its allowed values or limits, nothing saved; an unknown field → `400`. Each changed row is saved the way the
page saves it, so open windows react as to a change on the page (the clock on every window, the close warning, fill
edges, tab strip …). The rows an order book can hold itself (`amountBarFillEdge`, `clusterBarFillEdge`, `amountTextEdge`,
`clusterTextEdge`, `showClusterChangePercent`, `saveClusterDataLocally`, `priceChangePercentDecimals`,
`openPositionPanelPosition`) are the app-wide values: a PUT that changes one
changes it in every book (MC-1278). Answers: the rows + `changed` (PUT) + `allowed` (+ `readOnly`). Names are accepted in any case.

| Route | Rows | Read only |
|---|---|---|
| `GET/PUT /api/settings/general` | `orderBookFps` (1–240), `magneticWindowEnabled`, `showPopupWhenClosingTerminal`, `showPopupWhenClosingWindowsAndTabs`, `showWarningWhenClosingWithActiveOrders`, `showTimeOnAllWindows`, `enableOrdersDragDrop`, `zoomPercentagePresets` / `zoomAbsolutePresets` (5 numbers, ≥ 0 / ≥ 1), `amountBarFillEdge` / `clusterBarFillEdge` (`Left` / `Right`, the volume bar), `amountTextEdge` / `clusterTextEdge` (`Left` / `Right`, the volume numbers; MC-1172, absent reads `Left`), `showClusterChangePercent`, `tabStripPosition` / `openPositionPanelPosition` (`Top` / `Bottom`), `centeringMode` (`AllOrderBooks` / `ActiveWindowOnly`), `saveClusterDataLocally`, `priceChangePercentDecimals` (`Adaptive` / `0` / `1` / `2`) | `allowShortOnSpotMarket` (a PUT naming it → `400`) |
| `GET/PUT /api/settings/combo` | `openIn` (`Window` / `WindowWithoutDock` / `Tab`), `defaultChart` (`TradingView` / `Regular`), `chartPosition` (`Bottom` / `Top` / `None`), `chartHeightPercent` (10–80), `windowHeight`, `orderBookWidth` (≥ 0), `maxOrderBooksPerComboWindow` (3–100), `showComboChartHeader`, `showComboOrderBookHeader`, `linking` (`Separately` / `AllTogether`), `venueSelection` (`AllChecked` / `TopByTradesCount` / `TopByTurnover`), `venueMetricTimeFrame`, `topVenuesCount` (1–100), `chartTimeFrames` (MC-1262: the combo chart's four slot timeframes — large, small 1–3 — e.g. `["M1","M5","H1","D1"]`, the default; a PUT takes all four, `S1` … `D1`), `exchanges` (GET: `marketId`, `exchange`, `marketType`, `included`; PUT: `[{"marketId": 3, "included": false}]`) | — |
| `GET/PUT /api/settings/recording` | `framesPerSecond` (10–60), `quality` (`Low` / `Medium` / `High` / `Ultra`), `instantReplayBufferMinutes` (1–20) | `outputFolder`, `recordMicrophone`, `microphone` (a PUT naming one → `400`) |
| `GET/PUT /api/settings/sounds` | `events[]`: `event` (`Trade`, `SignalLevel`, `LargeAmount1`, `LargeAmount2`, `LargeAmountTicks`, `IcebergDetected` — default `IcebergDetectedSound.wav`, 2 s), `allowRepeat`, `duration` (1–60 s), `sound` (a built-in file name, `allowed.sound`); GET adds `custom` | a custom sound file |
| `GET /api/settings/hotkeys` | `common`, `orderBook`, `chart`: `[{"action": "cancel_all_orders", "binding": "O", "bound": true}]`, `settings`: `mouseTradingMode` (one of `settings.allowed.mouseTradingMode`, default `LmbBuyRmbSell`), `bestPriceLimitHotkeysFollowClosingMode` — read only (MC-1259), `writable: false` | everything — no write route |

**Examples:**

```bash
# Warn before closing the terminal with active orders or positions
curl -X PUT http://127.0.0.1:17845/api/settings/general \
  -H "Content-Type: application/json" \
  -d '{"showWarningWhenClosingWithActiveOrders": true}'

# Repeat off for the trade sound, 5 s for the signal-level sound
curl -X PUT http://127.0.0.1:17845/api/settings/sounds \
  -H "Content-Type: application/json" \
  -d '{"events": [{"event": "Trade", "allowRepeat": false}, {"event": "SignalLevel", "duration": 5}]}'

# Which key cancels all orders
curl "http://127.0.0.1:17845/api/settings/hotkeys"
```

### Real-time WebSocket

Connect via WebSocket to receive live updates. Subscribe by connection ID for order, position, balance, and finres events. Subscribe by connection ID + ticker for real-time trade, order book, mark price, index price, and funding market data — or for chart annotation snapshots. Subscribe globally (no ID) for notifications, signal levels, user levels, and UI change events.

#### Connection

The WebSocket server shares the same port as the HTTP API (`17845`–`17855`). Connect to:

```
ws://127.0.0.1:{port}/
```

Non-WebSocket HTTP requests to this port receive HTTP `400`.

#### Message format

All messages (inbound and outbound) are JSON with this envelope:

```json
{ "Type": "message_type", "Data": { ... } }
```

> **Casing.** The envelope keys `Type` / `Data` are PascalCase. Inbound `Data` field names are matched case-insensitively (`connectionId` and `ConnectionId` both work). Outbound update/snapshot payloads use **camelCase** field names; subscribe/unsubscribe acknowledgement echoes use **PascalCase** field names. Examples below show the exact emitted casing.

#### Messages you send

**Connection-level subscriptions** — subscribe by connection ID to receive order, position, balance, and finres updates:

| Type | Data | Description |
|---|---|---|
| `subscribe` | `{ "connectionId": 123 }` | Subscribe to updates for a connection. Connection must be active in MetaScalp. Idempotent — re-subscribing is a no-op. |
| `unsubscribe` | `{ "connectionId": 123 }` | Stop receiving updates for a connection. Idempotent. |

**Market data subscriptions** — subscribe by connection ID + ticker to receive trade, order book, mark price, index price, or funding updates for a specific symbol:

| Type | Data | Description |
|---|---|---|
| `trade_subscribe` | `{ "connectionId": 123, "ticker": "BTCUSDT", "zoomIndex": 1 }` | Subscribe to real-time trade updates. When `zoomIndex` > 1, trades are aggregated by zoomed price level before sending. Re-subscribing updates the zoom index. Connection and ticker must be valid. |
| `trade_unsubscribe` | `{ "connectionId": 123, "ticker": "BTCUSDT" }` | Stop receiving trade updates for that ticker. Idempotent. |
| `orderbook_subscribe` | `{ "connectionId": 123, "ticker": "BTCUSDT", "zoomIndex": 0, "depthLevels": 50, "depthPercent": 0.5 }` | Subscribe to order book updates for a specific ticker on a connection. You will receive an initial snapshot followed by incremental updates. When `zoomIndex` > 1, price levels are aggregated into zoomed buckets. Re-subscribing replaces `zoomIndex` / `depthLevels` / `depthPercent` atomically. Connection must be active. Idempotent. Optional `depthLevels` (top-N per side, snapshot only), `depthPercent` (per-side band on best ask / best bid, snapshot + updates) and `fetchSnapshot` (default `true`) — see notes below. |
| `orderbook_unsubscribe` | `{ "connectionId": 123, "ticker": "BTCUSDT" }` | Stop receiving order book updates for that ticker. Idempotent. |
| `mark_price_subscribe` | `{ "connectionId": 123, "ticker": "BTCUSDT" }` | Subscribe to mark price updates for a specific ticker. No initial snapshot — only live updates. Connection must be active. Idempotent. |
| `mark_price_unsubscribe` | `{ "connectionId": 123, "ticker": "BTCUSDT" }` | Stop receiving mark price updates for that ticker. Idempotent. |
| `index_price_subscribe` | `{ "connectionId": 123, "ticker": "BTCUSDT" }` | Subscribe to index price updates for a specific ticker (futures only). No initial snapshot — only live updates. Connection must be active. Idempotent. |
| `index_price_unsubscribe` | `{ "connectionId": 123, "ticker": "BTCUSDT" }` | Stop receiving index price updates for that ticker. Idempotent. |
| `funding_subscribe` | `{ "connectionId": 123, "ticker": "BTCUSDT" }` | Subscribe to funding rate updates for a specific ticker. No initial snapshot — only live updates. Not all exchanges or markets emit funding events. Connection must be active. Idempotent. |
| `funding_unsubscribe` | `{ "connectionId": 123, "ticker": "BTCUSDT" }` | Stop receiving funding updates for that ticker. Idempotent. |
| `candle_subscribe` | `{ "connectionId": 123, "ticker": "BTCUSDT", "timeFrame": "M5" }` | Subscribe to the forming price candle of one ticker and timeframe (`S1` … `D1`, `1s` … `1d` or seconds). The current candle is sent once the history is read, then the candle on every change. The candle running when you subscribe can miss trades made before the live data started, as on a chart window; it comes with `partial: true`: read `GET /api/connections/{connectionId}/candles` after it closes for the venue’s final values. Idempotent. |
| `candle_unsubscribe` | `{ "connectionId": 123, "ticker": "BTCUSDT", "timeFrame": "M5" }` | Stop receiving that candle; `ticker` and `timeFrame` are required. |
| `ticker_stats_subscribe` | `{ "connectionId": 123, "ticker": "BTCUSDT" }` | Subscribe to the 24h change % and volume (the watchlist's values), sent when the venue sends a change; a later subscriber gets the known values at once. Give the ticker name as the tickers route gives it. Idempotent. |
| `ticker_stats_unsubscribe` | `{ "connectionId": 123, "ticker": "BTCUSDT" }` | Stop receiving them. Idempotent. |

**`orderbook_subscribe` optional fields:**

- **`zoomIndex`** *(int, default `0`)* — price aggregation factor. When `> 1`, levels are bucketed into zoomed price slots and sizes summed. Affects both snapshot and updates.
- **`depthLevels`** *(int, optional, must be ≥ 1)* — keep at most N price levels per side (asks ascending by price, bids descending), applied **after** zoom and `depthPercent`. **Filters the snapshot only — incremental updates are unaffected**, so the client should maintain its own top-N view as updates arrive.
- **`depthPercent`** *(decimal, optional, must be > 0)* — per-side band as a percentage, anchored on **best ask** / **best bid** (NOT the mid):
  - Asks: keeps `price ≤ bestAsk × (1 + depthPercent / 100)`.
  - Bids: keeps `price ≥ bestBid × (1 − depthPercent / 100)`.
  - Applies to **both the snapshot and subsequent updates**. The band refreshes from the latest known best ask / best bid (snapshots, plus any `bestAsk` / `bestBid` entries on update events).
  - If a side's anchor is unknown (e.g. an empty side at snapshot time), that side is **not filtered** until an anchor arrives (degrades open).
- **`fetchSnapshot`** *(bool, default `true`)* — when `false` AND this subscriber is the first to ask for the ticker, the exchange REST snapshot fetch is skipped — only the WS delta feed is subscribed, and no `orderbook_snapshot` is emitted to this subscriber. Useful for mass-subscribing to 100+ tickers without hitting exchange REST rate limits. Seed state separately via `GET /api/connections/{id}/orderbook-snapshot` when needed. If a later subscriber requests a snapshot (or the UI joins), it is fetched lazily and delivered to all subscribers.
- `bestAsk` / `bestBid` payload fields are **never filtered** — they always represent best of book.

**Notification subscriptions** — subscribe to receive app-wide notification events (trades, signal levels, large amounts, screener):

| Type | Data | Description |
|---|---|---|
| `notification_subscribe` | `{}` | Subscribe to notifications. Receives an initial snapshot of recent notifications, then live updates. Idempotent. |
| `notification_unsubscribe` | `{}` | Stop receiving notification updates. Idempotent. |

**Signal level subscriptions** — subscribe to receive signal level events (placed, triggered, removed):

| Type | Data | Description |
|---|---|---|
| `signal_level_subscribe` | `{}` or `{ "connectionId": 123, "ticker": "BTCUSDT" }` | Subscribe to signal level updates. Every subscribe receives the ack, then an initial `signal_levels_snapshot` of all signal levels, then live events. Optional `connectionId` / `ticker` narrow the initial snapshot only (live events stay global); with no matching levels the snapshot is an empty list. Idempotent. |
| `signal_level_unsubscribe` | `{}` | Stop receiving signal level updates. Idempotent. |

**User level subscriptions** — subscribe globally (no data payload) to receive user (plain) level lifecycle events (placed, updated, removed):

| Type | Data | Description |
|---|---|---|
| `user_level_subscribe` | `{}` or `{ "connectionId": 123, "ticker": "BTCUSDT" }` | Subscribe to user level events. Every subscribe receives the ack, then an initial `user_levels_snapshot` of all user levels, then live events. Optional `connectionId` / `ticker` narrow the initial snapshot only (live events stay global); with no matching levels the snapshot is an empty list. Idempotent. |
| `user_level_unsubscribe` | `{}` | Stop receiving user level events. Idempotent. |

**Density task subscriptions (MC-1261)** — subscribe globally to the density eat tasks:

| Type | Data | Description |
|---|---|---|
| `density_tasks_subscribe` | `{}` | Subscribe to the density eat tasks. Receives the ack, then a `density_tasks_snapshot`, then a `density_tasks_update` with the whole list after each change. `data` must be present (may be empty). |
| `density_tasks_unsubscribe` | `{}` | Stop receiving density task updates. |

**Chart annotation subscriptions** — subscribe per `(connectionId, ticker)` to receive the current shapes. This family delivers a subscribe/unsubscribe ack and a **one-shot snapshot only** — there is no `annotations_updated` push (the annotation service exposes no change-notification mechanism). A client that needs fresh state after an edit re-subscribes or re-issues `GET .../annotations`:

| Type | Data | Description |
|---|---|---|
| `annotation_subscribe` | `{ "connectionId": 123, "ticker": "BTCUSDT" }` | Acknowledge + one-shot `annotations_snapshot` for that `(connectionId, ticker)`. If the ticker is unknown on the connection or its price increment is ≤ 0, the server emits an `error` frame instead of the snapshot. |
| `annotation_unsubscribe` | `{ "connectionId": 123, "ticker": "BTCUSDT" }` | Stop the annotation subscription for that `(connectionId, ticker)`. Idempotent. |

**UI change subscriptions** — subscribe globally (no data payload) to observe the open UI. On subscribe the server acknowledges with `ui_subscribed` and immediately pushes a `ui_snapshot` whose `Data` is identical to `GET /api/ui/state` (same camelCase shape). After that, a `ui_update` is pushed per observed change. Read-only — the server never opens, closes or mutates any UI element here:

| Type | Data | Description |
|---|---|---|
| `ui_subscribe` | `{}` | Subscribe to UI change events. Receives a `ui_snapshot`, then `ui_update` events. Idempotent. |
| `ui_unsubscribe` | `{}` | Stop receiving UI change events. Idempotent. |

**MetaBroker analytics subscriptions (density map, large trades, liquidations)** — app-wide market-intelligence feeds relayed from the MetaBroker backend: the same data the terminal's Density Map, Large Trades and Liquidations windows show. No connection ID required. Each socket holds at most **one subscription per feed** — re-subscribing REPLACES the config (no unsubscribe needed to change filters), and each socket gets its own upstream feed, independent of the windows. **No MetaBroker login is needed** for any of the three: the liquidations upstream is the screener-v2 hub signed with the shared service key, the same connection the density map and large trades streams use:

| Type | Data | Description |
|---|---|---|
| `density_map_subscribe` | `{ "exchangeMarkets": [{ "exchange": "binance", "market": "futures" }], "largeCoefficient": 3, "mediumCoefficient": 2, "smallCoefficient": 1, "largeLifetimeMinutes": 5, "mediumLifetimeMinutes": 5, "smallLifetimeMinutes": 5, "includedQuoteAssets": ["USDT"] }` | Subscribe to density-wall notifications (each wall reported once, on first sight of its id; a wall id is delivered at most once per subscription, in the snapshot or in an update, even when the feed removes and later re-broadcasts it). `exchangeMarkets` is required and must be non-empty (`[]` is rejected); every other field is optional with the defaults shown. Enums accept names or wire numbers — `exchange`: binance, gate, bybit, kucoin, bitget, mexc, okx, bingx, htx, bitmart, lbank, hyperliquid, upbit, asterdex, lighter, xt, edgex, bitunix, ourbit, whitebit, blofin, weex, polymarket; `market`: spot \| futures. The base density size of the density map is always auto (MetaBroker MB-702 removed the manual mode): `bdsMode: "manual"` or a `bdsValue` in an entry is refused with an error frame naming the field (MET-1828); `bdsMode: "auto"` is accepted as a no-op. These two fields belong to `large_trades_subscribe`, where they apply. `assetClasses` (optional, MET-2413) is the window's «asset classes» filter: any of `crypto`, `stablecoins`, `commodities`, `stocks`, `indices`, e.g. `"assetClasses": ["crypto", "stocks"]`; omitted, empty or all five = no filter, an unknown name is refused with an `error` frame naming the field. A `density_map_snapshot` follows the ack, then `density_map_update` batches. Re-subscribing replaces the config: the server acks with `density_map_subscribed` and sends a fresh `density_map_snapshot` of the walls that match the new filters; walls already notified are not replayed as updates. |
| `density_map_unsubscribe` | `{}` | Stop the density map stream (tears down the upstream feed). Idempotent. |
| `large_trades_subscribe` | `{ "exchangeMarkets": [{ "exchange": "binance", "market": "futures" }], "aggregationMs": 500, "minAmountUsd": 100000, "largeCoefficient": 3, "mediumCoefficient": 2, "smallCoefficient": 1, "includedQuoteAssets": ["USDT", "USDC", "OTHER"] }` | Subscribe to aggregated large trade prints. No snapshot — rows are final, append-only; history starts at subscribe time. `aggregationMs` 0–60000 (default 500; `0` = every raw print individually; out of range is refused with an `error` frame naming the field); optional `minAmountUsd` floor (applied by the terminal on top of the venue-side BDS threshold: a row is sent only when it passes both — MET-1832); same `exchangeMarkets` shape and defaults as the density feed. `assetClasses` (optional, MET-2413) is the window's «asset classes» filter: any of `crypto`, `stablecoins`, `commodities`, `stocks`, `indices`, e.g. `"assetClasses": ["crypto", "stocks"]`; omitted, empty or all five = no filter, an unknown name is refused with an `error` frame naming the field. |
| `large_trades_unsubscribe` | `{}` | Stop the large trades stream. Idempotent. |
| `liquidations_subscribe` | `{ "exchanges": ["binance", "bybit", "okx", "bitget", "gate", "htx", "aster", "lighter"], "minNotionalUsd": 1000, "minImpactBps": null, "assetClass": "all", "side": "all", "coin": "", "window": "h1", "backfill": 200 }` | Subscribe to the cross-exchange liquidations feed (futures only). **No MetaBroker login needed.** `exchanges` is required and must be non-empty; `window` (m5 \| m15 \| h1 \| h4 \| h24) affects `totals` / `topTokens` only, never the rows; `backfill` (0–500; out of range is refused with an `error` frame naming the field) is the snapshot row count; `side` filters by the side of the **liquidated** position; `coin` is a case-insensitive prefix on the resolved coin (`BTC`, not `BTCUSDT`); `assetClass` (all \| crypto \| tradfi) matches the class the terminal's Liquidations window shows for the coin — taken from the backend's clusters feed, because the per-event tape carries none (MET-1829) — so a live row of a coin first seen in the session waits up to 2 s for that class before it is sent. A `liquidations_snapshot` follows every subscribe/replace. |
| `liquidations_unsubscribe` | `{}` | Stop the liquidations stream. Idempotent. |

#### Messages you receive

##### Acknowledgements

| Type | Data | When |
|---|---|---|
| `subscribed` | `{ "ConnectionId": 123 }` | After successful connection subscribe |
| `unsubscribed` | `{ "ConnectionId": 123 }` | After successful connection unsubscribe |
| `trade_subscribed` | `{ "ConnectionId": 123, "Ticker": "BTCUSDT", "ZoomIndex": 1 }` | After successful trade subscribe |
| `trade_unsubscribed` | `{ "ConnectionId": 123, "Ticker": "BTCUSDT" }` | After successful trade unsubscribe |
| `orderbook_subscribed` | `{ "ConnectionId": 123, "Ticker": "BTCUSDT", "ZoomIndex": 0, "DepthLevels": 50, "DepthPercent": 0.5 }` | After successful order book subscribe. Echoes any non-null `DepthLevels` / `DepthPercent`. |
| `orderbook_unsubscribed` | `{ "ConnectionId": 123, "Ticker": "BTCUSDT" }` | After successful order book unsubscribe |
| `mark_price_subscribed` | `{ "ConnectionId": 123, "Ticker": "BTCUSDT" }` | After successful mark price subscribe |
| `mark_price_unsubscribed` | `{ "ConnectionId": 123, "Ticker": "BTCUSDT" }` | After successful mark price unsubscribe |
| `index_price_subscribed` | `{ "ConnectionId": 123, "Ticker": "BTCUSDT" }` | After successful index price subscribe |
| `index_price_unsubscribed` | `{ "ConnectionId": 123, "Ticker": "BTCUSDT" }` | After successful index price unsubscribe |
| `funding_subscribed` | `{ "ConnectionId": 123, "Ticker": "BTCUSDT" }` | After successful funding subscribe |
| `funding_unsubscribed` | `{ "ConnectionId": 123, "Ticker": "BTCUSDT" }` | After successful funding unsubscribe |
| `candle_subscribed` | `{ "connectionId": 123, "ticker": "BTCUSDT", "timeFrame": "M5" }` | After successful candle subscribe (camelCase) |
| `candle_unsubscribed` | `{ "connectionId": 123, "ticker": "BTCUSDT", "timeFrame": "M5" }` | After successful candle unsubscribe (camelCase) |
| `ticker_stats_subscribed` | `{ "ConnectionId": 123, "Ticker": "BTCUSDT" }` | After successful 24h values subscribe |
| `ticker_stats_unsubscribed` | `{ "ConnectionId": 123, "Ticker": "BTCUSDT" }` | After successful 24h values unsubscribe |
| `notification_subscribed` | `{}` | After successful notification subscribe (a `notification_snapshot` follows immediately) |
| `notification_unsubscribed` | `{}` | After successful notification unsubscribe |
| `signal_level_subscribed` | `{}` | After successful signal level subscribe (a `signal_levels_snapshot` follows immediately) |
| `signal_level_unsubscribed` | `{}` | After successful signal level unsubscribe |
| `user_level_subscribed` | `{}` | After successful user level subscribe (a `user_levels_snapshot` follows immediately) |
| `user_level_unsubscribed` | `{}` | After successful user level unsubscribe |
| `density_tasks_subscribed` | `{}` | After successful density task subscribe (a `density_tasks_snapshot` follows immediately) |
| `density_tasks_unsubscribed` | `{}` | After successful density task unsubscribe |
| `annotation_subscribed` | `{ "ConnectionId": 123, "Ticker": "BTCUSDT" }` | After successful annotation subscribe (an `annotations_snapshot` follows immediately) |
| `annotation_unsubscribed` | `{ "ConnectionId": 123, "Ticker": "BTCUSDT" }` | After successful annotation unsubscribe |
| `ui_subscribed` | `{}` | After successful UI subscribe (a `ui_snapshot` follows immediately) |
| `ui_unsubscribed` | `{}` | After successful UI unsubscribe |
| `density_map_subscribed` | `{}` | After successful density map subscribe (a `density_map_snapshot` follows immediately) |
| `density_map_unsubscribed` | `{}` | After successful density map unsubscribe |
| `large_trades_subscribed` | `{}` | After successful large trades subscribe (no snapshot — updates follow as trades happen) |
| `large_trades_unsubscribed` | `{}` | After successful large trades unsubscribe |
| `liquidations_subscribed` | `{}` | After successful liquidations subscribe (a `liquidations_snapshot` follows immediately) |
| `liquidations_unsubscribed` | `{}` | After successful liquidations unsubscribe |
| `error` | `{ "error": "..." }` | Invalid message, unknown type, bad connection ID, or missing ticker |

> Acknowledgement echoes are emitted with **PascalCase** field names (they echo the parsed request), unlike the camelCase update payloads below. The `orderbook_subscribed` ack echoes any non-null `DepthLevels` / `DepthPercent`, and echoes `FetchSnapshot` only when it was sent as `false`.

##### Real-time updates

These are pushed automatically after subscribing. You only receive updates for connection IDs you are subscribed to.

**Order update** — sent when an order is created, modified, filled, or cancelled:

```json
{
  "Type": "order_update",
  "Data": {
    "connectionId": 1,
    "orderId": 98765,
    "ticker": "BTCUSDT",
    "side": "Buy",
    "type": "Limit",
    "price": 65000.0,
    "filledPrice": 64980.5,
    "size": 0.01,
    "filledSize": 0.0,
    "fee": 0.0013,
    "feeCurrency": "USDT",
    "status": "New",
    "time": "2025-03-24T14:30:00+00:00"
  }
}
```

| Field | Type | Description |
|---|---|---|
| `connectionId` | integer | Connection this order belongs to |
| `orderId` | integer | Exchange order ID |
| `ticker` | string | Trading pair symbol |
| `side` | string | `"Buy"` or `"Sell"` |
| `type` | string | `"Limit"`, `"Stop"`, `"StopLoss"`, `"TakeProfit"`, `"Market"` |
| `price` | decimal | Order price |
| `filledPrice` | decimal | Average filled price |
| `size` | decimal | Order size |
| `filledSize` | decimal | Filled amount so far |
| `fee` | decimal | Trading fee charged |
| `feeCurrency` | string | Currency the fee is charged in (e.g. `"USDT"`) |
| `status` | string | `"New"`, `"Open"`, `"Closed"` |
| `time` | string | Order creation time (ISO 8601) |

**Position update** — sent when a position is opened, modified, or closed:

```json
{
  "Type": "position_update",
  "Data": {
    "connectionId": 1,
    "positionId": 4321,
    "ticker": "ETHUSDT",
    "side": "Buy",
    "size": 1.5,
    "avgPrice": 3200.00,
    "avgPriceFix": 3200.00,
    "avgPriceDyn": 3195.50,
    "status": "Open"
  }
}
```

| Field | Type | Description |
|---|---|---|
| `connectionId` | integer | Connection this position belongs to |
| `positionId` | integer | Position ID |
| `ticker` | string | Trading pair symbol |
| `side` | string | `"Buy"` (Long) or `"Sell"` (Short) |
| `size` | decimal | Position size |
| `avgPrice` | decimal | Average entry price (same as `avgPriceFix`, kept for backwards compatibility) |
| `avgPriceFix` | decimal | Fixed average price (weighted average of entry orders only) |
| `avgPriceDyn` | decimal | Dynamic average price (adjusted by realized exit profit) |
| `status` | string | `"New"`, `"Open"`, `"Closed"` |

**Balance update** — sent when account balances change (debounced ~500ms):

```json
{
  "Type": "balance_update",
  "Data": {
    "connectionId": 1,
    "balances": [
      { "coin": "USDT", "total": 10000.0, "free": 8500.0, "locked": 1500.0 },
      { "coin": "BTC", "total": 0.5, "free": 0.5, "locked": 0.0 }
    ]
  }
}
```

| Field | Type | Description |
|---|---|---|
| `connectionId` | integer | Connection this balance belongs to |
| `balances` | array | Array of asset balances |
| `balances[].coin` | string | Asset symbol |
| `balances[].total` | decimal | Total balance |
| `balances[].free` | decimal | Available balance |
| `balances[].locked` | decimal | Locked in open orders/positions |

**FinRes update** — sent when financial results are recalculated (after balance or order changes):

```json
{
  "Type": "finres_update",
  "Data": {
    "connectionId": 1,
    "finreses": [
      { "currency": "USDT", "result": 250.50, "fee": 12.30, "funds": 10000.0, "available": 8500.0, "blocked": 1500.0 },
      { "currency": "BTC", "result": 0.005, "fee": 0.0001, "funds": 0.5, "available": 0.5, "blocked": 0.0 }
    ]
  }
}
```

| Field | Type | Description |
|---|---|---|
| `connectionId` | integer | Connection this FinRes belongs to |
| `finreses` | array | Array of per-currency financial results |
| `finreses[].currency` | string | Asset symbol (e.g. `"USDT"`, `"BTC"`) |
| `finreses[].result` | decimal | Profit/loss since connection was initialized |
| `finreses[].fee` | decimal | Accumulated trading fees |
| `finreses[].funds` | decimal | Total balance |
| `finreses[].available` | decimal | Available (free) balance |
| `finreses[].blocked` | decimal | Locked in open orders/positions |

**Trade update** — sent when trades occur for a subscribed ticker:

```json
{
  "Type": "trade_update",
  "Data": {
    "connectionId": 1,
    "ticker": "BTCUSDT",
    "trades": [
      { "price": 65123.50, "size": 0.15, "side": "Buy", "time": "2026-03-16T12:00:01.234+00:00", "highPrice": 65124.00, "lowPrice": 65123.00 },
      { "price": 65123.00, "size": 0.03, "side": "Sell", "time": "2026-03-16T12:00:01.235+00:00", "highPrice": 65123.00, "lowPrice": 65123.00 }
    ]
  }
}
```

| Field | Type | Description |
|---|---|---|
| `connectionId` | integer | Connection this trade data belongs to |
| `ticker` | string | Trading pair symbol |
| `trades` | array | Array of trades in this update |
| `trades[].price` | decimal | Trade price (the latest merged trade when aggregated) |
| `trades[].size` | decimal | Trade size (summed when aggregated) |
| `trades[].side` | string | `"Buy"` or `"Sell"` |
| `trades[].time` | string (ISO) | Trade timestamp |
| `trades[].highPrice` | decimal | Highest price among the trades merged into this entry |
| `trades[].lowPrice` | decimal | Lowest price among the trades merged into this entry |

> **Trade aggregation.** Trades are aggregated server-side using the order book's `AddingTicksForAPeriod` setting (the same value that drives the UI ticks section, default `200` ms; per-(connection, ticker)). Consecutive same-side trades that arrive within the window are merged into one entry — `size` is summed, `price` and `time` track the latest merged trade. A new entry is emitted when the side changes or the window expires. Each entry also carries `highPrice` and `lowPrice` — the highest and lowest price among the trades merged into that entry (the range the price travelled inside the tick), while `price` stays the latest merged trade. Set `AddingTicksForAPeriod = 0` in the order book settings to disable aggregation and receive the raw exchange stream — then every entry has `highPrice == lowPrice == price`. Changes to this setting are picked up live by active subscriptions. When subscribed with `zoomIndex > 1`, entries are re-grouped by zoomed price level and `highPrice` / `lowPrice` are the union of the merged entries' ranges.

**Order book snapshot** — sent once after subscribing, contains the full current order book state:

```json
{
  "Type": "orderbook_snapshot",
  "Data": {
    "connectionId": 1,
    "ticker": "BTCUSDT",
    "asks": [
      { "price": 65124.00, "size": 1.20, "type": "Ask" },
      { "price": 65125.00, "size": 0.85, "type": "Ask" }
    ],
    "bids": [
      { "price": 65123.00, "size": 2.50, "type": "Bid" },
      { "price": 65122.00, "size": 1.10, "type": "Bid" }
    ],
    "bestAsk": { "price": 65124.00, "size": 1.20, "type": "BestAsk" },
    "bestBid": { "price": 65123.00, "size": 2.50, "type": "BestBid" }
  }
}
```

| Field | Type | Description |
|---|---|---|
| `connectionId` | integer | Connection this order book belongs to |
| `ticker` | string | Trading pair symbol |
| `asks` | array | Ask (sell) side of the order book, sorted by price ascending |
| `bids` | array | Bid (buy) side of the order book, sorted by price descending |
| `bestAsk` | object | Best (lowest) ask price level |
| `bestBid` | object | Best (highest) bid price level |
| `asks[]/bids[].price` | decimal | Price level |
| `asks[]/bids[].size` | decimal | Total size at this price level |
| `asks[]/bids[].type` | string | `"Ask"`, `"Bid"`, `"BestAsk"`, or `"BestBid"` |

**Order book update** — sent after the snapshot, contains incremental changes to the order book:

```json
{
  "Type": "orderbook_update",
  "Data": {
    "connectionId": 1,
    "ticker": "BTCUSDT",
    "updates": [
      { "price": 65124.00, "size": 0.90, "type": "Ask" },
      { "price": 65126.00, "size": 0.50, "type": "Ask" },
      { "price": 65123.00, "size": 2.80, "type": "Bid" }
    ]
  }
}
```

| Field | Type | Description |
|---|---|---|
| `connectionId` | integer | Connection this update belongs to |
| `ticker` | string | Trading pair symbol |
| `updates` | array | Changed price levels. A size of `0` means the level was removed. |
| `updates[].price` | decimal | Price level |
| `updates[].size` | decimal | New total size at this level (0 = removed) |
| `updates[].type` | string | `"Ask"`, `"Bid"`, `"BestAsk"`, or `"BestBid"` |

**Mark price update** — sent when the mark price changes for a subscribed ticker (futures only):

```json
{
  "Type": "mark_price_update",
  "Data": {
    "connectionId": 1,
    "ticker": "BTCUSDT",
    "markPrice": 65123.5
  }
}
```

| Field | Type | Description |
|---|---|---|
| `connectionId` | integer | Connection this update belongs to |
| `ticker` | string | Trading pair symbol |
| `markPrice` | decimal | Current mark price |

> Mark price is only published by exchanges that expose a mark price stream (typically futures markets). On exchanges/markets that don't, no `mark_price_update` events arrive — the subscribe ack still succeeds.

**Index price update** — sent when the index price changes for a subscribed ticker (futures only):

```json
{
  "Type": "index_price_update",
  "Data": {
    "connectionId": 1,
    "ticker": "BTCUSDT",
    "indexPrice": 65120.8
  }
}
```

| Field | Type | Description |
|---|---|---|
| `connectionId` | integer | Connection this update belongs to |
| `ticker` | string | Trading pair symbol |
| `indexPrice` | decimal | Current index price |

> Like mark price, index price is only published on markets that expose an index price stream (typically futures). No initial snapshot — only live updates after the subscribe ack.

**Funding update** — sent when funding rate or funding time changes for a subscribed ticker (perpetual futures only):

```json
{
  "Type": "funding_update",
  "Data": {
    "connectionId": 1,
    "ticker": "BTCUSDT",
    "fundingRate": 0.0001,
    "fundingTime": "2026-03-16T16:00:00+00:00"
  }
}
```

| Field | Type | Description |
|---|---|---|
| `connectionId` | integer | Connection this update belongs to |
| `ticker` | string | Trading pair symbol |
| `fundingRate` | decimal | Current funding rate (e.g. `0.0001` = 0.01%) |
| `fundingTime` | string (ISO 8601) | Next funding settlement timestamp |

> Funding is only published on perpetual futures connections; spot and dated futures connections will not emit `funding_update` events even after a successful subscribe.

**Candle update** — the subscribed candle of `candle_subscribe`:

```json
{
  "Type": "candle_update",
  "Data": {
    "connectionId": 1,
    "ticker": "BTCUSDT",
    "timeFrame": "M5",
    "time": "2026-12-22T10:00:00+00:00",
    "open": 65000.0,
    "high": 65120.5,
    "low": 64990.0,
    "close": 65100.0,
    "volume": 1250340.5,
    "closed": false,
    "partial": true
  }
}
```

`time` is the candle's start (UTC), `volume` is in the quote currency. A closed candle is sent with `closed: true`, and again only if a late trade or the venue changes it. `partial: true` marks a candle that was already running when the live data started: it can miss trades, so its volume can be too low.

**Ticker stats update** — the 24h values of `ticker_stats_subscribe`:

```json
{ "Type": "ticker_stats_update", "Data": { "connectionId": 1, "ticker": "BTCUSDT", "priceChangePercent24h": 1.25, "volumeUsdt24h": 1250000000.0 } }
```

**Notification snapshot** — sent once after `notification_subscribe`, contains recent notifications (up to 200):

```json
{
  "Type": "notification_snapshot",
  "Data": {
    "notifications": [
      {
        "type": "Trade",
        "exchange": "Binance",
        "exchangeId": 2,
        "exchangeLogo": "binance.png",
        "market": "USDT-M Futures",
        "marketType": "UsdtFutures",
        "ticker": "BTCUSDT",
        "price": 65000.0,
        "size": 0.5,
        "tabName": "Tab 1",
        "color": "#FF0000",
        "date": "2026-04-13T10:00:00+00:00"
      }
    ]
  }
}
```

**Notification update** — pushed when new notifications arrive (~1 second batches). Covers both native notifications and rows injected via `POST /api/notifications` (for injected rows, `type` carries the supplied `EventType` string verbatim):

```json
{
  "Type": "notification_update",
  "Data": {
    "notifications": [
      { "type": "Trade", "exchange": "Bybit", "ticker": "ETHUSDT", "price": 3200.0, "size": 1.0, "date": "2026-04-13T10:05:00+00:00", ... }
    ]
  }
}
```

| Notification Type | Description |
|---|---|
| `Trade` | Position executed |
| `SignalLevel` | Signal level triggered |
| `BigOrderBookAmount` | Large order book amount detected |
| `BigOrderBookAmount2` | Large order book amount (2) detected |
| `BigTick` | Large volume tick detected |
| `ScreenerNewCoin` | New coin detected by screener |
| *(custom)* | Any free-text event type supplied to `POST /api/notifications` |

| Notification Field | Type | Description |
|---|---|---|
| `type` | string | Notification type (see table above) |
| `exchange` | string | Exchange name |
| `exchangeId` | integer | Exchange ID |
| `exchangeLogo` | string | Exchange logo filename |
| `market` | string | Market name |
| `marketType` | string | Market type |
| `ticker` | string | Trading pair symbol |
| `price` | decimal | Price at the time of the event |
| `size` | decimal | Size/amount |
| `tabName` | string | Tab name where the event originated |
| `color` | string | Connection color |
| `date` | string (ISO) | When the event occurred |

**Signal levels snapshot** — sent once after `signal_level_subscribe`, contains all signal levels. Every level also carries `note` and the seven appearance fields (`null` when unset) — see [Note and appearance](#level-note-and-appearance):

```json
{
  "Type": "signal_levels_snapshot",
  "Data": {
    "signalLevels": [
      {
        "id": 1,
        "connectionId": 1,
        "ticker": "BTCUSDT",
        "price": 95000.00,
        "isTriggered": false,
        "triggerTime": null,
        "triggerRule": "GreaterThanEqual",
        "note": "breakout watch",
        "lineThickness": 2.0,
        "lineStyle": "Dashed",
        "lineColor": "#FFAA00",
        "textSize": null,
        "textColor": null,
        "textAlignment": null,
        "textStyle": null
      }
    ]
  }
}
```

**Signal level placed** — pushed when a new signal level is created:

```json
{
  "Type": "signal_level_placed",
  "Data": {
    "id": 1,
    "connectionId": 1,
    "ticker": "BTCUSDT",
    "price": 95000.00,
    "isTriggered": false,
    "triggerTime": null,
    "triggerRule": "GreaterThanEqual",
    "note": "breakout watch",
    "lineThickness": 2.0,
    "lineStyle": "Dashed",
    "lineColor": "#FFAA00",
    "textSize": null,
    "textColor": null,
    "textAlignment": null,
    "textStyle": null
  }
}
```

**Signal level updated** — pushed when a signal level is modified in place via `PUT .../signal-levels/{Id}` (price and/or rule changed, identity preserved). Same shape as `signal_level_placed`:

```json
{
  "Type": "signal_level_updated",
  "Data": {
    "id": 1,
    "connectionId": 1,
    "ticker": "BTCUSDT",
    "price": 96000.00,
    "isTriggered": false,
    "triggerTime": null,
    "triggerRule": "GreaterThanEqual",
    "note": "breakout watch",
    "lineThickness": 2.0,
    "lineStyle": "Dashed",
    "lineColor": "#FFAA00",
    "textSize": null,
    "textColor": null,
    "textAlignment": null,
    "textStyle": null
  }
}
```

**Signal level triggered** — pushed when a signal level is triggered by market price:

```json
{
  "Type": "signal_level_triggered",
  "Data": {
    "id": 1,
    "triggerTime": "2026-04-13T10:30:00+00:00"
  }
}
```

**Signal level removed** — pushed when a single signal level is removed:

```json
{
  "Type": "signal_level_removed",
  "Data": { "id": 1 }
}
```

**Signal levels removed all** — pushed when all signal levels (for a ticker or globally) are cleared:

```json
{
  "Type": "signal_levels_removed_all",
  "Data": {}
}
```

**Signal levels removed triggered** — pushed when all triggered signal levels are cleared:

```json
{
  "Type": "signal_levels_removed_triggered",
  "Data": {}
}
```

| Signal Level Field | Type | Description |
|---|---|---|
| `id` | integer | Signal level ID |
| `connectionId` | integer | Connection this signal level belongs to |
| `ticker` | string | Trading pair symbol |
| `price` | decimal | Price threshold |
| `isTriggered` | boolean | Whether the signal has been triggered |
| `triggerTime` | string (ISO)? | When triggered (null if not triggered) |
| `triggerRule` | string | `"LessThanEqual"` or `"GreaterThanEqual"` |
| `note` + appearance | — | The note and the seven appearance fields, `null` when unset — see [Note and appearance](#level-note-and-appearance) |

**User levels snapshot** — sent once after `user_level_subscribe`, contains all user levels. `date` is a nullable ISO-8601 timestamp. Every level also carries `note` and the seven appearance fields (`null` when unset) — see [Note and appearance](#level-note-and-appearance):

```json
{
  "Type": "user_levels_snapshot",
  "Data": {
    "userLevels": [
      {
        "id": 1,
        "connectionId": 1,
        "ticker": "BTCUSDT",
        "price": 95000.00,
        "name": "13.04.2026",
        "note": "watch this one",
        "date": null,
        "lineThickness": 2.0,
        "lineStyle": "Dashed",
        "lineColor": "#FFAA00",
        "textSize": null,
        "textColor": null,
        "textAlignment": null,
        "textStyle": null
      }
    ]
  }
}
```

**User level placed** — pushed when a new user level is created (by hand or via the API):

```json
{
  "Type": "user_level_placed",
  "Data": {
    "id": 1,
    "connectionId": 1,
    "ticker": "BTCUSDT",
    "price": 95000.00,
    "name": "13.04.2026",
    "note": "watch this one",
    "date": null,
    "lineThickness": 2.0,
    "lineStyle": "Dashed",
    "lineColor": "#FFAA00",
    "textSize": null,
    "textColor": null,
    "textAlignment": null,
    "textStyle": null
  }
}
```

**User level updated** — pushed when a user level is modified in place (identity preserved). Same shape as `user_level_placed`.

**User level removed** — pushed when one or more user levels are deleted. Removal is a batch (covers both `DELETE .../{Id}` and `DELETE ?Ticker=`), so the ids are carried as an array:

```json
{
  "Type": "user_level_removed",
  "Data": { "ids": [1, 2] }
}
```

**User levels removed all** — pushed when all user levels (globally) are cleared:

```json
{
  "Type": "user_levels_removed_all",
  "Data": {}
}
```

| User Level Field | Type | Description |
|---|---|---|
| `id` | integer | User level ID |
| `connectionId` | integer | Connection this level belongs to |
| `ticker` | string | Trading pair symbol |
| `price` | decimal | Level price |
| `name` | string | Label text |
| `date` | string (ISO)? | Optional timestamp (null for a plain level) |

**Density tasks snapshot / update (MC-1261)** — `density_tasks_snapshot` is sent once after `density_tasks_subscribe`; `density_tasks_update` carries the **whole** list after each change (created, paused, resumed, progress of the eaten %, fired, pulled, failed, deleted — from the API, the window or the task itself). Changes within ~250 ms are coalesced into one update. Each task has the [density task fields](#density-task-info):

```json
{
  "Type": "density_tasks_update",
  "Data": {
    "count": 1,
    "tasks": [
      { "id": 12, "connectionId": 1, "ticker": "BTCUSDT", "densitySide": "Buy", "densityPrice": 95000.0, "thresholdPercent": 70, "action": "Enter", "direction": "Sell", "sizeUsdt": 100.0, "eatenPercent": 42, "status": "Waiting", "reason": "None", "...": "..." }
    ]
  }
}
```

**Annotations snapshot** — sent once after `annotation_subscribe` for that `(connectionId, ticker)`. One-shot: it is **not** re-pushed on change (there is no `annotations_updated` event — re-subscribe or re-issue `GET .../annotations` for fresh state). Same shape and the same **venue prices** as `GET .../annotations`:

```json
{
  "Type": "annotations_snapshot",
  "Data": {
    "connectionId": 1,
    "ticker": "BTCUSDT",
    "lineAnnotations": [
      { "index": 0, "x1": "2026-04-13T10:00:00", "x2": "2026-04-13T12:00:00", "y1": 95000.0, "y2": 96500.0 }
    ],
    "horizontalLineAnnotations": [
      { "index": 0, "y": 94000.0 }
    ],
    "horizontalRayAnnotations": [
      { "index": 0, "y": 97000.0, "x1": "2026-04-13T11:30:00" }
    ],
    "rayAnnotations": [
      { "index": 0, "x1": "2026-04-13T10:00:00", "x2": "2026-04-13T11:00:00", "y1": 94500.0, "y2": 95200.0 }
    ]
  }
}
```

> The `y` / `y1` / `y2` values are venue prices, identical to what `GET .../annotations` returns. If the `ticker` is unknown on the connection or its price increment is ≤ 0, the server emits an `error` frame instead of the snapshot (a socket cannot answer 400) — it never silently returns raw chart axis units.

**UI snapshot** — sent once after `ui_subscribe`. Its `Data` is identical to the `GET /api/ui/state` response (same camelCase shape):

```json
{
  "Type": "ui_snapshot",
  "Data": {
    "windows": [ ... ],
    "standaloneCharts": [ ... ]
  }
}
```

**UI update** — pushed per observed UI change after `ui_subscribe`. The payload carries a `kind` plus kind-specific fields:

| `kind` | When | Data fields |
|---|---|---|
| `tabAdded` | A tab was added to a window | `kind`, `windowId`, `window` (the full window subtree, same shape as one entry of `windows[]`) |
| `documentOpened` | A chart document was opened | `kind`, `documentId`, `externalId`, `connectionId` (null when unbound), `ticker`, `document` (same shape as a state document, `kind: "chart"`) |

```json
{
  "Type": "ui_update",
  "Data": {
    "kind": "tabAdded",
    "windowId": 3,
    "window": { "id": 3, "type": "Workspace", "geometry": { ... }, "monitor": null, "tabs": [ ... ] }
  }
}
```

> **Coverage.** The API observes only Application-layer events, so exactly the two `ui_update` kinds above are delivered today. The following changes are **not** emitted yet (and no polling is used): order-book document opened, ticker changed, window opened/closed, tab removed/activated, document closed/moved, and link-number changes. Clients that need the current state after such a change can re-request `GET /api/ui/state`.

**Density map snapshot / update** — `density_map_snapshot` carries the first-seen walls of the initial upstream snapshot (may be empty — it resolves the loading state); `density_map_update` carries newly seen walls (each wall is reported exactly once, on first sight of its id). Both use the same `notifications[]` shape:

```json
{
  "Type": "density_map_update",
  "Data": {
    "notifications": [
      {
        "id": "0d9c1a9e-7c31-4f0b-9a55-2f6f2b8f11aa",
        "exchange": "Binance",
        "exchangeLogo": "Binance.png",
        "market": "futures",
        "ticker": "BTCUSDT",
        "side": "bid",
        "price": 62000.5,
        "distancePercent": -1.35,
        "sizeUsd": 780000,
        "time": "2026-08-15T12:00:00+00:00"
      }
    ]
  }
}
```

`side` is `ask` (sell wall) or `bid` (buy wall); `distancePercent` is the wall's distance from the current price (±, capped ±10); `market` is `spot` or `futures`.

**Large trades update** — aggregated trade prints, append-only (no snapshot; rows are never updated or removed):

```json
{
  "Type": "large_trades_update",
  "Data": {
    "trades": [
      {
        "id": "5b2f7c31-9a55-4f0b-8f11-0d9c1a9eaa22",
        "exchange": "Binance",
        "exchangeLogo": "Binance.png",
        "market": "futures",
        "ticker": "BTCUSDT",
        "side": "buy",
        "minPrice": 62712.9,
        "maxPrice": 62736.7,
        "sizeUsd": 188139.4,
        "tradeCount": 17,
        "category": "medium",
        "time": "2026-08-15T12:00:00+00:00"
      }
    ]
  }
}
```

`minPrice` / `maxPrice` span the prints merged into the aggregation window (`minPrice == maxPrice` and `tradeCount == 1` when `aggregationMs` is `0`); `category` is `small` / `medium` / `large` per the configured coefficients.

**Liquidations snapshot / update / metadata** — `liquidations_snapshot` follows every subscribe/replace (backfill rows + aggregates; may be empty), `liquidations_update` carries live rows batched newest-first, and `liquidations_metadata` refreshes the aggregates on every upstream map tick (sub-second) for the configured `window`:

```json
{
  "Type": "liquidations_snapshot",
  "Data": {
    "liquidations": [
      {
        "time": "2026-08-15T12:00:00+00:00",
        "exchange": "bybit",
        "symbol": "BTCUSDT",
        "coin": "BTC",
        "side": "short",
        "assetClass": "crypto",
        "price": 64230.5,
        "size": 0.012,
        "notionalUsd": 770.77,
        "impactBps": 0.01
      }
    ],
    "totals": { "longUsd": 1250430.55, "shortUsd": 84210.0, "longCount": 37, "shortCount": 4 },
    "topTokens": [
      { "token": "BTC", "longUsd": 900000.0, "shortUsd": 50000.0, "longCount": 20, "shortCount": 2 }
    ]
  }
}
```

`side` is the side of the **liquidated** position (`long` = longs got liquidated, price fell); `impactBps` is `null` when the market's 24h turnover is unknown; `totals` may be `null`. `liquidations_update` carries only `liquidations[]`; `liquidations_metadata` carries only `totals` + `topTokens[]` (top 10 tokens by combined USD, biggest first).

#### Lifecycle

| Event | Behavior |
|---|---|
| Client connects | Session created. No updates flow until subscribe. |
| Subscribe (valid connection ID) | Server responds `subscribed`. Order, position, balance, and finres updates start flowing. |
| Subscribe (invalid connection ID) | Server responds `error`. No subscription created. |
| Subscribe (already subscribed) | Idempotent — responds `subscribed` again, no duplicate events. |
| Unsubscribe | Server responds `unsubscribed`. Updates stop for that connection. |
| Trade/orderbook subscribe (valid) | Server responds `trade_subscribed` / `orderbook_subscribed`. Market data starts flowing for that connection + ticker. |
| Trade/orderbook subscribe (invalid) | Server responds `error`. No subscription created. |
| Trade/orderbook subscribe (duplicate) | Idempotent — responds with confirmation, no duplicate events. |
| Trade/orderbook unsubscribe | Server responds `trade_unsubscribed` / `orderbook_unsubscribed`. Market data stops for that connection + ticker. |
| Mark price / index price / funding subscribe (valid) | Server responds `mark_price_subscribed` / `index_price_subscribed` / `funding_subscribed`. Updates start flowing as the exchange publishes them (no initial snapshot). |
| Mark price / index price / funding subscribe (invalid) | Server responds `error`. No subscription created. |
| Mark price / index price / funding subscribe (duplicate) | Idempotent — responds with confirmation, no duplicate events. |
| Mark price / index price / funding unsubscribe | Server responds `mark_price_unsubscribed` / `index_price_unsubscribed` / `funding_unsubscribed`. Updates stop for that connection + ticker. |
| Notification subscribe | Server responds `notification_subscribed`. Sends snapshot of recent notifications, then live updates. |
| Notification unsubscribe | Server responds `notification_unsubscribed`. Notification updates stop. |
| Signal level subscribe | Server responds `signal_level_subscribed`. Sends snapshot of all signal levels, then live events (placed, updated, triggered, removed). |
| Signal level unsubscribe | Server responds `signal_level_unsubscribed`. Signal level updates stop. |
| User level subscribe | Server responds `user_level_subscribed`. Sends snapshot of all user levels, then live events (placed, updated, removed). |
| User level unsubscribe | Server responds `user_level_unsubscribed`. User level updates stop. |
| Density task subscribe | Server responds `density_tasks_subscribed`. Sends a `density_tasks_snapshot` of every task, then a `density_tasks_update` (the whole list) after each change, coalesced ~250 ms. |
| Density task unsubscribe | Server responds `density_tasks_unsubscribed`. Density task updates stop. |
| Annotation subscribe (valid) | Server responds `annotation_subscribed`, immediately followed by a one-shot `annotations_snapshot`. No further pushes — re-subscribe for fresh state. |
| Annotation subscribe (unknown ticker / bad increment) | Server responds `annotation_subscribed`, then emits an `error` frame instead of the snapshot. |
| UI subscribe | Server responds `ui_subscribed`. Sends a `ui_snapshot`, then `ui_update` events per observed change. |
| UI unsubscribe | Server responds `ui_unsubscribed`. UI updates stop. |
| Client disconnects | All subscriptions (connection-level, market data, notifications, signal levels, user levels, annotations, UI) are cleaned up automatically. Exchange market data subscriptions are released when no more clients need them. |
| Multiple connections | A single client can subscribe to multiple connection IDs simultaneously. |
| Multiple tickers | A single client can subscribe to trades/order book for multiple tickers on the same or different connections. |
| Multiple clients | Multiple clients can subscribe to the same connection ID or ticker. Each receives its own copy of events. |

#### Error messages

| Condition | Error message |
|---|---|
| Subscribe to non-existent connection | `Connection {id} not found or not active` |
| Trade/orderbook subscribe with missing ticker | `Ticker is required for trade subscription` / `Ticker is required for order book subscription` |
| Trade/orderbook subscribe with invalid connection | `Connection {id} not found or not active` |
| Mark price / index price / funding subscribe with missing ticker | `Ticker is required for mark price subscription` / `Ticker is required for index price subscription` / `Ticker is required for funding subscription` |
| Mark price / index price / funding subscribe with invalid connection | `Connection {id} not found or not active` |
| Annotation subscribe with missing ticker | `Ticker is required for annotation subscription` |
| Annotation subscribe with invalid connection | `Connection {id} not found or not active` |
| Annotation subscribe with unknown ticker or price increment ≤ 0 | `Ticker '{ticker}' not found on connection {connectionId}` (emitted instead of the snapshot) |
| Density task subscribe failed | `Failed to subscribe to density tasks` |
| Candle subscribe with missing ticker / bad `timeFrame` | `Ticker is required for a candle subscription` / `'timeFrame' is required: …` |
| Candle unsubscribe without `ticker` or `timeFrame` | `'ticker' and 'timeFrame' are required to unsubscribe from candles` |
| 24h values subscribe with missing ticker | `Ticker is required for a 24h ticker values subscription` |
| Candle / 24h values subscribe with invalid connection | `Connection {id} not found or not active` |
| Unknown message type | `Unknown message type: {type}` |
| Invalid JSON | `Invalid message format` |

---

## Ticker pattern format

The `TickerPattern` string follows the **TradingView-style** format:

```
EXCHANGE:SYMBOL.suffix
```

| Part       | Required | Description                                                                 |
|------------|----------|-----------------------------------------------------------------------------|
| `EXCHANGE` | no       | Exchange name (case-insensitive), e.g. `BINANCE`, `BYBIT`, `OKX`. Separated from the symbol by `:`. If omitted, the colon is also omitted. |
| `SYMBOL`   | yes      | Trading pair symbol, e.g. `BTCUSDT`, `ETH-USDT`. May contain letters, digits, `_`, `/`, `-`, `$`, and `:`. |
| `.suffix`  | no       | Single-letter market type suffix preceded by a dot.                         |

### Market type suffixes

| Suffix | Market type |
|--------|-------------|
| `.p`   | Futures     |
| `.m`   | Margin      |
| `.o`   | Options     |
| *(none)* | Spot      |

### Pattern examples

| Pattern                          | Exchange    | Symbol          | Market  |
|----------------------------------|-------------|-----------------|---------|
| `BINANCE:BTCUSDT.p`             | Binance     | BTCUSDT         | Futures |
| `BYBIT:ETHUSDT`                 | Bybit       | ETHUSDT         | Spot    |
| `OKX:BTC-USDT.m`                | OKX         | BTC-USDT        | Margin  |
| `BINANCE:BTCUSDT.o`             | Binance     | BTCUSDT         | Options |
| `HYPERLIQUID:BTCUSDT.p`         | HyperLiquid | BTCUSDT         | Futures |
| `HYPERLIQUID:cash:HOODUSDT0.p`  | HyperLiquid | cash:HOODUSDT0  | Futures |
| `BTCUSDT.p`                     | *(none)*    | BTCUSDT         | Futures |
| `BTCUSDT`                       | *(none)*    | BTCUSDT         | Spot    |

> **Note:** The exchange name in the pattern is matched case-insensitively against the exchange names listed in [Exchange values](#exchange-values) below.

### Symbol resolution

The symbol part of the pattern is flexible — MetaScalp automatically tries several normalizations to find a match:

| Step | Transformation | Example |
|------|---------------|---------|
| 1 | As-is (exact match) | `cash:HOODUSDT0` → `cash:HOODUSDT0` |
| 2 | Uppercase | `btcusdt` → `BTCUSDT` |
| 3 | Strip separators (`-`, `_`, `/`) | `ETH/USDT` → `ETHUSDT`, `SOL_USDT` → `SOLUSDT`, `BTC-USDT` → `BTCUSDT` |
| 4 | Strip separators + uppercase | `eth/usdt` → `ETHUSDT` |
| 5 | Remove `SWAP` suffix | `BTCUSDTSWAP` → `BTCUSDT` |
| 6 | Preserve prefix before `:`, uppercase the rest | `cash:hoodUSDT0` → `cash:HOODUSDT0` |

This means you can pass symbols in **any case** and with or without common separators (`-`, `_`, `/`) — the API will find the correct ticker.

---

## Exchange values

| Value | Exchange     | Notes |
|-------|-------------|-------|
| 1     | Ftx         | Defunct exchange; retained for back-compat. |
| 2     | Binance     | |
| 3     | GateIo      | |
| 4     | Bybit       | Classic / Standard API. |
| 5     | KuCoin      | |
| 6     | BybitUta    | Bybit Unified Trading Account. |
| 7     | Bitget      | |
| 8     | Mexc        | |
| 9     | CommEx      | |
| 10    | Okx         | |
| 11    | BingX       | |
| 12    | HTX         | |
| 13    | BitMart     | |
| 14    | LBank       | |
| 15    | HyperLiquid | |
| 16    | UpBit       | |
| 17    | AsterDex    | |
| 18    | Moex        | |
| 19    | Lighter     | |
| 20    | XT          | |
| 21    | EdgeX       | |
| 22    | Bitunix     | |
| 23    | Ourbit      | |
| 24    | Whitebit    | |
| 25    | Blofin      | |
| 26    | Weex        | |
| 27    | TBank       | |
| 28    | Phemex      | |
| 29    | Dydx        | |
| 30    | Bitfinex    | |
| 31    | Coinbase    | |
| 32    | Kraken      | |
| 33    | ApexOmni    | |
| 34    | Toobit      | |
| 35    | OrangeX     | |
| 36    | Bitmex      | |
| 37    | Bitrue      | |
| 38    | Bithumb     | |
| 39    | CoinW       | |
| 40    | Gemini      | |
| 41    | Grvt        | |
| 42    | Polymarket  | |

## MarketType values

| Value | Type           | Description |
|-------|----------------|-------------|
| 0     | Spot           | Spot trading |
| 1     | Futures        | Generic futures (use when the exchange does not distinguish subtypes) |
| 2     | UsdtFutures    | USDT-margined futures (e.g. Binance USDT-M) |
| 3     | CoinFutures    | Coin-margined futures (e.g. Binance COIN-M) |
| 4     | InverseFutures | Inverse futures contracts |
| 5     | UsdtPerpetual  | USDT perpetual swaps |
| 6     | UsdcPerpetual  | USDC perpetual swaps |
| 7     | Margin         | Margin (cross/isolated) |
| 8     | Options        | Options contracts |
| 9     | Stock          | Stock / equity markets |
| 10    | Alpha          | Binance Alpha market |
| 11    | Bond           | Bond markets |
| 12    | Currency       | Currency markets |
| 13    | Prediction     | Prediction markets (e.g. Polymarket) |

**Which market type should I use?** If you are unsure, use the `TickerPattern` approach (Option A) instead — the `.p` suffix automatically resolves to the correct futures type for the given exchange. If you must use explicit fields, the most common choice for perpetual futures is `2` (UsdtFutures).

> **Note:** When no connection of exactly the requested market type is open, MetaScalp takes the first connection (in the user's connection order) of the same market group on that exchange: `Futures` = any futures or perpetual type (`UsdtFutures`, `CoinFutures`, `InverseFutures`, `UsdtPerpetual`, `UsdcPerpetual`), `Spot` = Spot or Stock; every other market only itself. It never falls back to another market class (an Options connection never answers a Futures request). The exact ticker is matched first; on an Options connection a search hit with another name is not accepted.

## ClusterTimeFrame values

| Value | Period     |
|-------|------------|
| `S30` | 30 seconds |
| `M1`  | 1 minute   |
| `M5`  | 5 minutes  |
| `M10` | 10 minutes |
| `M15` | 15 minutes |
| `M30` | 30 minutes |
| `H1`  | 1 hour     |
| `D1`  | 1 day      |

Pass the string value (e.g. `M5`) as the `TimeFrame` query parameter.

---

## Integration examples

### JavaScript (browser)

```javascript
async function discoverMetaScalp() {
  for (let port = 17845; port <= 17855; port++) {
    try {
      const r = await fetch(`http://127.0.0.1:${port}/ping`);
      if (r.ok) {
        const data = await r.json();
        if (data.app === "MetaScalp") return port;
      }
    } catch {}
  }
  return null;
}

async function getConnections(port) {
  const r = await fetch(`http://127.0.0.1:${port}/api/connections`);
  return r.json();
}

async function getTickers(port, ConnectionId, refresh = false) {
  const qs = refresh ? '?Refresh=true' : '';
  const r = await fetch(`http://127.0.0.1:${port}/api/connections/${ConnectionId}/tickers${qs}`);
  return r.json();
}

async function getBalance(port, ConnectionId) {
  const r = await fetch(`http://127.0.0.1:${port}/api/connections/${ConnectionId}/balance`);
  return r.json();
}

async function getOpenOrders(port, ConnectionId, ticker) {
  const r = await fetch(`http://127.0.0.1:${port}/api/connections/${ConnectionId}/orders?Ticker=${ticker}`);
  return r.json();
}

async function getPositions(port, ConnectionId) {
  const r = await fetch(`http://127.0.0.1:${port}/api/connections/${ConnectionId}/positions`);
  return r.json();
}

async function placeOrder(port, ConnectionId, order) {
  const r = await fetch(`http://127.0.0.1:${port}/api/connections/${ConnectionId}/orders`, {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify(order)
  });
  return r.json();
}

async function cancelOrder(port, ConnectionId, ticker, OrderId, type = 0) {
  const r = await fetch(`http://127.0.0.1:${port}/api/connections/${ConnectionId}/orders/cancel`, {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify({ Ticker: ticker, OrderId, Type: type })
  });
  return r.json();
}

async function cancelAllOrders(port, ConnectionId, ticker) {
  const r = await fetch(`http://127.0.0.1:${port}/api/connections/${ConnectionId}/orders/cancel-all`, {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify({ Ticker: ticker })
  });
  return r.json();
}

async function getClusterSnapshot(port, ConnectionId, ticker, timeFrame, zoomIndex = 1, columns = 0) {
  const params = new URLSearchParams({ Ticker: ticker, TimeFrame: timeFrame, ZoomIndex: zoomIndex });
  if (columns > 0) params.set("Columns", columns); // history depth, up to 100 (default: backend page of 10)
  const r = await fetch(`http://127.0.0.1:${port}/api/connections/${ConnectionId}/cluster-snapshot?${params}`);
  return r.json();
}

async function getSignalLevels(port, ConnectionId, ticker) {
  const r = await fetch(`http://127.0.0.1:${port}/api/connections/${ConnectionId}/signal-levels?Ticker=${ticker}`);
  return r.json();
}

async function placeSignalLevel(port, ConnectionId, ticker, price) {
  const r = await fetch(`http://127.0.0.1:${port}/api/connections/${ConnectionId}/signal-levels`, {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify({ Ticker: ticker, Price: price })
  });
  return r.json();
}

async function removeSignalLevel(port, ConnectionId, signalLevelId) {
  const r = await fetch(`http://127.0.0.1:${port}/api/connections/${ConnectionId}/signal-levels/${signalLevelId}`, {
    method: "DELETE"
  });
  return r.json();
}

async function getOrderBookSettings(port, ConnectionId, ticker) {
  const r = await fetch(`http://127.0.0.1:${port}/api/connections/${ConnectionId}/orderbook-settings?Ticker=${ticker}`);
  return r.json();
}

async function updateOrderBookSettings(port, ConnectionId, ticker, settings) {
  const r = await fetch(`http://127.0.0.1:${port}/api/connections/${ConnectionId}/orderbook-settings?Ticker=${ticker}`, {
    method: "PUT",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify(settings)
  });
  return r.json();
}

async function changeTickerByPattern(port, TickerPattern, binding) {
  const body = { TickerPattern };
  if (binding) body.Binding = binding;
  const r = await fetch(`http://127.0.0.1:${port}/api/change-ticker`, {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify(body)
  });
  return r.json();
}

// Usage
const port = await discoverMetaScalp();
if (port) {
  // Discover connections
  const { connections } = await getConnections(port);
  const conn = connections[0]; // pick first connection (items are PascalCase: conn.Id, conn.Name, …)

  // Query data
  const tickers = await getTickers(port, conn.Id);
  const balance = await getBalance(port, conn.Id);
  const orders = await getOpenOrders(port, conn.Id, "BTCUSDT");
  const positions = await getPositions(port, conn.Id);

  // Place a limit buy order
  const result = await placeOrder(port, conn.Id, {
    Ticker: "BTCUSDT",
    Side: 1,
    Price: 65000.00,
    Size: 0.01,
    Type: 0
  });

  // Get cluster snapshot (5-minute timeframe, 2x zoom)
  const clusters = await getClusterSnapshot(port, conn.Id, "BTCUSDT", "M5", 2);

  // Signal levels
  const levels = await getSignalLevels(port, conn.Id, "BTCUSDT");
  await placeSignalLevel(port, conn.Id, "BTCUSDT", 95000.00);
  await removeSignalLevel(port, conn.Id, 1);

  // Order book settings
  const obSettings = await getOrderBookSettings(port, conn.Id, "BTCUSDT");
  await updateOrderBookSettings(port, conn.Id, "BTCUSDT", { LargeAmountUsd: 50000, RowHeight: 14 });

  // Switch ticker in UI
  await changeTickerByPattern(port, "BINANCE:BTCUSDT.p", "001");
}
```

### Python

```python
import requests

def discover_metascalp():
    for port in range(17845, 17856):
        try:
            r = requests.get(f"http://127.0.0.1:{port}/ping", timeout=0.5)
            if r.ok and r.json().get("app") == "MetaScalp":
                return port
        except requests.ConnectionError:
            continue
    return None

def get_connections(port):
    r = requests.get(f"http://127.0.0.1:{port}/api/connections")
    return r.json()

def get_tickers(port, connection_id, refresh=False):
    params = {"Refresh": "true"} if refresh else {}
    r = requests.get(f"http://127.0.0.1:{port}/api/connections/{connection_id}/tickers", params=params)
    return r.json()

def get_balance(port, connection_id):
    r = requests.get(f"http://127.0.0.1:{port}/api/connections/{connection_id}/balance")
    return r.json()

def get_open_orders(port, connection_id, ticker):
    r = requests.get(f"http://127.0.0.1:{port}/api/connections/{connection_id}/orders",
                     params={"Ticker": ticker})
    return r.json()

def get_positions(port, connection_id):
    r = requests.get(f"http://127.0.0.1:{port}/api/connections/{connection_id}/positions")
    return r.json()

def place_order(port, connection_id, ticker, side, price, size, order_type=0, reduce_only=False):
    payload = {
        "Ticker": ticker,
        "Side": side,
        "Price": price,
        "Size": size,
        "Type": order_type,
        "ReduceOnly": reduce_only
    }
    r = requests.post(f"http://127.0.0.1:{port}/api/connections/{connection_id}/orders",
                      json=payload)
    return r.json()

def cancel_order(port, connection_id, ticker, order_id, order_type=0):
    payload = {"Ticker": ticker, "OrderId": order_id, "Type": order_type}
    r = requests.post(f"http://127.0.0.1:{port}/api/connections/{connection_id}/orders/cancel",
                      json=payload)
    return r.json()

def cancel_all_orders(port, connection_id, ticker):
    payload = {"Ticker": ticker}
    r = requests.post(f"http://127.0.0.1:{port}/api/connections/{connection_id}/orders/cancel-all",
                      json=payload)
    return r.json()

def get_cluster_snapshot(port, connection_id, ticker, time_frame, zoom_index=1, columns=0):
    params = {"Ticker": ticker, "TimeFrame": time_frame, "ZoomIndex": zoom_index}
    if columns > 0:
        params["Columns"] = columns  # history depth, up to 100 (default: backend page of 10)
    r = requests.get(f"http://127.0.0.1:{port}/api/connections/{connection_id}/cluster-snapshot",
                     params=params)
    return r.json()

def get_signal_levels(port, connection_id, ticker):
    r = requests.get(f"http://127.0.0.1:{port}/api/connections/{connection_id}/signal-levels",
                     params={"Ticker": ticker})
    return r.json()

def place_signal_level(port, connection_id, ticker, price):
    payload = {"Ticker": ticker, "Price": price}
    r = requests.post(f"http://127.0.0.1:{port}/api/connections/{connection_id}/signal-levels",
                      json=payload)
    return r.json()

def remove_signal_level(port, connection_id, signal_level_id):
    r = requests.delete(f"http://127.0.0.1:{port}/api/connections/{connection_id}/signal-levels/{signal_level_id}")
    return r.json()

def get_orderbook_settings(port, connection_id, ticker):
    r = requests.get(f"http://127.0.0.1:{port}/api/connections/{connection_id}/orderbook-settings",
                     params={"Ticker": ticker})
    return r.json()

def update_orderbook_settings(port, connection_id, ticker, **settings):
    r = requests.put(f"http://127.0.0.1:{port}/api/connections/{connection_id}/orderbook-settings",
                     params={"Ticker": ticker}, json=settings)
    return r.json()

def change_ticker_by_pattern(port, ticker_pattern, binding=None):
    payload = {"TickerPattern": ticker_pattern}
    if binding:
        payload["Binding"] = binding
    r = requests.post(f"http://127.0.0.1:{port}/api/change-ticker", json=payload)
    return r.json()

def open_combo(port, ticker):
    r = requests.post(f"http://127.0.0.1:{port}/api/combo", json={"Ticker": ticker})
    return r.json()

# Usage
port = discover_metascalp()
if port:
    # Discover connections
    data = get_connections(port)
    conn = data["connections"][0]  # pick first connection (items are PascalCase: conn["Id"], conn["Name"], …)

    # Query data
    tickers = get_tickers(port, conn["Id"])
    balance = get_balance(port, conn["Id"])
    orders = get_open_orders(port, conn["Id"], "BTCUSDT")
    positions = get_positions(port, conn["Id"])

    # Place a limit buy order
    result = place_order(port, conn["Id"], "BTCUSDT", side=1, price=65000.00, size=0.01)

    # Get cluster snapshot (5-minute timeframe, 2x zoom)
    clusters = get_cluster_snapshot(port, conn["Id"], "BTCUSDT", "M5", zoom_index=2)

    # Signal levels
    levels = get_signal_levels(port, conn["Id"], "BTCUSDT")
    place_signal_level(port, conn["Id"], "BTCUSDT", price=95000.00)
    remove_signal_level(port, conn["Id"], signal_level_id=1)

    # Order book settings
    ob_settings = get_orderbook_settings(port, conn["Id"], "BTCUSDT")
    update_orderbook_settings(port, conn["Id"], "BTCUSDT", LargeAmountUsd=50000, RowHeight=14)

    # Switch ticker in UI
    change_ticker_by_pattern(port, "BINANCE:BTCUSDT.p", binding="001")
```

### JavaScript — WebSocket

```javascript
// Discover the WebSocket port
async function discoverMetaScalpSocket() {
  for (let port = 17845; port <= 17855; port++) {
    try {
      const ws = new WebSocket(`ws://127.0.0.1:${port}/`);
      const result = await new Promise((resolve) => {
        ws.onopen = () => { ws.close(); resolve(port); };
        ws.onerror = () => resolve(null);
        setTimeout(() => { try { ws.close(); } catch {} resolve(null); }, 800);
      });
      if (result) return result;
    } catch {}
  }
  return null;
}

// Connect and subscribe to real-time updates
const port = await discoverMetaScalpSocket();
const ws = new WebSocket(`ws://127.0.0.1:${port}/`);

ws.onopen = () => {
  console.log("Connected to MetaScalp socket");

  // Subscribe to connection ID 1 (orders, positions, balances, finres)
  ws.send(JSON.stringify({
    Type: "subscribe",
    Data: { connectionId: 1 }
  }));

  // Subscribe to trades for BTCUSDT on connection 1
  ws.send(JSON.stringify({
    Type: "trade_subscribe",
    Data: { connectionId: 1, ticker: "BTCUSDT", zoomIndex: 1 }
  }));

  // Subscribe to order book for BTCUSDT on connection 1.
  // zoomIndex aggregates prices; depthLevels caps the snapshot; depthPercent narrows
  // both snapshot and updates to a band around best ask / best bid.
  ws.send(JSON.stringify({
    Type: "orderbook_subscribe",
    Data: { connectionId: 1, ticker: "BTCUSDT", zoomIndex: 0, depthLevels: 50, depthPercent: 0.5 }
  }));

  // Subscribe to mark price + funding rate for BTCUSDT on connection 1 (futures only)
  ws.send(JSON.stringify({
    Type: "mark_price_subscribe",
    Data: { connectionId: 1, ticker: "BTCUSDT" }
  }));
  ws.send(JSON.stringify({
    Type: "funding_subscribe",
    Data: { connectionId: 1, ticker: "BTCUSDT" }
  }));
};

ws.onmessage = (event) => {
  const msg = JSON.parse(event.data);

  switch (msg.Type) {
    case "subscribed":
      console.log(`Subscribed to connection ${msg.Data.ConnectionId}`);
      break;
    case "trade_subscribed":
      console.log(`Subscribed to trades for ${msg.Data.Ticker} on connection ${msg.Data.ConnectionId}`);
      break;
    case "orderbook_subscribed":
      console.log(`Subscribed to order book for ${msg.Data.Ticker} on connection ${msg.Data.ConnectionId}`);
      break;
    case "order_update":
      console.log("Order update:", msg.Data);
      // { connectionId, orderId, ticker, side, type, price, filledPrice, size, filledSize, fee, feeCurrency, status, time }
      break;
    case "position_update":
      console.log("Position update:", msg.Data);
      // { connectionId, positionId, ticker, side, size, avgPrice, avgPriceFix, avgPriceDyn, status }
      break;
    case "balance_update":
      console.log("Balance update:", msg.Data);
      // { connectionId, balances: [{ coin, total, free, locked }] }
      break;
    case "finres_update":
      console.log("FinRes update:", msg.Data);
      // { connectionId, finreses: [{ currency, result, fee, funds, available, blocked }] }
      break;
    case "trade_update":
      console.log("Trade update:", msg.Data);
      // { connectionId, ticker, trades: [{ price, size, side, time, highPrice, lowPrice }] }
      break;
    case "orderbook_snapshot":
      console.log("Order book snapshot:", msg.Data);
      // { connectionId, ticker, asks: [...], bids: [...], bestAsk, bestBid }
      break;
    case "orderbook_update":
      console.log("Order book update:", msg.Data);
      // { connectionId, ticker, updates: [{ price, size, type }] }
      break;
    case "mark_price_update":
      console.log("Mark price update:", msg.Data);
      // { connectionId, ticker, markPrice }
      break;
    case "index_price_update":
      console.log("Index price update:", msg.Data);
      // { connectionId, ticker, indexPrice }
      break;
    case "funding_update":
      console.log("Funding update:", msg.Data);
      // { connectionId, ticker, fundingRate, fundingTime }
      break;
    case "notification_snapshot":
      console.log("Notification snapshot:", msg.Data);
      // { notifications: [{ type, exchange, ticker, price, size, date, ... }] }
      break;
    case "notification_update":
      console.log("New notifications:", msg.Data);
      // { notifications: [{ type, exchange, ticker, price, size, date, ... }] }
      break;
    case "signal_levels_snapshot":
      console.log("Signal levels snapshot:", msg.Data);
      // { signalLevels: [{ id, connectionId, ticker, price, isTriggered, triggerTime, triggerRule }] }
      break;
    case "signal_level_placed":
      console.log("Signal level placed:", msg.Data);
      break;
    case "signal_level_triggered":
      console.log("Signal level triggered:", msg.Data);
      break;
    case "signal_level_removed":
      console.log("Signal level removed:", msg.Data);
      break;
    case "error":
      console.error("Socket error:", msg.Data.error);
      break;
  }
};

ws.onclose = () => console.log("Disconnected");

// Later: unsubscribe from market data
ws.send(JSON.stringify({
  Type: "trade_unsubscribe",
  Data: { connectionId: 1, ticker: "BTCUSDT" }
}));
ws.send(JSON.stringify({
  Type: "orderbook_unsubscribe",
  Data: { connectionId: 1, ticker: "BTCUSDT" }
}));

// Unsubscribe from connection updates
ws.send(JSON.stringify({
  Type: "unsubscribe",
  Data: { connectionId: 1 }
}));
```

### Python — WebSocket

```python
import asyncio
import json
import websockets

async def discover_metascalp_socket():
    for port in range(17845, 17856):
        try:
            async with websockets.connect(f"ws://127.0.0.1:{port}/", open_timeout=1) as ws:
                await ws.close()
                return port
        except (ConnectionRefusedError, OSError, asyncio.TimeoutError):
            continue
    return None

async def listen_updates(connection_id, ticker="BTCUSDT"):
    port = await discover_metascalp_socket()
    if not port:
        print("MetaScalp socket server not found")
        return

    async with websockets.connect(f"ws://127.0.0.1:{port}/") as ws:
        # Subscribe to connection-level updates (orders, positions, balances, finres)
        await ws.send(json.dumps({
            "Type": "subscribe",
            "Data": {"connectionId": connection_id}
        }))

        # Subscribe to trades for a specific ticker
        await ws.send(json.dumps({
            "Type": "trade_subscribe",
            "Data": {"connectionId": connection_id, "ticker": ticker, "zoomIndex": 1}
        }))

        # Subscribe to order book for the same ticker.
        # zoomIndex / depthLevels / depthPercent are optional — see orderbook_subscribe notes.
        await ws.send(json.dumps({
            "Type": "orderbook_subscribe",
            "Data": {"connectionId": connection_id, "ticker": ticker, "zoomIndex": 0, "depthLevels": 50, "depthPercent": 0.5}
        }))

        # Subscribe to mark price + funding rate (futures only — no events on spot)
        await ws.send(json.dumps({
            "Type": "mark_price_subscribe",
            "Data": {"connectionId": connection_id, "ticker": ticker}
        }))
        await ws.send(json.dumps({
            "Type": "funding_subscribe",
            "Data": {"connectionId": connection_id, "ticker": ticker}
        }))

        # Listen for updates
        async for raw in ws:
            msg = json.loads(raw)
            msg_type = msg["Type"]

            if msg_type == "subscribed":
                print(f"Subscribed to connection {msg['Data']['ConnectionId']}")
            elif msg_type == "trade_subscribed":
                print(f"Subscribed to trades for {msg['Data']['Ticker']}")
            elif msg_type == "orderbook_subscribed":
                print(f"Subscribed to order book for {msg['Data']['Ticker']}")
            elif msg_type == "order_update":
                print(f"Order: {msg['Data']}")
            elif msg_type == "position_update":
                print(f"Position: {msg['Data']}")
            elif msg_type == "balance_update":
                print(f"Balance: {msg['Data']}")
            elif msg_type == "finres_update":
                print(f"FinRes: {msg['Data']}")
            elif msg_type == "trade_update":
                print(f"Trades: {msg['Data']}")
                # { connectionId, ticker, trades: [{ price, size, side, time, highPrice, lowPrice }] }
            elif msg_type == "orderbook_snapshot":
                print(f"Order book snapshot: {len(msg['Data'].get('asks', []))} asks, {len(msg['Data'].get('bids', []))} bids")
                # { connectionId, ticker, asks, bids, bestAsk, bestBid }
            elif msg_type == "orderbook_update":
                print(f"Order book update: {len(msg['Data'].get('updates', []))} levels changed")
                # { connectionId, ticker, updates: [{ price, size, type }] }
            elif msg_type == "mark_price_update":
                print(f"Mark price: {msg['Data']['ticker']} = {msg['Data']['markPrice']}")
                # { connectionId, ticker, markPrice }
            elif msg_type == "index_price_update":
                print(f"Index price: {msg['Data']['ticker']} = {msg['Data']['indexPrice']}")
                # { connectionId, ticker, indexPrice }
            elif msg_type == "funding_update":
                print(f"Funding: {msg['Data']['ticker']} rate={msg['Data']['fundingRate']} at {msg['Data']['fundingTime']}")
                # { connectionId, ticker, fundingRate, fundingTime }
            elif msg_type == "notification_snapshot":
                print(f"Notification snapshot: {len(msg['Data'].get('notifications', []))} notifications")
                # { notifications: [{ type, exchange, ticker, price, size, date, ... }] }
            elif msg_type == "notification_update":
                print(f"New notifications: {len(msg['Data'].get('notifications', []))} items")
                # { notifications: [{ type, exchange, ticker, price, size, date, ... }] }
            elif msg_type == "signal_levels_snapshot":
                print(f"Signal levels snapshot: {len(msg['Data'].get('signalLevels', []))} levels")
                # { signalLevels: [{ id, connectionId, ticker, price, isTriggered, triggerTime, triggerRule }] }
            elif msg_type == "signal_level_placed":
                print(f"Signal level placed: {msg['Data']}")
            elif msg_type == "signal_level_triggered":
                print(f"Signal level triggered: {msg['Data']}")
            elif msg_type == "signal_level_removed":
                print(f"Signal level removed: {msg['Data']}")
            elif msg_type == "error":
                print(f"Error: {msg['Data']['error']}")

asyncio.run(listen_updates(connection_id=1, ticker="BTCUSDT"))
```
