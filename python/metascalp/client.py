"""MetaScalp REST API client."""

from __future__ import annotations

import aiohttp
from typing import Any, Dict, List, Optional, Union
from urllib.parse import quote, urlencode

HTTP_PORT_START = 17845
HTTP_PORT_END = 17855


class MetaScalpApiError(Exception):
    """Raised when the MetaScalp API returns an error response."""

    def __init__(self, status: int, error: str, path: str, body: Any = None):
        self.status = status
        self.error = error
        self.path = path
        self.body = body  # the parsed error body, e.g. {"error", "opened", "legs"} from open_combo(legs=...)
        super().__init__(f"MetaScalp API error {status} on {path}: {error}")


class MetaScalpClient:
    """HTTP REST client for MetaScalp API.

    Usage:
        client = await MetaScalpClient.discover()
        connections = await client.get_connections()
    """

    def __init__(self, port: int):
        self.port = port
        self.base_url = f"http://127.0.0.1:{port}"
        self._session: Optional[aiohttp.ClientSession] = None

    @classmethod
    async def discover(cls, timeout: float = 1.0) -> MetaScalpClient:
        """Scan ports 17845-17855 to find a running MetaScalp instance."""
        timeout_obj = aiohttp.ClientTimeout(total=timeout)
        async with aiohttp.ClientSession(timeout=timeout_obj) as session:
            for port in range(HTTP_PORT_START, HTTP_PORT_END + 1):
                try:
                    async with session.get(f"http://127.0.0.1:{port}/ping") as resp:
                        if resp.status == 200:
                            data = await resp.json()
                            if data.get("app") == "MetaScalp":
                                return cls(port)
                except (aiohttp.ClientError, OSError):
                    continue
        raise ConnectionError(
            f"MetaScalp not found on ports {HTTP_PORT_START}-{HTTP_PORT_END}"
        )

    async def _ensure_session(self) -> aiohttp.ClientSession:
        if self._session is None or self._session.closed:
            self._session = aiohttp.ClientSession()
        return self._session

    async def close(self) -> None:
        """Close the underlying HTTP session."""
        if self._session and not self._session.closed:
            await self._session.close()

    async def _get(self, path: str) -> Any:
        session = await self._ensure_session()
        async with session.get(f"{self.base_url}{path}") as resp:
            data = await resp.json()
            if resp.status >= 400:
                raise MetaScalpApiError(resp.status, data.get("error", ""), path, data)
            return data

    async def _post(self, path: str, body: Any) -> Any:
        session = await self._ensure_session()
        async with session.post(
            f"{self.base_url}{path}", json=body
        ) as resp:
            data = await resp.json()
            if resp.status >= 400:
                raise MetaScalpApiError(resp.status, data.get("error", ""), path, data)
            return data

    async def _put(self, path: str, body: dict) -> Any:
        session = await self._ensure_session()
        async with session.put(f"{self.base_url}{path}", json=body) as resp:
            data = await resp.json()
            if resp.status >= 400:
                raise MetaScalpApiError(resp.status, data.get("error", ""), path, data)
            return data

    async def _delete(self, path: str) -> Any:
        session = await self._ensure_session()
        async with session.delete(f"{self.base_url}{path}") as resp:
            data = await resp.json()
            if resp.status >= 400:
                raise MetaScalpApiError(resp.status, data.get("error", ""), path, data)
            return data

    # ---- Discovery ----

    async def ping(self) -> dict:
        """Check MetaScalp instance and get version."""
        return await self._get("/ping")

    # ---- Connections ----

    async def get_connections(self) -> dict:
        """List all active exchange connections."""
        return await self._get("/api/connections")

    async def get_connection(self, connection_id: int) -> dict:
        """Get a single connection by ID."""
        return await self._get(f"/api/connections/{connection_id}")

    # ---- Market Data Queries ----

    async def get_tickers(self, connection_id: int, refresh: bool = False) -> dict:
        """List available tickers on a connection. Set refresh=True to fetch fresh data from exchange."""
        qs = "?Refresh=true" if refresh else ""
        return await self._get(f"/api/connections/{connection_id}/tickers{qs}")

    # ---- Trading Data ----

    async def get_orders(self, connection_id: int, ticker: str | None = None) -> dict:
        """Get open orders for a ticker; without a ticker (MC-1131) every open order of the account,
        read the way the Orders window reads them after a restart ("accountWide" says whether the
        exchange answered in one account-wide request)."""
        if not ticker:
            return await self._get(f"/api/connections/{connection_id}/orders")
        return await self._get(
            f"/api/connections/{connection_id}/orders?Ticker={ticker}"
        )

    async def get_positions(self, connection_id: int) -> dict:
        """Get open positions on a connection."""
        return await self._get(f"/api/connections/{connection_id}/positions")

    async def get_balance(self, connection_id: int) -> dict:
        """Get account balances on a connection."""
        return await self._get(f"/api/connections/{connection_id}/balance")

    # ---- Order Execution ----

    async def place_order(
        self,
        connection_id: int,
        *,
        ticker: str,
        side: int,
        price: float,
        size: float,
        type: int = 0,
        reduce_only: bool = False,
    ) -> dict:
        """Place an order on the exchange."""
        return await self._post(
            f"/api/connections/{connection_id}/orders",
            {
                "ticker": ticker,
                "side": side,
                "price": price,
                "size": size,
                "type": type,
                "reduceOnly": reduce_only,
            },
        )

    async def cancel_order(
        self,
        connection_id: int,
        *,
        ticker: str,
        order_id: int,
        type: int = 0,
    ) -> dict:
        """Cancel an existing order."""
        return await self._post(
            f"/api/connections/{connection_id}/orders/cancel",
            {"ticker": ticker, "orderId": order_id, "type": type},
        )

    # ---- UI Control ----

    async def change_ticker(
        self,
        *,
        ticker_pattern: Optional[str] = None,
        exchange: Optional[int] = None,
        market: Optional[int] = None,
        ticker: Optional[str] = None,
        binding: Optional[str] = None,
    ) -> dict:
        """Switch the active ticker in MetaScalp UI."""
        body: dict[str, Any] = {}
        if ticker_pattern is not None:
            body["tickerPattern"] = ticker_pattern
        if exchange is not None:
            body["exchange"] = exchange
        if market is not None:
            body["market"] = market
        if ticker is not None:
            body["ticker"] = ticker
        if binding is not None:
            body["binding"] = binding
        return await self._post("/api/change-ticker", body)

    async def open_combo(
        self,
        ticker: Optional[str] = None,
        *,
        tickers: Optional[List[str]] = None,
        activate: bool = True,
        connections: Optional[List[int]] = None,
        exchanges: Optional[List[Union[str, Dict[str, Optional[str]]]]] = None,
        market: Optional[str] = None,
        legs: Optional[List[Dict[str, str]]] = None,
    ) -> dict:
        """Open a combo layout.

        Pass either ``ticker`` (one combo) or ``tickers`` (one combo per ticker, in order,
        validated all-or-nothing) -- never both. ``activate=False`` opens the combo(s) in the
        background: the window/tab you are on keeps focus. ``connections`` (ids from
        ``get_connections``) opens exactly these books, in this order, in every combo.
        A ``ticker`` / ``tickers`` element of a ticker bundle (Settings -> Combo window, MC-1191)
        opens the books of every ticker of the bundle plus the bundle instruments, as the UI does;
        ``tickers`` validation counts a ticker eligible when it or its bundle opens a book.
        ``exchanges`` (names as ``get_connections`` returns them in ``exchange``) opens every
        active connection of those exchanges where the ticker trades, exchanges in this order;
        not together with ``connections``. An item may be a dict
        ``{"exchange": "Binance", "market": "futures"}`` giving that exchange its own market.
        ``market`` (only with ``exchanges``) keeps one market on every listed exchange that has
        no market of its own: ``"spot"``, ``"futures"`` or an exact market type name.
        ``legs`` (alone, no ``ticker``) opens an arbitrage pair: one book per leg, e.g.
        ``[{"exchange": "Binance", "market": "spot", "ticker": "ZKLUSDT"},
        {"exchange": "Bybit", "market": "futures", "ticker": "ZKLUSDT"}]`` - in this order, the first
        leg on the left. Answers ``{"status": "ok", "opened": True, "existing": ...}``;
        a pair that cannot open raises ``MetaScalpApiError`` with the failing legs and their
        ``reason`` in ``error.body["legs"]``.
        """
        body: dict = {}
        if not activate:
            body["activate"] = False  # omitted == true; only sent when false so older terminals (strict body) still accept the call
        if ticker is not None:
            body["ticker"] = ticker
        if tickers is not None:
            body["tickers"] = tickers
        if connections is not None:
            body["connections"] = connections  # only sent when set, so older terminals (strict body) still accept the call
        if exchanges is not None:
            body["exchanges"] = exchanges  # only sent when set, like connections
        if market is not None:
            body["market"] = market  # only sent when set, like connections
        if legs is not None:
            body["legs"] = legs  # only sent when set, like connections
        return await self._post("/api/combo", body)

    async def close_last_tab(self) -> dict:
        """Close the main window's last tab (test surface; {"status": "skipped"} when only one tab remains)."""
        return await self._post("/api/close-last-tab", {})

    async def close_tab(self, tab_id: int) -> dict:
        """Close ONE tab by id (the ``id`` a tab carries under GET /api/ui/state); no confirmation prompt.

        400 for a window's only tab, 404 for an unknown id. Returns {"tabId", "closed", "outcome"}.
        """
        return await self._post(f"/api/ui/tabs/{tab_id}/close", {})

    async def activate_tab(self, tab_id: int) -> dict:
        """Make ONE tab (by id) the selected tab of its window. Returns {"tabId", "activated", "outcome"}."""
        return await self._post(f"/api/ui/tabs/{tab_id}/activate", {})

    async def open_window(
        self,
        window_type: str,
        top: float | None = None,
        left: float | None = None,
        height: float | None = None,
        width: float | None = None,
        monitor: int | None = None,
        template_id: int | None = None,
        connection_id: int | None = None,
        ticker: str | None = None,
        template_ids: list[int] | None = None,
    ) -> dict:
        """Open ONE terminal window (POST /api/ui/windows); returns where it landed.

        Geometry omitted: the window lands where it does today. ``template_id`` is screener-only. A ``chart`` or
        ``tradingViewChart`` given ``connection_id`` + ``ticker`` (together) opens already showing that instrument
        (the ticker is found by search on the connection, e.g. "ETH" finds ETHUSDT); without them it opens empty.
        ``template_ids`` (screener only, not with ``template_id``): several templates checked in one window, the first is
        the main one; the window shows their joined rows with the template-name column.
        MC-1127: ``window_type`` also takes positions, orders, densityTasks, timeAndSales, densityMap, liquidations,
        largeTrades, arbitrageScreener, twapScreener and messenger (one window each: a shown one is raised and its id
        returned); ``timeAndSales`` takes ``connection_id`` + ``ticker`` as a chart does.
        """
        body: dict = {"windowType": window_type}
        optional = {
            "top": top,
            "left": left,
            "height": height,
            "width": width,
            "monitor": monitor,
            "templateId": template_id,
            "connectionId": connection_id,
            "ticker": ticker,
            "templateIds": template_ids,
        }
        body.update({k: v for k, v in optional.items() if v is not None})  # only set fields are sent
        return await self._post("/api/ui/windows", body)

    async def set_document_ticker(self, external_id: str, ticker: str, connection_id: int | None = None) -> dict:
        """Switch ONE open order book or chart (``externalId`` from GET /api/ui/state) to a ticker.

        Works as the user's own pick in its header: an unlinked or empty document takes it (give ``connection_id``
        for an empty one), a linked one moves its whole link group. The link number never changes.
        """
        body: dict = {"ticker": ticker}
        if connection_id is not None:
            body["connectionId"] = connection_id
        return await self._put(f"/api/ui/documents/{external_id}/ticker", body)

    # ---- Quick layout, combo chart, order book replay ----

    async def open_quick_layout(
        self,
        rows: int,
        columns: int,
        with_charts: bool | None = None,
        window_id: int | None = None,
        tab_name: str | None = None,
    ) -> dict:
        """Open a quick layout, as the «+» menu does: a tab with a grid of empty order books (MC-1129).

        rows 1-4, columns 1-20. with_charts: each book with its own linked chart (None = the picker's saved
        «With charts» choice, never changed here). window_id: an open workspace window (GET /api/ui/state), the grid
        becomes a new tab there (None = a new window). tab_name: None = the menu's name (Tab N).

        Returns a dict with keys: windowId, tabId, tabName, newWindow, rows, columns, withCharts, cells (each: row,
        column, orderBook, chart - document externalIds, chart None without charts; grid order, row by row).
        Fill a book with set_document_ticker; its linked chart follows. 400 on a field out of range, 404 for a
        window_id that is not open.
        """
        body: dict = {"rows": rows, "columns": columns}
        optional = {"withCharts": with_charts, "windowId": window_id, "tabName": tab_name}
        body.update({k: v for k, v in optional.items() if v is not None})  # only set fields are sent
        return await self._post("/api/ui/quick-layouts", body)

    async def open_combo_chart(self, connection_id: int, ticker: str) -> dict:
        """Open a combo chart, as the order book's «Open combo chart» does: one window with 4 charts of one coin.

        Returns a dict with keys: windowId, tabId, connectionId, ticker, charts (the 4 charts' externalIds in slot
        order). GET /api/ui/state marks the window ``isComboChart: true``.
        """
        return await self._post("/api/ui/combo-charts", {"connectionId": connection_id, "ticker": ticker})

    async def get_replay_availability(
        self,
        connection_id: int,
        ticker: str,
        from_time: int | str | None = None,
        to_time: int | str | None = None,
    ) -> dict:
        """Is the market recorded by the order book replay, and which periods (what the replay picker shows).

        from_time / to_time: Unix milliseconds or ISO 8601; without them the last 31 days up to now, at most 93 days.
        Returns a dict with keys: connectionId, ticker, supported, and for a recorded market from, to, minLengthMs,
        maxLengthMs, speeds, hours (starts of the recorded hours), periods (each: from, to); for a market the replay
        does not record, reason. The replay service unreachable answers 502.
        """
        qs = [f"Ticker={quote(ticker, safe='')}"]
        if from_time is not None:
            qs.append(f"From={quote(str(from_time), safe='')}")
        if to_time is not None:
            qs.append(f"To={quote(str(to_time), safe='')}")
        return await self._get(f"/api/connections/{connection_id}/replay/availability?{'&'.join(qs)}")

    async def start_replay(
        self,
        external_id: str,
        from_time: int | str,
        to_time: int | str,
        speed: float | None = None,
        auto_play: bool | None = None,
    ) -> dict:
        """Play a recorded period over ONE open order book, as the replay picker's Play does.

        from_time / to_time: Unix milliseconds or ISO 8601, 1 minute to 24 hours, not in the future. speed: 0.25,
        0.5, 1, 2, 4 or 10 (default 1). auto_play: default True; False = paused at the start. A replay already shown
        there is replaced. Returns the replay state (see get_replay_status).
        """
        body: dict = {"from": from_time, "to": to_time}
        if speed is not None:
            body["speed"] = speed
        if auto_play is not None:
            body["autoPlay"] = auto_play
        return await self._post(f"/api/ui/documents/{external_id}/replay", body)

    async def get_replay_status(self, external_id: str) -> dict:
        """The replay of an order book as its player bar shows it.

        Returns a dict with keys: state (loading, playing, paused, ended, failed), reason, time, speed, from, to,
        progress; times in Unix milliseconds. 409 when no replay is running there.
        """
        return await self._get(f"/api/ui/documents/{external_id}/replay")

    async def control_replay(
        self,
        external_id: str,
        playing: bool | None = None,
        speed: float | None = None,
        seek: int | str | None = None,
    ) -> dict:
        """The player bar's play / pause (playing), speed menu (speed) and strip click (seek); give at least one.

        seek: a moment inside the period, Unix milliseconds or ISO 8601. Returns the replay state after the change;
        409 while the period still downloads (the error body carries the state in ``replay``) or with no replay.
        """
        body: dict = {}
        optional = {"playing": playing, "speed": speed, "seek": seek}
        body.update({k: v for k, v in optional.items() if v is not None})  # only set fields are sent
        return await self._post(f"/api/ui/documents/{external_id}/replay/control", body)

    async def stop_replay(self, external_id: str) -> dict:
        """The player bar's close button: the book is live again. Returns {"stopped": True, "externalId"}."""
        return await self._post(f"/api/ui/documents/{external_id}/replay/stop", {})

    # ---- Signal Levels ----

    async def get_signal_levels(self, connection_id: int, ticker: str) -> dict:
        """Get signal levels for a ticker on a connection."""
        return await self._get(
            f"/api/connections/{connection_id}/signal-levels?Ticker={ticker}"
        )

    async def place_signal_level(self, connection_id: int, *, ticker: str, price: float) -> dict:
        """Place a signal level on a connection."""
        return await self._post(
            f"/api/connections/{connection_id}/signal-levels",
            {"Ticker": ticker, "Price": price},
        )

    async def remove_signal_level(self, connection_id: int, signal_level_id: int) -> dict:
        """Remove a signal level by ID."""
        return await self._delete(
            f"/api/connections/{connection_id}/signal-levels/{signal_level_id}"
        )

    async def remove_all_signal_levels(self, connection_id: int, ticker: str) -> dict:
        """Remove all signal levels for a ticker on a connection."""
        return await self._delete(
            f"/api/connections/{connection_id}/signal-levels?Ticker={ticker}"
        )

    async def remove_triggered_signal_levels(self) -> dict:
        """Remove all triggered signal levels."""
        return await self._delete("/api/signal-levels/triggered")

    # ---- Order Book Settings ----

    async def get_orderbook_settings(self, connection_id: int, ticker: str) -> dict:
        """Get order book settings for a ticker on a connection."""
        return await self._get(
            f"/api/connections/{connection_id}/orderbook-settings?Ticker={ticker}"
        )

    async def update_orderbook_settings(self, connection_id: int, ticker: str, **settings) -> dict:
        """Update order book settings (partial update). Only provided fields are changed.

        Enum-valued fields take their string name, e.g. ShowRuler="Percent",
        ZoomType="Absolute" | "Percentage", SizeType="Coin" | "Usd",
        TicksDisplayMode="Standard" | "Smooth" | "Animated" (Animated: the standard tape glides smoothly to its
        new place on each new trade) and
        ZoomStepMode="Linear" | "Logarithmic" (Linear moves the compression by one unit
        per wheel notch, Logarithmic by one rung of the 1, 2, 5, 10, 20, 50 ... ladder;
        a row saved before the field existed reads back null and behaves as Linear).

        Any settings key is passed straight through, e.g.
        ``ExecutedOrdersDisplayMode="RemainingTrades"`` draws only the entries still open in the position (also
        "Disabled" / "AllTrades", or "off" / "all" / "remaining"); the legacy ``ShowExecutedOrders`` bool maps
        False -> "Disabled", True keeps "AllTrades" / "RemainingTrades" (only "Disabled" -> "AllTrades");
        ``AutoCenterThreshold=5`` sets auto-centering (whole 0..10, 0 = off; outside the range -> HTTP 400).
        The legacy ``Autoscroll`` still works: False sets the threshold to 0, True while it is 0 sets the default.
        Large volume levels 3 and 4 are ``LargeAmount3`` / ``LargeAmount4`` (coins), ``LargeAmountUsd3`` /
        ``LargeAmountUsd4`` (USD) and their alerts ``NotificationLargeAmount3Detected`` /
        ``NotificationLargeAmount4Detected`` - the same rows as ``LargeAmount`` / ``LargeAmount2``.
        ``ShowSlTpPnl=True`` shows the expected PnL in $ under the stop-loss and take-profit labels.
        ``SignalLevelTriggerSource="TradePrice" | "BestBidAsk"`` is what triggers this instrument's signal
        levels (a row never changed reports TradePrice; any other value -> HTTP 400).
        """
        return await self._put(
            f"/api/connections/{connection_id}/orderbook-settings?Ticker={ticker}",
            settings,
        )

    # ---- Appearance (Settings -> Display) ----

    async def get_appearance(self) -> dict:
        """Active theme id, every theme {id, name, isBuiltIn, isActive} and the general display options."""
        return await self._get("/api/appearance")

    async def get_font_families(self) -> dict:
        """Font families the ``font`` option accepts: {"count", "fonts"}."""
        return await self._get("/api/appearance/font-families")

    async def update_appearance_general(self, **options) -> dict:
        """Change only the given display options (omitted = unchanged); applied at once.

        Keys: language (ru, en, zh-Hans, hy-AM, uk-UA), font, orderBookFontSize (8-20),
        highlightPricesOnBaseLevelsFactor, actionBarWidth (0-40), clusterColumnWidth (0-200),
        limitOrderButtonPosition (Left / Right), errorDisplayDuration (1-7), designType (Standard / Simplified),
        orderSizeChipPosition, slTpChipPosition, priceMarkerPosition (Left / Right), clusterColorBlendMode (Classic / Soft),
        newYearAnimationOff (true / false: «Отключить новогоднюю анимацию»), splashSound («Звук заставки»:
        ChristmasWhoosh, Chimes, HoHoHo, SantaClaus, NewYearSong, SellingBananas, HardYear, KarginShnorhavor,
        XoziBud, BozheMoy, EsKuzem, None or Custom; heard at the next launch),
        hideExchangeIcons (true / false: the exchange icon in the order-book and chart headers).
        A bad value or range -> 400 and nothing is saved.
        """
        return await self._put("/api/appearance/general", options)

    async def set_active_theme(self, theme_id: int) -> dict:
        """Make the theme active in the running terminal (kept after a restart). 404 for an unknown id."""
        return await self._put("/api/appearance/active-theme", {"themeId": theme_id})

    async def create_theme(self, name: Optional[str] = None, copy_from_theme_id: Optional[int] = None) -> dict:
        """Create an editable copy of copy_from_theme_id (default: the active theme); not activated.

        No name = "<source> (N)".
        """
        body: dict = {}
        if name is not None:
            body["name"] = name
        if copy_from_theme_id is not None:
            body["copyFromThemeId"] = copy_from_theme_id
        return await self._post("/api/appearance/themes", body)

    async def rename_theme(self, theme_id: int, name: str) -> dict:
        """Rename an own theme. 409 for a built-in theme (copy it first)."""
        return await self._put(f"/api/appearance/themes/{theme_id}", {"name": name})

    async def delete_theme(self, theme_id: int) -> dict:
        """Delete an own theme; deleting the active one activates its neighbour. 409 built-in, 400 last theme."""
        return await self._delete(f"/api/appearance/themes/{theme_id}")

    async def get_theme_colors(self, theme_id: int) -> dict:
        """Every colour row of the four Display colour sections: {"themeId", "colors": [{key, section, label, value, options}]}."""
        return await self._get(f"/api/appearance/themes/{theme_id}/colors")

    async def update_theme_colors(self, theme_id: int, colors: dict) -> dict:
        """Write colour rows: key -> "#RRGGBB" / "#AARRGGBB" ("Light" / "Dark" for the two choice rows).

        All-or-nothing: one bad key or value -> 400 and nothing is saved. 409 for a built-in theme.
        """
        return await self._put(f"/api/appearance/themes/{theme_id}/colors", {"colors": colors})

    async def get_theme_text_styles(self, theme_id: int) -> dict:
        """Every «Fonts» row: {"themeId", "textStyles": [{element, group, label, size, bold, italic, color, hasStyle}]}."""
        return await self._get(f"/api/appearance/themes/{theme_id}/text-styles")

    async def update_theme_text_styles(self, theme_id: int, text_styles: dict) -> dict:
        """Write «Fonts» rows: element -> {"size": 8-20, "bold", "italic", "color"}.

        The two chip-background rows take color only. 409 for a built-in theme.
        """
        return await self._put(f"/api/appearance/themes/{theme_id}/text-styles", {"textStyles": text_styles})

    # ---- Chart settings (Settings -> Chart) ----

    async def get_chart_settings(self) -> dict:
        """Every row of Settings -> Chart (terminal-wide: one value for every chart) plus "allowed".

        Keys: openInterestDisplayMode (None / Histogram / Chart: the open-interest pane), defaultTimeFrame,
        timeFrames, showVolume, volumeHeight (15 / 25 / 30), volumeDisplayMode (None / Histogram / BuySell /
        HistogramAndBuySell; None = showVolume false), volumeUnit (Currency / Lots), showTimeFrameCountdown,
        showCandleParameters,
        showUserLevels, showSignalLevels, showTradesOnAllCharts, showOrdersOnAllCharts,
        showPercentFromCurrentPrice, clusterChartsEnabled (cluster charts on zoom), magnetEnabled,
        magnetMode (Weak / Medium / Strong),
        openChartFromOrderBook (SeparateWindow / Docked), chartOrderManagement (Off / On),
        confirmChartOrderActions, autoLevelFractalWidth (1-10), autoLevelHistoryDepth (100-5000),
        autoLevelRenderedCap (1-100), hidePriceScaleOnNarrowCharts, narrowChartPriceScaleMaxWidthPx (50-2000,
        default 184). "allowed" lists the names and limits each choice row takes.
        """
        return await self._get("/api/chart-settings")

    async def update_chart_settings(self, **settings) -> dict:
        """Change only the given Settings -> Chart rows (omitted = unchanged; a row sent with its current
        value is not written).

        Keys: the ones get_chart_settings returns (not "allowed"), e.g.
        ``update_chart_settings(openInterestDisplayMode="Histogram")`` shows the open-interest pane on
        every open chart of a market with open interest, at once; "None" removes it. Choice rows take a
        name from "allowed", in any letter case; timeFrames replaces the whole list and needs at least
        one timeframe. Returns the rows after the change plus "changed" - the fields this request changed.
        An unknown field, an unknown name or a number out of range -> 400 and nothing is saved.
        """
        return await self._put("/api/chart-settings", settings)

    # ---- Settings pages (MC-1132): General, Combo, Recording, Sound notifications, Hotkeys ----

    async def get_general_settings(self) -> dict:
        """Settings -> General («Общие»): the order book FPS, magnetic windows, the close confirmations, the warning before closing with active orders or positions, the clock on every window, order drag and drop, zoom presets, the volume bar edges (amountBarFillEdge / clusterBarFillEdge) and the volume number edges (amountTextEdge / clusterTextEdge, Left / Right, MC-1172), tab / position panel placement, centering, saving clusters locally, priceChangePercentDecimals (Adaptive / 0 / 1 / 2); allowShortOnSpotMarket is read only.

        Rows as the page shows them plus "allowed".
        """
        return await self._get("/api/settings/general")

    async def update_general_settings(self, **rows) -> dict:
        """Change only the given rows (all checked first; 400 and nothing saved on a wrong one).

        Returns the rows plus "changed".
        """
        return await self._put("/api/settings/general", rows)

    async def get_combo_settings(self) -> dict:
        """Settings -> General -> Combo: where a combo opens, its chart, sizes, order books per combo window, headers, linking, venue selection and the exchange list (exchanges: [{ marketId, included }]).

        Rows as the page shows them plus "allowed".
        """
        return await self._get("/api/settings/combo")

    async def update_combo_settings(self, **rows) -> dict:
        """Change only the given rows (all checked first; 400 and nothing saved on a wrong one).

        Returns the rows plus "changed".
        """
        return await self._put("/api/settings/combo", rows)

    async def get_recording_settings(self) -> dict:
        """Settings -> General -> Recording: frames per second, quality, the instant-replay buffer; the output folder and the microphone are read only.

        Rows as the page shows them plus "allowed".
        """
        return await self._get("/api/settings/recording")

    async def update_recording_settings(self, **rows) -> dict:
        """Change only the given rows (all checked first; 400 and nothing saved on a wrong one).

        Returns the rows plus "changed".
        """
        return await self._put("/api/settings/recording", rows)

    async def get_sound_settings(self) -> dict:
        """Settings -> Sound notifications: per event (Trade, SignalLevel, LargeAmount1, LargeAmount2, LargeAmountTicks, IcebergDetected) allowRepeat, duration (1-60 s) and a built-in sound name.

        Rows as the page shows them plus "allowed".
        """
        return await self._get("/api/settings/sounds")

    async def update_sound_settings(self, **rows) -> dict:
        """Change only the given rows (all checked first; 400 and nothing saved on a wrong one).

        Returns the rows plus "changed".
        """
        return await self._put("/api/settings/sounds", rows)

    async def get_hotkeys(self) -> dict:
        """Every hotkey action of the common, order book and chart pages with its key, or bound=False, plus "settings" (mouseTradingMode, bestPriceLimitHotkeysFollowClosingMode). Read only."""
        return await self._get("/api/settings/hotkeys")

    # ---- Arbitrage / TWAP screener tables, merged screener table (MC-1130, read only) ----

    @staticmethod
    def _filters_query(filters: dict) -> str:
        parts = []
        for name, value in filters.items():
            if value is None:
                continue
            if isinstance(value, bool):
                value = "true" if value else "false"
            elif isinstance(value, (list, tuple)):
                value = ",".join(str(v) for v in value)
            parts.append(f"{quote(str(name))}={quote(str(value))}")
        return ("?" + "&".join(parts)) if parts else ""

    async def get_arbitrage_screener(self, **filters) -> dict:
        """The Arbitrage screener window's pairs, in its order (GET /api/arbitrage-screener/data).

        No filter = the window's saved settings. A filter is a setting of the window by its name and applies to this
        read only, e.g. ``get_arbitrage_screener(netSpreadMin=1, pairSpotSpot=False, search="ETH")``; lists may be
        Python lists (``markets=["binance_f", "okx_f"]``). Each row carries both legs in the terminal's names and
        ``comboLegs`` - a POST /api/combo ``legs`` value as it is. A wrong name or value -> 400 naming it; the feed not
        reachable -> 503 with the reason.
        """
        return await self._get("/api/arbitrage-screener/data" + self._filters_query(filters))

    async def get_arbitrage_screener_settings(self) -> dict:
        """The Arbitrage screener window's saved settings and every filter name a read takes."""
        return await self._get("/api/arbitrage-screener/settings")

    async def get_twap_screener(self, **filters) -> dict:
        """The TWAP screener window's lines (GET /api/twap-screener/data): filtered, grouped by coin, sorted as the
        window. Filters by the window's setting names, this read only, e.g. ``get_twap_screener(search="ETH",
        side="buy", sizeMin=100000)``."""
        return await self._get("/api/twap-screener/data" + self._filters_query(filters))

    async def get_twap_screener_settings(self) -> dict:
        """The TWAP screener window's saved settings and every filter name a read takes."""
        return await self._get("/api/twap-screener/settings")

    async def get_screener_merged_data(self, template_ids: list[int]) -> dict:
        """The joined rows a screener window with these templates checked shows (GET /api/screener/data), each row with
        ``templateNames``; one row per coin when the first template's ``oneRowPerCoin`` is on."""
        ids = ",".join(str(i) for i in template_ids)
        return await self._get(f"/api/screener/data?templateIds={quote(ids)}")

    # ---- Trades history and PnL (MC-1131; reads of what the terminal holds, no exchange request) ----

    async def get_trades(
        self,
        connection_ids: list[int] | None = None,
        ticker: str | None = None,
        direction: str | None = None,
        close_date_from: str | int | None = None,
        close_date_to: str | int | None = None,
        page: int | None = None,
        page_size: int | None = None,
    ) -> dict:
        """The Trades window's rows with its filters and paging (open trades first, then closed ones
        newest first) plus totalProfit / totalCommission of the whole filter, not only of the page.

        direction: Long / Short. Dates: Unix milliseconds or ISO 8601 (UTC unless a zone is given).
        page_size: 1-100, default 15. Connections whose trades the exchange's own ledger keeps are listed
        in "notIncludedConnections" (named in connection_ids -> 501).
        """
        params = {
            "connectionIds": ",".join(str(x) for x in connection_ids) if connection_ids else None,
            "ticker": ticker,
            "direction": direction,
            "closeDateFrom": close_date_from,
            "closeDateTo": close_date_to,
            "page": page,
            "pageSize": page_size,
        }
        qs = urlencode({k: v for k, v in params.items() if v is not None})
        return await self._get(f"/api/trades?{qs}" if qs else "/api/trades")

    async def get_trade_orders(self, trade_id: int) -> dict:
        """The orders (fills) the Trades window shows under one trade."""
        return await self._get(f"/api/trades/{trade_id}/orders")

    async def get_finres(self, connection_id: int | None = None) -> dict:
        """The Finres (PnL) window's values now: per connection and coin result, fee, funds, available,
        blocked; every coin, the hidden ones too. A connection with nothing held yet has known=False and a
        reason (never zeros)."""
        if connection_id is None:
            return await self._get("/api/finres")
        return await self._get(f"/api/finres?connectionId={connection_id}")

    # ---- Aggregated order book ----

    async def open_aggregated_order_book(
        self,
        tab_id: int,
        connection_id: Optional[int] = None,
        ticker: Optional[str] = None,
        source_connection_ids: Optional[List[int]] = None,
    ) -> dict:
        """Add an aggregated order book (one ladder that merges the books of one coin from several
        connections) to a workspace tab, as the "+" menu item does.

        With connection_id + ticker it opens on that coin and trades on that connection;
        source_connection_ids are the merged connections in the order the book shows them (needs the coin).
        Returns externalId, id, connectionId, ticker, sourceConnectionIds. No order is placed.
        404 on an unknown tab; 400 (nothing added) on a source the book does not offer for the coin.
        """
        body: dict = {"tabId": tab_id}
        if connection_id is not None:
            body["connectionId"] = connection_id
        if ticker is not None:
            body["ticker"] = ticker
        if source_connection_ids is not None:
            body["sourceConnectionIds"] = list(source_connection_ids)
        return await self._post("/api/ui/aggregated-order-books", body)

    async def set_aggregated_order_book_sources(
        self,
        external_id: str,
        source_connection_ids: Optional[List[int]] = None,
        main_connection_id: Optional[int] = None,
    ) -> dict:
        """Set the merged connections (set and order) and/or the main connection of an open aggregated
        order book. The book applies it at once and keeps it after a restart. The main connection is always
        merged. 400 (nothing changed) on a connection the book does not offer for its coin.
        """
        body: dict = {}
        if source_connection_ids is not None:
            body["sourceConnectionIds"] = list(source_connection_ids)
        if main_connection_id is not None:
            body["mainConnectionId"] = main_connection_id
        return await self._put(f"/api/ui/aggregated-order-books/{external_id}/sources", body)

    # ---- Order Book Snapshot (one-shot fresh REST fetch) ----

    async def get_order_book_snapshot(
        self,
        connection_id: int,
        ticker: str,
        zoom_index: int = 0,
        depth_levels: int | None = None,
        depth_percent: float | None = None,
    ) -> dict:
        """Fetch a fresh order book snapshot directly from the exchange REST endpoint.

        Each call performs one exchange REST request — no cache, no subscription side
        effects. Intended as a one-shot complement to subscribe_order_book(..., fetch_snapshot=False):
        subscribe to deltas cheaply, then call this once per ticker when you need to seed
        state.

        Raises MetaScalpApiError with status 501 for exchanges that don't expose a REST
        snapshot endpoint (e.g. Bybit USDT Perpetual, which only delivers snapshots over WS).

        The caller is responsible for not exceeding the exchange's rate limit when invoking
        this for many tickers in quick succession.

        Returns a dict with keys: connectionId, ticker, updateId, asks, bids, bestAsk, bestBid.
        """
        qs = [f"Ticker={ticker}"]
        if zoom_index > 0:
            qs.append(f"ZoomIndex={zoom_index}")
        if depth_levels is not None:
            qs.append(f"DepthLevels={depth_levels}")
        if depth_percent is not None:
            qs.append(f"DepthPercent={depth_percent}")
        return await self._get(
            f"/api/connections/{connection_id}/orderbook-snapshot?{'&'.join(qs)}"
        )

    # ---- Clusters ----

    async def get_cluster_snapshot(
        self,
        connection_id: int,
        ticker: str,
        time_frame: str,
        zoom_index: int = 1,
        columns: int | None = None,
    ) -> dict:
        """Fetch the cluster (volume profile / footprint) snapshot for a ticker at a timeframe.

        time_frame is one of S30, M1, M5, M10, M15, M30, H1, H4, D1.
        zoom_index > 1 groups price levels into buckets of zoom_index * PriceIncrement.

        The response always holds 100 time columns, oldest first. By default only the newest
        10 carry data (the cluster backend's default page); pass columns (up to 100) to fill
        more history. Each extra 5 columns is one more backend request, so deep fills take
        longer.

        Returns a dict with keys: Ticker, TimeFrame, ZoomIndex, PriceIncrement, Columns
        (each column: StartTime, AsksSum, BidsSum, Items[Price, AskSize, BidSize]).
        """
        qs = [f"Ticker={ticker}", f"TimeFrame={time_frame}"]
        if zoom_index > 1:
            qs.append(f"ZoomIndex={zoom_index}")
        if columns is not None and columns > 0:
            qs.append(f"Columns={columns}")
        return await self._get(
            f"/api/connections/{connection_id}/cluster-snapshot?{'&'.join(qs)}"
        )

    async def get_open_interest(self, connection_id: int, ticker: str) -> dict:
        """Current open interest in base coin (derivative venues with open interest; other markets answer 501 with a reason).

        Returns a dict with keys: connectionId, ticker, openInterest, time, unit ('base').
        """
        return await self._get(f"/api/connections/{connection_id}/open-interest?Ticker={ticker}")

    async def get_open_interest_history(self, connection_id: int, ticker: str, time_frame: str) -> dict:
        """Open-interest history for a timeframe (M5, M15, M30, H1, H4, D1; seconds, M1, M3 answer
        historyAvailable=False). About 30 days, base coin, oldest first.

        Returns a dict with keys: connectionId, ticker, timeFrame, unit, historyAvailable, reason,
        points (each: time, openInterest).
        """
        return await self._get(
            f"/api/connections/{connection_id}/open-interest/history?Ticker={ticker}&TimeFrame={time_frame}"
        )

    async def get_open_interest_candles(
        self,
        connection_id: int,
        ticker: str,
        time_frame: str,
        from_time: int | str | None = None,
        to_time: int | str | None = None,
    ) -> dict:
        """Open interest by the second (MET-2380): open / high / low / close candles from MetaScalp's
        cluster service, not from the exchange. Base coin, oldest first.

        time_frame is one of S1, S5, S10, S15, S30 (any other answers 400; M5 and longer:
        get_open_interest_history). from_time / to_time are Unix milliseconds or an ISO 8601 time
        (UTC when it names no zone). Without them the answer is the newest 1000 candles up to now;
        from_time alone = from that time up to now. The service keeps one day.

        Returns a dict with keys: connectionId, ticker, timeFrame, unit, candlesAvailable, reason,
        candles (each: time, open, high, low, close). time is the candle's START (ISO 8601, UTC).
        When the service has nothing for the request, candlesAvailable is False with a reason and
        no candles. A service failure answers 502.
        """
        qs = [f"Ticker={quote(ticker, safe='')}", f"TimeFrame={time_frame}"]
        if from_time is not None:
            qs.append(f"From={quote(str(from_time), safe='')}")
        if to_time is not None:
            qs.append(f"To={quote(str(to_time), safe='')}")
        return await self._get(
            f"/api/connections/{connection_id}/open-interest/candles?{'&'.join(qs)}"
        )

    # ---- Windows, recording, templates, notes, bundles (MC-1263) ----

    async def get_density_map_settings(self) -> dict:
        """Density map settings. The window's saved settings (its own defaults when never saved). Answers {windowId, open, settings}."""
        return await self._get("/api/density-map/settings")

    async def update_density_map_settings(self, settings: dict) -> dict:
        """Change density map settings. Body: any part of `settings`; only non-null fields are applied. An open window shows the change at once and it survives a restart. 400 names the wrong field and the allowed values and writes nothing. Column widths and order are refused. coinOverrides (manual base size in USD per coin key "BTCUSDT_BINANCE_F") and hiddenTickers are replaced whole; exchangeMarkets is merged by exchange + market."""
        return await self._put("/api/density-map/settings", settings)

    async def get_large_trades_settings(self) -> dict:
        """Large trades settings. The window's saved settings (its own defaults when never saved). Answers {windowId, open, settings}."""
        return await self._get("/api/large-trades/settings")

    async def update_large_trades_settings(self, settings: dict) -> dict:
        """Change large trades settings. Body: any part of `settings`; only non-null fields are applied. An open window shows the change at once and it survives a restart. 400 names the wrong field and the allowed values and writes nothing. Column widths and order are refused. coinOverrides and hiddenTickers are replaced whole; exchangeMarkets is merged by exchange + market; aggregationMs 0-60000."""
        return await self._put("/api/large-trades/settings", settings)

    async def get_liquidations_settings(self) -> dict:
        """Liquidations settings. The window's saved settings (its own defaults when never saved). Answers {windowId, open, settings}."""
        return await self._get("/api/liquidations/settings")

    async def update_liquidations_settings(self, settings: dict) -> dict:
        """Change liquidations settings. Body: any part of `settings`; only non-null fields are applied. An open window shows the change at once and it survives a restart. 400 names the wrong field and the allowed values and writes nothing. Column widths and order are refused. sortMode 0 time / 1 amount / 2 significance; sizeClass 0 all / 1 significant / 2 large / 3 whales; minImpactBps 0 clears it."""
        return await self._put("/api/liquidations/settings", settings)

    async def get_line_notification_settings(self) -> dict:
        """Notifications window settings. The window's saved settings (its own defaults when never saved). Answers {windowId, open, settings}."""
        return await self._get("/api/line-notifications/settings")

    async def update_line_notification_settings(self, settings: dict) -> dict:
        """Change notifications window settings. Body: any part of `settings`; only non-null fields are applied. An open window shows the change at once and it survives a restart. 400 names the wrong field and the allowed values and writes nothing. Column widths and order are refused. soundSettings and visualSettings hold one switch per event kind (8 kinds)."""
        return await self._put("/api/line-notifications/settings", settings)

    async def get_finres_settings(self) -> dict:
        """Finres window settings. The window's saved settings (its own defaults when never saved). Answers {windowId, open, settings}."""
        return await self._get("/api/finres/settings")

    async def update_finres_settings(self, settings: dict) -> dict:
        """Change finres window settings. Body: any part of `settings`; only non-null fields are applied. An open window shows the change at once and it survives a restart. 400 names the wrong field and the allowed values and writes nothing. Column widths and order are refused."""
        return await self._put("/api/finres/settings", settings)

    async def update_arbitrage_screener_settings(self, settings: dict) -> dict:
        """Change arbitrage screener settings. Body: any part of `settings`; only non-null fields are applied. An open window shows the change at once and it survives a restart. 400 names the wrong field and the allowed values and writes nothing. Column widths and order are refused. rows 1-100; tradeSizeUsd 0 clears it; lists are replaced whole."""
        return await self._put("/api/arbitrage-screener/settings", settings)

    async def update_twap_screener_settings(self, settings: dict) -> dict:
        """Change TWAP screener settings. Body: any part of `settings`; only non-null fields are applied. An open window shows the change at once and it survives a restart. 400 names the wrong field and the allowed values and writes nothing. Column widths and order are refused. market all/perp/spot; side all/buy/sell."""
        return await self._put("/api/twap-screener/settings", settings)

    async def get_time_and_sales_settings(self, window_id: int) -> dict:
        """Time and Sales tape settings. Answers {windowId, open, settings}."""
        return await self._get(f"/api/time-and-sales/{window_id}/settings")

    async def update_time_and_sales_settings(self, window_id: int, settings: dict) -> dict:
        """Change Time and Sales tape settings. Body: any part of `settings`; only non-null fields are applied. An open window shows the change at once and it survives a restart. 400 names the wrong field and the allowed values and writes nothing. Column widths and order are refused. filters is the list of the three filter slots; columnOrder is refused. windowId = timeAndSalesWindows[].id of GET /api/ui/state."""
        return await self._put(f"/api/time-and-sales/{window_id}/settings", settings)

    async def get_watchlist_settings(self, window_id: int) -> dict:
        """Watchlist settings. Answers {windowId, open, settings}."""
        return await self._get(f"/api/watchlists/{window_id}/settings")

    async def update_watchlist_settings(self, window_id: int, settings: dict) -> dict:
        """Change Watchlist settings. Body: any part of `settings`; only non-null fields are applied. An open window shows the change at once and it survives a restart. 400 names the wrong field and the allowed values and writes nothing. Column widths and order are refused. name, sortBy "Symbol" (the change % column) or "Volume", sortDirection Asc/Desc, autoReSorting."""
        return await self._put(f"/api/watchlists/{window_id}/settings", settings)

    async def get_grid_window_settings(self, window_id: int) -> dict:
        """Positions / Orders / Trades window settings. Answers {windowId, open, settings}."""
        return await self._get(f"/api/grid-windows/{window_id}/settings")

    async def update_grid_window_settings(self, window_id: int, settings: dict) -> dict:
        """Change Positions / Orders / Trades window settings. Body: any part of `settings`; only non-null fields are applied. An open window shows the change at once and it survives a restart. 400 names the wrong field and the allowed values and writes nothing. Column widths and order are refused. columnSettings[{column, isHidden, isMasked}] merged by column; to clear a filter send filterConnectionId 0, filterTicker "" or filterDirection -1; filterClosePeriod 0-3; pageSize 15/30/50/100; statsChartOpen, statsChartLines (Profit, NetProfit, Fee)."""
        return await self._put(f"/api/grid-windows/{window_id}/settings", settings)

    async def arbitrage_screener_action(self, **fields) -> dict:
        """Arbitrage screener action. action: favorite, unfavorite, hidePair, unhidePair (pair = pairId), hideCoin, unhideCoin (coin), sort (column, descending), filter (column, min, max; both omitted removes it). Fields: action, pair, coin, column, descending, min, max."""
        return await self._post("/api/arbitrage-screener/actions", fields)

    async def twap_screener_action(self, **fields) -> dict:
        """TWAP screener action. action: favorite, unfavorite, hideCoin, unhideCoin (coin = "BTC" for both markets or "BTC|perp"), sort, filter. Fields: action, pair, coin, column, descending, min, max."""
        return await self._post("/api/twap-screener/actions", fields)

    async def get_unread_notifications(self) -> dict:
        """Unread notifications. Answers {unread}: the unread team alerts."""
        return await self._get("/api/line-notifications/unread")

    async def clear_notification_feed(self) -> dict:
        """Clear the notification feed. The window's Clear button."""
        return await self._post("/api/line-notifications/clear", {})

    async def get_watchlists(self) -> dict:
        """Watchlists with their tickers. Answers {watchlists: [{windowId, externalId, name, open, sortBy, sortDirection, autoReSorting, tickers: [{connectionId, ticker, isFavorite}]}]} in the order shown."""
        return await self._get("/api/watchlists")

    async def add_watchlist_ticker(self, window_id: int, **fields) -> dict:
        """Add a ticker to a watchlist. Answers {added, ticker}; 400 for a ticker the connection does not list. Fields: connectionId, ticker."""
        return await self._post(f"/api/watchlists/{window_id}/tickers", fields)

    async def remove_watchlist_ticker(self, window_id: int, **query) -> dict:
        """Remove a ticker from a watchlist. Query: connectionId, ticker. 404 when the list does not have it."""
        qs = "&".join(f"{k}={quote(str(v).lower() if isinstance(v, bool) else str(v), safe='')}" for k, v in query.items() if v is not None)
        return await self._delete(f"/api/watchlists/{window_id}/tickers" + (f"?{qs}" if qs else ""))

    async def set_watchlist_favorite(self, window_id: int, **fields) -> dict:
        """Star a watchlist ticker. Favorites stay on top. Fields: connectionId, ticker, isFavorite."""
        return await self._put(f"/api/watchlists/{window_id}/tickers/favorite", fields)

    async def get_screener_window(self, window_id: int) -> dict:
        """Screener window. Answers {windowId, externalId, name, open, checkedTemplateIds, historyMode, templates}."""
        return await self._get(f"/api/screener/windows/{window_id}")

    async def update_screener_window(self, window_id: int, **fields) -> dict:
        """Change a screener window. checkedTemplateIds (first = main template) and/or historyMode (open window only, else 409). Fields: checkedTemplateIds, historyMode."""
        return await self._put(f"/api/screener/windows/{window_id}", fields)

    async def get_screener_alerts(self, window_id: int) -> dict:
        """Screener alert history. The open window's history, newest first; 409 when it is not open."""
        return await self._get(f"/api/screener/windows/{window_id}/alerts")

    async def get_time_and_sales_rows(self, window_id: int, **query) -> dict:
        """Time and Sales rows. The rows as the open tape shows them (aggregated, filtered); query limit 1-1000 (100)."""
        qs = "&".join(f"{k}={quote(str(v).lower() if isinstance(v, bool) else str(v), safe='')}" for k, v in query.items() if v is not None)
        return await self._get(f"/api/time-and-sales/{window_id}/rows" + (f"?{qs}" if qs else ""))

    async def get_liquidation_rows(self, **query) -> dict:
        """Liquidation cluster rows. The rows the Liquidations window shows. Optional query overrides of its saved settings: exchanges (comma separated), minNotionalUsd, minImpactBps, assetClass, side, coin, window, sizeClass (all, significant, large, whales), clustersOnly, sortMode (time, amount, significance), limit. Streamed by liquidation_rows_subscribe."""
        qs = "&".join(f"{k}={quote(str(v).lower() if isinstance(v, bool) else str(v), safe='')}" for k, v in query.items() if v is not None)
        return await self._get(f"/api/liquidations/rows" + (f"?{qs}" if qs else ""))

    async def set_pin_market_type(self, external_id: str, **fields) -> dict:
        """Pin an order book's market type. Order book or aggregated book. Fields: pinMarketType."""
        return await self._put(f"/api/ui/documents/{quote(external_id, safe='')}/pin-market-type", fields)

    async def get_recordings(self) -> dict:
        """Running recordings. Answers {available, recordings: [{recordingId, windowId, state, elapsedSeconds, autoStarted}]}."""
        return await self._get("/api/recordings")

    async def start_recording(self, **fields) -> dict:
        """Start a screen recording. target window (default), monitor or region (x, y, width, height in physical screen pixels); windowId = a workspace window, default the main one. The recording folder and microphone are never chosen over the API. Fields: target, windowId, x, y, width, height."""
        return await self._post("/api/recordings", fields)

    async def pause_recording(self, recording_id: str) -> dict:
        """Pause a recording. Pauses it."""
        return await self._post(f"/api/recordings/{quote(recording_id, safe='')}/pause", {})

    async def resume_recording(self, recording_id: str) -> dict:
        """Resume a recording. Continues into the same file."""
        return await self._post(f"/api/recordings/{quote(recording_id, safe='')}/resume", {})

    async def stop_recording(self, recording_id: str) -> dict:
        """Stop a recording. Answers {recordingId, state, path}."""
        return await self._post(f"/api/recordings/{quote(recording_id, safe='')}/stop", {})

    async def save_instant_replay(self, **fields) -> dict:
        """Save the instant replay. Answers {path}; 409 when instant replay is off (PUT /api/settings/recording instantReplayEnabled). Fields: windowId."""
        return await self._post("/api/recordings/replay", fields)

    async def get_orderbook_settings_templates(self) -> dict:
        """Order book settings templates. Answers {templates: [{id, name}]}."""
        return await self._get("/api/orderbook-settings/templates")

    async def apply_orderbook_settings_template(self, connection_id: int, **fields) -> dict:
        """Apply a settings template. templateId omitted = the base settings; scope book (default), tab (tabId; every book of the tab and its aggregated book) or connection. Fields: ticker, templateId, scope, tabId."""
        return await self._post(f"/api/connections/{connection_id}/orderbook-settings/template", fields)

    async def save_orderbook_settings_as_default(self, connection_id: int, **fields) -> dict:
        """Save as the base settings. The book's settings become the base for new books. Fields: ticker."""
        return await self._post(f"/api/connections/{connection_id}/orderbook-settings/default", fields)

    async def apply_connection_orderbook_settings(self, connection_id: int, **fields) -> dict:
        """Apply the connection settings to a book. The book's "apply connection settings". Fields: ticker."""
        return await self._post(f"/api/connections/{connection_id}/orderbook-settings/connection-defaults", fields)

    async def apply_orderbook_settings(self, connection_id: int, **fields) -> dict:
        """Apply a book's settings to others. scope tab (tabId), connection or everywhere; settings = names as GET orderbook-settings returns them, omitted = all (not for everywhere). Fields: ticker, scope, settings, tabId."""
        return await self._post(f"/api/connections/{connection_id}/orderbook-settings/apply", fields)

    async def get_connection_default_orderbook_settings(self, connection_id: int) -> dict:
        """Connection default book settings. The connection's defaults for new order books."""
        return await self._get(f"/api/connections/{connection_id}/default-orderbook-settings")

    async def update_connection_default_orderbook_settings(self, connection_id: int, settings: dict) -> dict:
        """Change connection default book settings. Any part of `settings`. Trailing stop, multi orders and auto smart leverage are refused. Open books keep their values."""
        return await self._put(f"/api/connections/{connection_id}/default-orderbook-settings", settings)

    async def get_coin_note(self, **query) -> dict:
        """Coin note. Query coin (base asset). Answers {coin, note}."""
        qs = "&".join(f"{k}={quote(str(v).lower() if isinstance(v, bool) else str(v), safe='')}" for k, v in query.items() if v is not None)
        return await self._get(f"/api/coin-notes" + (f"?{qs}" if qs else ""))

    async def set_coin_note(self, **fields) -> dict:
        """Write a coin note. At most 1000 characters; an empty note removes it. Shown on every book of the coin. Fields: coin, note."""
        return await self._put("/api/coin-notes", fields)

    async def get_ticker_bundles(self) -> dict:
        """Ticker bundles. Answers {bundles: [{bundleId, instruments: [{marketId, market, symbol}]}]}; bundleId is the position in the list."""
        return await self._get("/api/combo/bundles")

    async def add_ticker_bundle(self, **fields) -> dict:
        """Add a ticker bundle. instruments: two or more of {connectionId or marketId, symbol}. One instrument belongs to at most one bundle. Fields: instruments."""
        return await self._post("/api/combo/bundles", fields)

    async def update_ticker_bundle(self, bundle_id: int, **fields) -> dict:
        """Change a ticker bundle. Replaces its instruments. Fields: instruments."""
        return await self._put(f"/api/combo/bundles/{bundle_id}", fields)

    async def delete_ticker_bundle(self, bundle_id: int) -> dict:
        """Delete a ticker bundle. Later bundle ids shift down by one."""
        return await self._delete(f"/api/combo/bundles/{bundle_id}")
