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
        """List available tickers on a connection. Set refresh=True to fetch fresh data from exchange.

        Each row (PascalCase keys): Name, BaseAsset, QuoteAsset, IsTradingAllowed, PriceIncrement, SizeIncrement,
        MinSize, MaxSize and (MC-1262) Description, MarketType, StepPrice, LotVolume, IsShortAllowed,
        UpperPriceLimit, LowerPriceLimit, ExpiryDate, ListingDate (known for listings of the last 30 days).
        """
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

    # ---- One open chart (MC-1262) ----

    async def set_document_time_frame(self, external_id: str, time_frame: str) -> dict:
        """Switch ONE open chart (``externalId`` from GET /api/ui/state) to a timeframe (S1 ... D1).

        Returns {"status", "chart"}. 409 when the chart is not open on screen.
        """
        return await self._put(
            f"/api/ui/documents/{quote(external_id, safe='')}/timeframe", {"timeFrame": time_frame}
        )

    async def get_document_chart(self, external_id: str) -> dict:
        """One open chart: engine, connectionId, ticker, timeFrame, autoLevels, showTrades, showOrders,
        showSignalUserLevels, showSideToolbar, showOpenInterest, levels (swingHighs, swingLows, dayHigh, dayLow).

        409 when the chart is not open on screen.
        """
        return await self._get(f"/api/ui/documents/{quote(external_id, safe='')}/chart")

    async def update_document_chart(self, external_id: str, **switches) -> dict:
        """Turn switches of one open chart on or off; give at least one of autoLevels, showTrades, showOrders,
        showSignalUserLevels, showSideToolbar, showOpenInterest, e.g.
        ``update_document_chart(external_id, autoLevels=True)``.

        autoLevels and showOpenInterest belong to this chart; the others to its instrument, so other charts of it
        follow. 400 (nothing changed) for a switch the chart does not have; 409 when the chart is not open.
        Returns {"status", "chart"}.
        """
        return await self._put(f"/api/ui/documents/{quote(external_id, safe='')}/chart", switches)

    async def get_tradingview_objects(self, external_id: str) -> dict:
        """The drawings and indicators of TradingView's own tools on one TradingView chart (read only).

        Returns {"externalId", "drawings", "indicators"}. 400 for a SciChart chart; 409 when not open.
        """
        return await self._get(f"/api/ui/documents/{quote(external_id, safe='')}/chart/tradingview-objects")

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

    # ---- Workspace layouts, tabs, windows, docking (MC-1264) ----

    async def get_workspace_layouts(self) -> dict:
        """The saved workspace layouts of Settings -> General «Layouts»: {"layouts": [{id, name, savedAt}]}."""
        return await self._get("/api/workspace-layouts")

    async def save_workspace_layout(self, name: str, overwrite: bool | None = None) -> dict:
        """Save the current workspace (all windows, tabs, books and charts) under a name (1-100 characters).

        A layout of the same name (case-insensitive) is replaced only with overwrite=True; otherwise 409 with
        existingId. Returns a dict with keys: id, name, savedAt, overwritten.
        """
        body: dict = {"name": name}
        if overwrite is not None:
            body["overwrite"] = overwrite
        return await self._post("/api/workspace-layouts", body)

    async def apply_workspace_layout(self, layout_id: int) -> dict:
        """The page's «Apply»: the open windows are replaced by the layout's.

        Returns a dict with keys: id, name, applied, incomplete (None or the reason it opened only in part),
        unmatched (books whose connection or ticker was not found: exchange, marketType, ticker), unboundLinkGroups.
        404 for an unknown layout; 409 (busy: True) while another apply runs - one apply at a time, never queued.
        """
        return await self._post(f"/api/workspace-layouts/{layout_id}/apply", {})

    async def delete_workspace_layout(self, layout_id: int) -> dict:
        """Delete a saved layout. Returns {"id", "name", "deleted": True}; 404 for an unknown layout."""
        return await self._delete(f"/api/workspace-layouts/{layout_id}")

    async def add_tab(self, window_id: int, name: str | None = None) -> dict:
        """The «+» menu's new empty tab in a workspace window (name None = the menu's name, Tab N).

        Returns the tab: windowId, tabId, tabName, color, position, documents.
        """
        body: dict = {} if name is None else {"name": name}
        return await self._post(f"/api/ui/windows/{window_id}/tabs", body)

    async def add_to_tab(
        self,
        tab_id: int,
        kind: str,
        chart_position: str | None = None,
        chart_type: str | None = None,
        order_books: int | None = None,
    ) -> dict:
        """The tab's «+» menu. kind: orderBook, chart, tradingViewChart or orderBookWithChart.

        orderBookWithChart only: chart_position above / below (default below), chart_type chart / tradingViewChart
        (default chart), order_books 1 or 2 (default 1). Returns the tab with its documents' externalIds.
        """
        body: dict = {"kind": kind}
        optional = {"chartPosition": chart_position, "chartType": chart_type, "orderBooks": order_books}
        body.update({k: v for k, v in optional.items() if v is not None})  # only set fields are sent
        return await self._post(f"/api/ui/tabs/{tab_id}/documents", body)

    async def update_tab(
        self,
        tab_id: int,
        name: str | None = None,
        color: str | None = None,
        position: int | None = None,
    ) -> dict:
        """Rename, colour ("#RRGGBB", "" removes it) or move (0-based position) a tab; give at least one."""
        body: dict = {}
        optional = {"name": name, "color": color, "position": position}
        body.update({k: v for k, v in optional.items() if v is not None})  # only set fields are sent
        return await self._put(f"/api/ui/tabs/{tab_id}", body)

    async def duplicate_tab(self, tab_id: int) -> dict:
        """The tab's «Duplicate tab». Returns {sourceTabId, windowId, tabId, tabName}."""
        return await self._post(f"/api/ui/tabs/{tab_id}/duplicate", {})

    async def update_window_placement(
        self,
        window_id: int,
        top: float | None = None,
        left: float | None = None,
        width: float | None = None,
        height: float | None = None,
        state: str | None = None,
        pin_on_top: bool | None = None,
    ) -> dict:
        """Move, resize, minimize / maximize / restore or pin a workspace window; give at least one.

        top / left: screen pixels within ±20000; width / height: 100-20000; state: normal, minimized, maximized.
        Returns the window: windowId, windowType, top, left, width, height, state, pinOnTop.
        """
        body: dict = {}
        optional = {"top": top, "left": left, "width": width, "height": height, "state": state, "pinOnTop": pin_on_top}
        body.update({k: v for k, v in optional.items() if v is not None})  # only set fields are sent
        return await self._put(f"/api/ui/windows/{window_id}/placement", body)

    async def duplicate_window(self, window_id: int) -> dict:
        """«Duplicate window». Returns {sourceWindowId, window}."""
        return await self._post(f"/api/ui/windows/{window_id}/duplicate", {})

    async def dock_document(self, external_id: str, action: str, tab_id: int | None = None) -> dict:
        """Float a book or chart out of its tab, dock it back, or move it into another tab.

        action: float, dock or move; tab_id only (and required) with move. Returns {externalId, action, windowId,
        tabId, floating, changed}.
        """
        body: dict = {"action": action}
        if tab_id is not None:
            body["tabId"] = tab_id
        return await self._post(f"/api/ui/documents/{external_id}/dock", body)

    async def open_settings_window(self, page: str | None = None) -> dict:
        """Open Settings (not modal) on a page: connections (default), hotkeys, proxy, display, displayGeneral,
        themes, windowBar, general, recording. Returns {"opened": True, "page"}."""
        body: dict = {} if page is None else {"page": page}
        return await self._post("/api/ui/settings-window", body)

    async def get_whats_new(self) -> dict:
        """The «What's new» catalogue: available, installedVersion, offeredVersion, entries."""
        return await self._get("/api/app/whats-new")

    async def open_whats_new(self) -> dict:
        """Open the «What's new» window; 400 when there is nothing to show."""
        return await self._post("/api/app/whats-new/open", {})

    # ---- Connection control and proxies (MC-1264) ----

    async def connect_connection(self, connection_id: int) -> dict:
        """The card's connect button: waits up to 30 s, then returns the connection with its State (1 = still connecting)."""
        return await self._post(f"/api/connections/{connection_id}/connect", {})

    async def disconnect_connection(self, connection_id: int) -> dict:
        """Disconnect a connected connection. Returns the connection with its State."""
        return await self._post(f"/api/connections/{connection_id}/disconnect", {})

    async def cancel_connecting(self, connection_id: int) -> dict:
        """Stop a connection that is connecting. Returns the connection with its State."""
        return await self._post(f"/api/connections/{connection_id}/cancel", {})

    async def connect_all_read_only(self, excluded_market_ids: list[int] | None = None) -> dict:
        """Settings -> Connections «Connect all (view only)». Returns {created, excludedMarketIds}."""
        body: dict = {} if excluded_market_ids is None else {"excludedMarketIds": excluded_market_ids}
        return await self._post("/api/connections/connect-all-read-only", body)

    async def get_connection_settings(self, connection_id: int) -> dict:
        """A connection card's non-secret settings: id, name, marketId, color, order, autoConnect, depthType,
        proxyId, proxyName, useProxyForMarketData, syncOrderBookAndTape, state."""
        return await self._get(f"/api/connections/{connection_id}/settings")

    async def update_connection_settings(self, connection_id: int, **settings) -> dict:
        """Change only the given card settings (camelCase names as get_connection_settings returns them, e.g.
        name="Main", color="#FF0000", proxyId=0 for no proxy); no API keys. Returns the settings."""
        return await self._put(f"/api/connections/{connection_id}/settings", settings)

    async def get_proxies(self) -> dict:
        """Settings -> Proxy: {"proxies": [{id, name, ip, port, isDefault}]}; never a login or a password."""
        return await self._get("/api/proxies")

    async def add_proxy(self, name: str, ip: str, port: str) -> dict:
        """Add a proxy (port 1-65535); a login and a password are entered on the page. Returns the proxy."""
        return await self._post("/api/proxies", {"name": name, "ip": ip, "port": port})

    async def update_proxy(
        self,
        proxy_id: int,
        name: str | None = None,
        ip: str | None = None,
        port: str | None = None,
    ) -> dict:
        """Change a user proxy (its login and password stay); give at least one. 400 for a built-in proxy."""
        body: dict = {}
        optional = {"name": name, "ip": ip, "port": port}
        body.update({k: v for k, v in optional.items() if v is not None})  # only set fields are sent
        return await self._put(f"/api/proxies/{proxy_id}", body)

    async def delete_proxy(self, proxy_id: int) -> dict:
        """Delete a user proxy; connections that used it go without one. Returns {"id", "deleted": True}."""
        return await self._delete(f"/api/proxies/{proxy_id}")

    async def get_proxy_latency(self, connection_id: int) -> dict:
        """Latency to the connection's venue without a proxy and through each proxy: connectionId, measurable,
        results (proxyId None = no proxy, name, milliseconds, failure)."""
        return await self._get(f"/api/connections/{connection_id}/proxy-latency")

    # ---- Window bar, background, title bar, update (MC-1264) ----

    async def get_window_bar_settings(self) -> dict:
        """Settings -> Display «Window bar»: isDefault, topMenu, plusMenu, titleBarIcons, knownIds."""
        return await self._get("/api/settings/window-bar")

    async def update_window_bar_settings(
        self,
        top_menu: list | None = None,
        plus_menu: list | None = None,
        title_bar_icons: list | None = None,
        reset: bool | None = None,
    ) -> dict:
        """Each list given replaces the saved one ({id, visible, name?, display?} items); reset=True alone restores the default bar."""
        body: dict = {}
        optional = {"topMenu": top_menu, "plusMenu": plus_menu, "titleBarIcons": title_bar_icons, "reset": reset}
        body.update({k: v for k, v in optional.items() if v is not None})  # only set fields are sent
        return await self._put("/api/settings/window-bar", body)

    async def get_background_settings(self) -> dict:
        """The workspace background picture: {imageSet, transparency}."""
        return await self._get("/api/settings/background")

    async def update_background_settings(self, transparency: int) -> dict:
        """The Display page's transparency slider, 0-100. Returns {imageSet, transparency}."""
        return await self._put("/api/settings/background", {"transparency": transparency})

    async def remove_background_image(self) -> dict:
        """The Display page's «Reset» of the background picture. Returns {removed, imageSet, transparency}."""
        return await self._delete("/api/settings/background/image")

    async def get_title_bar_settings(self) -> dict:
        """{windowActivationSync, displayTimeZone (UTC offset in hours), newYearSnow}."""
        return await self._get("/api/settings/title-bar")

    async def update_title_bar_settings(
        self,
        window_activation_sync: bool | None = None,
        display_time_zone: int | None = None,
        new_year_snow: bool | None = None,
    ) -> dict:
        """Change the title-bar toggles (display_time_zone -12 to 12); give at least one."""
        body: dict = {}
        optional = {
            "windowActivationSync": window_activation_sync,
            "displayTimeZone": display_time_zone,
            "newYearSnow": new_year_snow,
        }
        body.update({k: v for k, v in optional.items() if v is not None})  # only set fields are sent
        return await self._put("/api/settings/title-bar", body)

    async def get_update_status(self) -> dict:
        """The update status: installedVersion, offeredVersion, status, progress (while Downloading)."""
        return await self._get("/api/app/update")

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

    # ---- Density eat tasks (MC-1261) ----

    async def get_density_tasks(
        self, connection_id: int | None = None, ticker: str | None = None
    ) -> dict:
        """The «Density tasks» window's list: {count, tasks}. Optionally narrowed to a connection
        and / or a ticker.

        Each task: id, connectionId, ticker, densitySide (Buy|Sell), priceFrom, priceTo, densityPrice,
        thresholdPercent, fireWhenPulled, action (Enter|Close|Reverse), direction (None|Buy|Sell),
        sizeUsdt, maxSlippagePercent (None = no limit), baselineUsd, eatenPercent,
        status (Waiting|Paused|Fired|Cancelled|Failed), reason (None|Manual|Restart|FeedInterrupted|
        Pulled|LevelGone|OrderRejected|NoPosition), failureText, createDate (ISO 8601).
        """
        params = {"connectionId": connection_id, "ticker": ticker}
        qs = urlencode({k: v for k, v in params.items() if v is not None})
        return await self._get(f"/api/density-tasks?{qs}" if qs else "/api/density-tasks")

    async def create_density_task(
        self,
        connection_id: int,
        *,
        ticker: str,
        density_price: float,
        density_side: str | None = None,
        price_from: float | None = None,
        price_to: float | None = None,
        threshold_percent: int | None = None,
        action: str | None = None,
        direction: str | None = None,
        size_usdt: float | None = None,
        max_slippage_percent: float | None = None,
        fire_when_pulled: bool | None = None,
    ) -> dict:
        """Create a density eat task as the order-book dialog does. REAL MONEY: the task places an
        order by itself when the density is eaten (or pulled, with fire_when_pulled).

        density_price must have live volume on its side now. density_side: Buy (bid density) | Sell
        (ask density), None = from the best prices. price_from / price_to: the row (None = the density
        price only). threshold_percent 1-100 (default 70). action: Enter (default) | Close | Reverse.
        direction (Buy|Sell) and size_usdt (> 0): Enter only. max_slippage_percent 0-100 (None = no
        limit; not for Close). Returns {status, task}. 400 with the dialog's text in "error" and an
        English "reason"; 404 for an unknown connection.
        """
        body: dict = {"ticker": ticker, "densityPrice": density_price}
        optional = {
            "densitySide": density_side,
            "priceFrom": price_from,
            "priceTo": price_to,
            "thresholdPercent": threshold_percent,
            "action": action,
            "direction": direction,
            "sizeUsdt": size_usdt,
            "maxSlippagePercent": max_slippage_percent,
            "fireWhenPulled": fire_when_pulled,
        }
        body.update({k: v for k, v in optional.items() if v is not None})
        return await self._post(f"/api/connections/{connection_id}/density-tasks", body)

    async def pause_density_task(self, task_id: int) -> dict:
        """Pause a Waiting task (any other status -> 400; unknown id -> 404). Returns {status, task}."""
        return await self._post(f"/api/density-tasks/{task_id}/pause", {})

    async def resume_density_task(self, task_id: int) -> dict:
        """Resume a Paused task with a fresh baseline (any other status -> 400). REAL MONEY: the task
        is armed again. Returns {status, task}."""
        return await self._post(f"/api/density-tasks/{task_id}/resume", {})

    async def delete_density_task(self, task_id: int) -> dict:
        """Delete one task; returns {status, task: None}. Unknown id -> 404."""
        return await self._delete(f"/api/density-tasks/{task_id}")

    async def delete_density_tasks(self, inactive_only: bool = False) -> dict:
        """Delete every task, or with inactive_only only the Fired, Cancelled (pulled) and Failed
        ones. Returns {status, deleted}."""
        return await self._delete(
            "/api/density-tasks?inactiveOnly=true" if inactive_only else "/api/density-tasks"
        )

    async def get_density_task_templates(self) -> dict:
        """The «Density task settings» templates: {count, templates}. «Default» (id -1, isDefault)
        is virtual and read only. Each: id, name, isDefault, wholeRow, thresholdPercent, action,
        direction, sizeMode (WorkingVolume|Fixed), sizeUsdt, maxSlippagePercent, fireWhenPulled,
        hotkey, hotkeyEnabled (the hotkey is read only)."""
        return await self._get("/api/density-task-templates")

    @staticmethod
    def _density_task_template_body(
        name: str | None,
        whole_row: bool | None,
        threshold_percent: int | None,
        action: str | None,
        direction: str | None,
        size_mode: str | None,
        size_usdt: float | None,
        max_slippage_percent: float | None,
        clear_max_slippage: bool | None,
        fire_when_pulled: bool | None,
    ) -> dict:
        fields = {
            "name": name,
            "wholeRow": whole_row,
            "thresholdPercent": threshold_percent,
            "action": action,
            "direction": direction,
            "sizeMode": size_mode,
            "sizeUsdt": size_usdt,
            "maxSlippagePercent": max_slippage_percent,
            "clearMaxSlippage": clear_max_slippage,
            "fireWhenPulled": fire_when_pulled,
        }
        return {k: v for k, v in fields.items() if v is not None}

    async def create_density_task_template(
        self,
        name: str,
        *,
        whole_row: bool | None = None,
        threshold_percent: int | None = None,
        action: str | None = None,
        direction: str | None = None,
        size_mode: str | None = None,
        size_usdt: float | None = None,
        max_slippage_percent: float | None = None,
        clear_max_slippage: bool | None = None,
        fire_when_pulled: bool | None = None,
    ) -> dict:
        """Create a template; returns {status, template}. action: Enter|Close|Reverse; direction:
        None|Buy|Sell; size_mode: WorkingVolume|Fixed (Fixed needs size_usdt > 0); threshold 1-100;
        slippage 0-100. The hotkey is read only (no parameter). 400 with the window's text on an empty
        or duplicate name or a value out of range."""
        return await self._post(
            "/api/density-task-templates",
            self._density_task_template_body(
                name, whole_row, threshold_percent, action, direction, size_mode, size_usdt,
                max_slippage_percent, clear_max_slippage, fire_when_pulled,
            ),
        )

    async def update_density_task_template(
        self,
        template_id: int,
        *,
        name: str | None = None,
        whole_row: bool | None = None,
        threshold_percent: int | None = None,
        action: str | None = None,
        direction: str | None = None,
        size_mode: str | None = None,
        size_usdt: float | None = None,
        max_slippage_percent: float | None = None,
        clear_max_slippage: bool | None = None,
        fire_when_pulled: bool | None = None,
    ) -> dict:
        """Change only the given fields of a template; returns {status, template}.
        clear_max_slippage=True removes the slippage limit (not together with max_slippage_percent).
        -1 (Default) -> 400; unknown id -> 404."""
        return await self._put(
            f"/api/density-task-templates/{template_id}",
            self._density_task_template_body(
                name, whole_row, threshold_percent, action, direction, size_mode, size_usdt,
                max_slippage_percent, clear_max_slippage, fire_when_pulled,
            ),
        )

    async def delete_density_task_template(self, template_id: int) -> dict:
        """Delete a template. -1 (Default) -> 400; unknown id -> 404."""
        return await self._delete(f"/api/density-task-templates/{template_id}")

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
        ZoomStepMode="Linear" | "Logarithmic" | "Logarithmic125" (per wheel notch Linear
        moves by the price-step multiplier, Logarithmic by one rung of 1, 2, 3 ... 9, 10,
        20 ..., Logarithmic125 by one rung of 1, 2, 5, 10, 20, 50 ...; a row saved without
        the field reads back "Logarithmic").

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
        App-wide before MC-1278 and per book now: ``AmountBarFillEdge``, ``ClusterBarFillEdge``, ``AmountTextEdge``,
        ``ClusterTextEdge`` ("Left" | "Right"), ``ShowClusterChangePercent``, ``SaveClusterDataLocally``,
        ``PriceChangePercentDecimals`` ("Adaptive" | "Zero" | "One" | "Two") and ``OpenPositionPanelPosition``
        ("Top" | "Bottom"); they read None when the book has no value of its own (its connection's, then the
        app-wide value is in effect).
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

    async def get_instrument_chart_settings(self, connection_id: int, ticker: str) -> dict:
        """The chart settings of one instrument (MC-1278): connectionId, ticker and "values".

        "values" holds every key as in effect: the instrument's own value, then its connection's, then the
        app-wide one; None = not set. A connection that is not open -> 404, an unknown ticker -> 400.
        """
        return await self._get(
            f"/api/connections/{connection_id}/chart-settings?Ticker={ticker}"
        )

    async def update_instrument_chart_settings(
        self, connection_id: int, ticker: str, values: dict, apply_to: Optional[str] = None
    ) -> dict:
        """Change chart settings of one instrument; open charts of it change at once.

        values: the keys to change, named as get_instrument_chart_settings returns them, e.g.
        ``{"VolumeBarWidthPercent": 60, "RayColor": "#FF00FF00"}``; a key left out keeps its value, None = not set.
        apply_to: "instrument" (default), "connection" (every instrument of the connection) or "everywhere".
        Every value is checked first: an unknown key or value -> 400 and nothing is written.
        """
        body: dict = {"values": values}
        if apply_to is not None:
            body["applyTo"] = apply_to
        return await self._put(
            f"/api/connections/{connection_id}/chart-settings?Ticker={ticker}", body
        )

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
        """Settings -> General -> Combo: where a combo opens, its chart, sizes, order books per combo window, headers, linking, venue selection, the combo chart's four slot timeframes (chartTimeFrames, MC-1262) and the exchange list (exchanges: [{ marketId, included }]).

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

    # ---- Candles, 24h values, mark price (MC-1262) ----

    async def get_candles(
        self,
        connection_id: int,
        ticker: str,
        time_frame: str,
        from_time: int | str | None = None,
        to_time: int | str | None = None,
        limit: int | None = None,
    ) -> dict:
        """Price candles (OHLCV) of any ticker and timeframe (S1 ... D1), the history the chart loads.

        from_time / to_time are Unix milliseconds or an ISO 8601 time (UTC when it names no zone). Without them
        the newest 100 candles; with from_time up to 1000 by default (limit 1-5000).

        Returns a dict with keys: connectionId, ticker, timeFrame, count, truncated, reason, candles (each: time,
        open, high, low, close, volume), oldest first. time is the candle's START; volume is in the quote currency.
        """
        qs = [f"Ticker={quote(ticker, safe='')}", f"TimeFrame={quote(time_frame, safe='')}"]
        if from_time is not None:
            qs.append(f"From={quote(str(from_time), safe='')}")
        if to_time is not None:
            qs.append(f"To={quote(str(to_time), safe='')}")
        if limit is not None:
            qs.append(f"Limit={limit}")
        return await self._get(f"/api/connections/{connection_id}/candles?{'&'.join(qs)}")

    async def get_ticker_stats(self, connection_id: int, ticker: str) -> dict:
        """The 24h price change in percent and the 24h volume in USDT, the values the watchlist shows.

        Returns a dict with keys: connectionId, ticker, priceChangePercent24h, volumeUsdt24h, reason
        (both values None, with a reason, when the venue sent none in time).
        """
        return await self._get(f"/api/connections/{connection_id}/ticker-stats?Ticker={quote(ticker, safe='')}")

    async def get_mark_price(self, connection_id: int, ticker: str) -> dict:
        """Mark price, index price, funding rate and funding time now (may take about 10 s when the venue sends none).

        Returns a dict with keys: connectionId, ticker, markPrice, indexPrice, fundingRate, fundingTime, reason.
        A value the venue did not send is None (a spot market has none).
        """
        return await self._get(f"/api/connections/{connection_id}/mark-price?Ticker={quote(ticker, safe='')}")
