using Newtonsoft.Json;

namespace MetaScalp.Sdk;

// ============ REST Models ============

public class PingResponse
{
    public string App { get; set; } = "";
    public string Version { get; set; } = "";
}

public class ConnectionDto
{
    public long Id { get; set; }
    public string Name { get; set; } = "";
    public string Exchange { get; set; } = "";
    public int ExchangeId { get; set; }
    public string Market { get; set; } = "";
    public int MarketType { get; set; }
    public int State { get; set; }
    public bool ViewMode { get; set; }
    public bool DemoMode { get; set; }
}

public class ConnectionsResponse
{
    public List<ConnectionDto> Connections { get; set; } = new();
}

public class TickerDto
{
    public string Name { get; set; } = "";
    public string BaseAsset { get; set; } = "";
    public string QuoteAsset { get; set; } = "";
    public bool IsTradingAllowed { get; set; }
    public decimal PriceIncrement { get; set; }
    public decimal SizeIncrement { get; set; }
    public decimal MinSize { get; set; }
    public decimal? MaxSize { get; set; }
    /// <summary>The venue's description of the instrument (MC-1262); null where it gives none.</summary>
    public string? Description { get; set; }
    /// <summary>Market type name, e.g. Spot, UsdtPerpetual, Bond; the connection's market where the venue sets none.</summary>
    public string MarketType { get; set; } = "";
    public decimal? StepPrice { get; set; }
    public decimal? LotVolume { get; set; }
    public bool IsShortAllowed { get; set; }
    /// <summary>The venue's daily price band; null where it publishes none.</summary>
    public decimal? UpperPriceLimit { get; set; }
    public decimal? LowerPriceLimit { get; set; }
    /// <summary>Expiry / maturity date; null where the venue gives none.</summary>
    public DateOnly? ExpiryDate { get; set; }
    /// <summary>Known for instruments listed within the last 30 days; null otherwise.</summary>
    public DateTimeOffset? ListingDate { get; set; }
}

public class TickersResponse
{
    public long ConnectionId { get; set; }
    public int Count { get; set; }
    public List<TickerDto> Tickers { get; set; } = new();
}

public class OrderDto
{
    public long Id { get; set; }
    public string Ticker { get; set; } = "";
    public string? ClientId { get; set; }
    public int Side { get; set; }
    public decimal Price { get; set; }
    public decimal Size { get; set; }
    public decimal FilledSize { get; set; }
    public decimal FilledPrice { get; set; }
    public decimal RemainingSize { get; set; }
    public int Status { get; set; }
    public int Type { get; set; }
    public decimal? TriggerPrice { get; set; }
    public string CreateDate { get; set; } = "";
}

public class OrdersResponse
{
    public long ConnectionId { get; set; }
    /// <summary>Null when the request named no ticker (every open order of the account, MC-1131).</summary>
    public string? Ticker { get; set; }
    /// <summary>Only without a ticker: true = one account-wide exchange read, false = the Orders window's per-ticker reads.</summary>
    public bool? AccountWide { get; set; }
    public int Count { get; set; }
    public List<OrderDto> Orders { get; set; } = new();
}

public class PositionDto
{
    public long Id { get; set; }
    public string Ticker { get; set; } = "";
    public int Side { get; set; }
    public decimal Size { get; set; }
    public decimal AvgPrice { get; set; }
    public int MarginMode { get; set; }
}

public class PositionsResponse
{
    public long ConnectionId { get; set; }
    public int Count { get; set; }
    public List<PositionDto> Positions { get; set; } = new();
}

public class BalanceDto
{
    public string Coin { get; set; } = "";
    public decimal Total { get; set; }
    public decimal Free { get; set; }
    public decimal Locked { get; set; }
}

public class BalanceResponse
{
    public long ConnectionId { get; set; }
    public int Count { get; set; }
    public List<BalanceDto> Balances { get; set; } = new();
}

public class PlaceOrderRequest
{
    public string Ticker { get; set; } = "";
    public int Side { get; set; }
    public decimal Price { get; set; }
    public decimal Size { get; set; }
    public int Type { get; set; }
    public bool ReduceOnly { get; set; }
}

public class ComboRequest
{
    [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
    public string? Ticker { get; set; }

    [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
    public List<string>? Tickers { get; set; }

    /// <summary>null (default) = not sent = the combo takes focus; false = opens in the background.</summary>
    [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
    public bool? Activate { get; set; }

    /// <summary>Connection ids from GET /api/connections: exactly these books, in this order. null = not sent.</summary>
    [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
    public List<long>? Connections { get; set; }

    /// <summary>Exchanges as GET /api/connections returns them in «exchange» (case-insensitive): every active
    /// connection of these exchanges where the ticker trades, items in this order. A plain name converts to an
    /// item without a market (<c>Exchanges = new() { "MEXC", new("Binance", "futures") }</c>), and a
    /// <c>List&lt;string&gt;</c> or <c>string[]</c> of names converts to the whole list, as in earlier versions. Not
    /// together with <see cref="Connections"/>. null = not sent.</summary>
    [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
    public ComboExchangeList? Exchanges { get; set; }

    /// <summary>Only with <see cref="Exchanges"/>: keep only this market on every listed exchange without a market
    /// of its own - "spot", "futures" (every futures/perpetual type) or an exact market type name,
    /// case-insensitive. null = not sent.</summary>
    [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
    public string? Market { get; set; }

    /// <summary>An arbitrage pair: one book per leg, in this order (the first leg on the left). Alone - with no
    /// other field but <see cref="Activate"/>; at least 2 legs. null = not sent.</summary>
    [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
    public List<ComboLeg>? Legs { get; set; }
}

/// <summary>One <see cref="ComboRequest.Legs"/> item.</summary>
public class ComboLeg
{
    public ComboLeg(string exchange, string market, string ticker)
    {
        Exchange = exchange;
        Market = market;
        Ticker = ticker;
    }

    /// <summary>As GET /api/connections returns it in «exchange»; case, spaces and dots do not matter.</summary>
    [JsonProperty("exchange")]
    public string Exchange { get; set; }

    /// <summary>"spot", "futures" or an exact market type name, case-insensitive.</summary>
    [JsonProperty("market")]
    public string Market { get; set; }

    /// <summary>e.g. "ZKLUSDT"; the terminal finds the venue's own symbol and keeps the quote.</summary>
    [JsonProperty("ticker")]
    public string Ticker { get; set; }
}

/// <summary>POST /api/combo answer. Opened / Existing come with <see cref="ComboRequest.Legs"/> (Existing: the pair
/// was already open and was brought to the front).</summary>
public class ComboResponse : StatusResponse
{
    public bool? Opened { get; set; }

    public bool? Existing { get; set; }
}

/// <summary>POST /api/ui/windows. Geometry omitted: the window lands where it does today for its type.</summary>
public class OpenWindowRequest
{
    /// <summary>workspace, lightWorkspace, chart, tradingViewChart, watchlist, screener, lineNotifications, finres, userTrades, listing, positions, orders, densityTasks, timeAndSales, densityMap, liquidations, largeTrades, arbitrageScreener, twapScreener or messenger (the last ten since MC-1127: one window each, a shown one is raised).</summary>
    public string WindowType { get; set; } = "";

    [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
    public double? Top { get; set; }

    [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
    public double? Left { get; set; }

    [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
    public double? Height { get; set; }

    [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
    public double? Width { get; set; }

    /// <summary>0-based target screen.</summary>
    [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
    public int? Monitor { get; set; }

    /// <summary>Screener only: open it on this saved template.</summary>
    [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
    public long? TemplateId { get; set; }

    /// <summary>Screener only, not with <see cref="TemplateId"/> (MC-1130): several templates checked in one window, the first is the main one.</summary>
    [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
    public List<long>? TemplateIds { get; set; }

    /// <summary>chart / tradingViewChart / timeAndSales only, with <see cref="Ticker"/>: the connection the chart or tape opens on. Null: an empty chart, as before.</summary>
    [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
    public long? ConnectionId { get; set; }

    /// <summary>chart / tradingViewChart / timeAndSales only, with <see cref="ConnectionId"/>: the ticker, found by search on that connection (ETH finds ETHUSDT).</summary>
    [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
    public string? Ticker { get; set; }
}

/// <summary>Where the window landed (post-clamp); <see cref="WindowId"/> is null for the singleton types.</summary>
public class OpenWindowResponse
{
    public long? WindowId { get; set; }
    public int WindowType { get; set; }
    public double Top { get; set; }
    public double Left { get; set; }
    public double Height { get; set; }
    public double Width { get; set; }
}

/// <summary>PUT /api/ui/documents/{externalId}/ticker.</summary>
public class SetDocumentTickerRequest
{
    public string Ticker { get; set; } = "";

    /// <summary>Null: the document's own connection. Required for an empty document.</summary>
    [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
    public long? ConnectionId { get; set; }
}

/// <summary>MC-1129: POST /api/ui/quick-layouts, the «+» menu's quick layout. Unset fields are not sent.</summary>
public class QuickLayoutRequest
{
    /// <summary>1-4, the picker's rows.</summary>
    public int Rows { get; set; }

    /// <summary>1-20, the picker's columns.</summary>
    public int Columns { get; set; }

    /// <summary>Each book with its own linked chart. Null: the picker's saved «With charts» choice (never changed by the route).</summary>
    [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
    public bool? WithCharts { get; set; }

    /// <summary>An open workspace window (GET /api/ui/state): the grid becomes a new tab there. Null: a new workspace window.</summary>
    [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
    public long? WindowId { get; set; }

    /// <summary>Null: the menu's name (Tab N).</summary>
    [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
    public string? TabName { get; set; }
}

/// <summary>One cell of a quick layout, in grid order (row by row, 0-based).</summary>
public class QuickLayoutCell
{
    public int Row { get; set; }
    public int Column { get; set; }

    /// <summary>The order book's externalId.</summary>
    public string OrderBook { get; set; } = "";

    /// <summary>The book's linked chart's externalId; null without charts.</summary>
    public string? Chart { get; set; }
}

/// <summary>Response of <c>OpenQuickLayoutAsync</c>: the window, the tab and its documents by cell.</summary>
public class QuickLayoutResponse
{
    public long WindowId { get; set; }
    public long TabId { get; set; }
    public string? TabName { get; set; }
    public bool NewWindow { get; set; }
    public int Rows { get; set; }
    public int Columns { get; set; }
    public bool WithCharts { get; set; }
    public List<QuickLayoutCell> Cells { get; set; } = new();
}

/// <summary>MC-1129: POST /api/ui/combo-charts, the order book's «Open combo chart».</summary>
public class ComboChartRequest
{
    public long ConnectionId { get; set; }

    /// <summary>Found by search on the connection, e.g. BTCUSDT.</summary>
    public string Ticker { get; set; } = "";
}

/// <summary>Response of <c>OpenComboChartAsync</c>: one window, one tab named after the ticker, 4 charts.</summary>
public class ComboChartResponse
{
    public long WindowId { get; set; }
    public long? TabId { get; set; }
    public long ConnectionId { get; set; }
    public string Ticker { get; set; } = "";

    /// <summary>The 4 charts' externalIds in slot order.</summary>
    public List<string> Charts { get; set; } = new();
}

/// <summary>A run of consecutive recorded hours, Unix milliseconds.</summary>
public class ReplayPeriod
{
    public long From { get; set; }
    public long To { get; set; }
}

/// <summary>Response of <c>GetReplayAvailabilityAsync</c>. A market the replay does not record: Supported = false with
/// a Reason, the other fields unset.</summary>
public class ReplayAvailabilityResponse
{
    public long ConnectionId { get; set; }
    public string Ticker { get; set; } = "";
    public bool Supported { get; set; }
    public string? Reason { get; set; }

    /// <summary>The range read, Unix milliseconds.</summary>
    public long? From { get; set; }
    public long? To { get; set; }

    /// <summary>The shortest and the longest replay.</summary>
    public long? MinLengthMs { get; set; }
    public long? MaxLengthMs { get; set; }

    /// <summary>The player bar's speeds.</summary>
    public List<double> Speeds { get; set; } = new();

    /// <summary>Starts of the recorded hours (Unix milliseconds), oldest first.</summary>
    public List<long> Hours { get; set; } = new();

    /// <summary>Runs of consecutive recorded hours, never past now.</summary>
    public List<ReplayPeriod> Periods { get; set; } = new();
}

/// <summary>MC-1129: POST /api/ui/documents/{externalId}/replay, the replay picker's Play. Times in Unix milliseconds.</summary>
public class StartReplayRequest
{
    public long From { get; set; }
    public long To { get; set; }

    /// <summary>0.25, 0.5, 1, 2, 4 or 10. Null: 1.</summary>
    [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
    public double? Speed { get; set; }

    /// <summary>Null: true (plays once downloaded); false = paused at the start.</summary>
    [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
    public bool? AutoPlay { get; set; }
}

/// <summary>MC-1129: POST /api/ui/documents/{externalId}/replay/control. Give at least one; unset fields are not sent.</summary>
public class ControlReplayRequest
{
    /// <summary>true = play, false = pause.</summary>
    [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
    public bool? Playing { get; set; }

    /// <summary>0.25, 0.5, 1, 2, 4 or 10.</summary>
    [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
    public double? Speed { get; set; }

    /// <summary>A moment inside the period, Unix milliseconds.</summary>
    [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
    public long? Seek { get; set; }
}

/// <summary>The replay of an order book as its player bar shows it. Times in Unix milliseconds.</summary>
public class ReplayState
{
    /// <summary>loading, playing, paused, ended (paused at the end) or failed.</summary>
    public string State { get; set; } = "";

    /// <summary>On failed: the bar's line («Nothing recorded in this range», «Replay failed: …»); otherwise null.</summary>
    public string? Reason { get; set; }

    /// <summary>The replay clock.</summary>
    public long Time { get; set; }
    public double Speed { get; set; }
    public long From { get; set; }
    public long To { get; set; }

    /// <summary>Download progress, 0-1.</summary>
    public double Progress { get; set; }
}

/// <summary>Response of <c>StopReplayAsync</c>.</summary>
public class StopReplayResponse
{
    public bool Stopped { get; set; }
    public string ExternalId { get; set; } = "";
}

/// <summary>The <see cref="ComboRequest.Exchanges"/> list. Converts from a list or array of plain names, so code
/// written for the earlier <c>List&lt;string&gt;</c> property still compiles.</summary>
public class ComboExchangeList : List<ComboExchange>
{
    public ComboExchangeList()
    {
    }

    public ComboExchangeList(IEnumerable<ComboExchange> items)
        : base(items)
    {
    }

    public static implicit operator ComboExchangeList(List<string> names)
    {
        return new ComboExchangeList(names.Select(n => new ComboExchange(n)));
    }

    public static implicit operator ComboExchangeList(string[] names)
    {
        return new ComboExchangeList(names.Select(n => new ComboExchange(n)));
    }
}

/// <summary>One <see cref="ComboRequest.Exchanges"/> item: the exchange and, optionally, its own market. Sent as
/// the plain name when <see cref="Market"/> is null, so older terminals still accept it.</summary>
[JsonConverter(typeof(ComboExchangeConverter))]
public class ComboExchange
{
    public ComboExchange(string exchange, string? market = null)
    {
        Exchange = exchange;
        Market = market;
    }

    public string Exchange { get; set; }

    /// <summary>"spot", "futures" or an exact market type name; null = the request's Market, or every market.</summary>
    public string? Market { get; set; }

    public static implicit operator ComboExchange(string exchange)
    {
        return new ComboExchange(exchange);
    }
}

internal class ComboExchangeConverter : JsonConverter<ComboExchange>
{
    public override void WriteJson(JsonWriter writer, ComboExchange? value, JsonSerializer serializer)
    {
        if (value == null)
        {
            writer.WriteNull();
            return;
        }

        if (value.Market == null)
        {
            writer.WriteValue(value.Exchange);
            return;
        }

        writer.WriteStartObject();
        writer.WritePropertyName("exchange");
        writer.WriteValue(value.Exchange);
        writer.WritePropertyName("market");
        writer.WriteValue(value.Market);
        writer.WriteEndObject();
    }

    public override ComboExchange? ReadJson(JsonReader reader, Type objectType, ComboExchange? existingValue,
        bool hasExistingValue, JsonSerializer serializer)
    {
        if (reader.TokenType == JsonToken.Null)
        {
            return null;
        }

        if (reader.TokenType == JsonToken.String)
        {
            return new ComboExchange((string)reader.Value!);
        }

        var item = Newtonsoft.Json.Linq.JObject.Load(reader);
        return new ComboExchange((string?)item["exchange"] ?? "", (string?)item["market"]);
    }
}

public class StatusResponse
{
    public string Status { get; set; } = "";
}

public class PlaceOrderResponse
{
    public string Status { get; set; } = "";
    public string ClientId { get; set; } = "";
    public double ExecutionTimeMs { get; set; }
}

public class CancelOrderRequest
{
    public string Ticker { get; set; } = "";
    public long OrderId { get; set; }
    public int Type { get; set; }
}

// ============ Socket Models ============

public class OrderUpdateData
{
    public long ConnectionId { get; set; }
    public long OrderId { get; set; }
    public string Ticker { get; set; } = "";
    public string Side { get; set; } = "";
    public string Type { get; set; } = "";
    public decimal Price { get; set; }
    public decimal FilledPrice { get; set; }
    public decimal Size { get; set; }
    public decimal FilledSize { get; set; }
    public decimal Fee { get; set; }
    public string? FeeCurrency { get; set; }
    public string Status { get; set; } = "";
    public DateTimeOffset Time { get; set; }
}

public class PositionUpdateData
{
    public long ConnectionId { get; set; }
    public long PositionId { get; set; }
    public string Ticker { get; set; } = "";
    public string Side { get; set; } = "";
    public decimal Size { get; set; }
    public decimal AvgPrice { get; set; }
    public decimal AvgPriceFix { get; set; }
    public decimal AvgPriceDyn { get; set; }
    public string Status { get; set; } = "";
}

public class BalanceUpdateData
{
    public long ConnectionId { get; set; }
    public List<BalanceDto> Balances { get; set; } = new();
}

public class FinresDto
{
    public string Currency { get; set; } = "";
    public decimal Result { get; set; }
    public decimal Fee { get; set; }
    public decimal Funds { get; set; }
    public decimal Available { get; set; }
    public decimal Blocked { get; set; }
}

public class FinresUpdateData
{
    public long ConnectionId { get; set; }
    public List<FinresDto> Finreses { get; set; } = new();
}

public class TradeDto
{
    public decimal Price { get; set; }
    public decimal Size { get; set; }
    public string Side { get; set; } = "";
    public DateTimeOffset Time { get; set; }
}

public class TradeUpdateData
{
    public long ConnectionId { get; set; }
    public string Ticker { get; set; } = "";
    public List<TradeDto> Trades { get; set; } = new();
}

public class OrderBookOrderDto
{
    public decimal Price { get; set; }
    public decimal Size { get; set; }
    public string Type { get; set; } = "";
}

public class OrderBookSnapshotData
{
    public long ConnectionId { get; set; }
    public string Ticker { get; set; } = "";
    public List<OrderBookOrderDto> Asks { get; set; } = new();
    public List<OrderBookOrderDto> Bids { get; set; } = new();
    public OrderBookOrderDto? BestAsk { get; set; }
    public OrderBookOrderDto? BestBid { get; set; }
}

/// <summary>
/// Response from <see cref="MetaScalpClient.GetOrderBookSnapshotAsync"/>. Same shape as the WS
/// <c>orderbook_snapshot</c> message but with an additional <c>UpdateId</c> from the exchange.
/// </summary>
public class OrderBookSnapshotResponse
{
    public long ConnectionId { get; set; }
    public string Ticker { get; set; } = "";
    public decimal UpdateId { get; set; }
    public List<OrderBookOrderDto> Asks { get; set; } = new();
    public List<OrderBookOrderDto> Bids { get; set; } = new();
    public OrderBookOrderDto? BestAsk { get; set; }
    public OrderBookOrderDto? BestBid { get; set; }
}

// ---- Cluster (footprint) snapshot ----

/// <summary>One price level of a cluster column.</summary>
public class ClusterItemDto
{
    public decimal Price { get; set; }
    /// <summary>Seller-initiated volume at this price.</summary>
    public decimal AskSize { get; set; }
    /// <summary>Buyer-initiated volume at this price.</summary>
    public decimal BidSize { get; set; }
}

public class ClusterColumnDto
{
    public DateTimeOffset StartTime { get; set; }
    public decimal AsksSum { get; set; }
    public decimal BidsSum { get; set; }
    /// <summary>Price levels ordered by price descending (highest first).</summary>
    public List<ClusterItemDto> Items { get; set; } = new();
}

/// <summary>Response of <c>GetClusterSnapshotAsync</c>. <see cref="Columns"/> is chronological: oldest first, newest last.</summary>
public class ClusterSnapshotResponse
{
    public string Ticker { get; set; } = "";
    public string TimeFrame { get; set; } = "";
    public int ZoomIndex { get; set; }
    public decimal PriceIncrement { get; set; }
    public List<ClusterColumnDto> Columns { get; set; } = new();
}

public class OrderBookUpdateData
{
    public long ConnectionId { get; set; }
    public string Ticker { get; set; } = "";
    public List<OrderBookOrderDto> Updates { get; set; } = new();
}

public class MarkPriceUpdateData
{
    public long ConnectionId { get; set; }
    public string Ticker { get; set; } = "";
    public decimal MarkPrice { get; set; }
}

public class FundingUpdateData
{
    public long ConnectionId { get; set; }
    public string Ticker { get; set; } = "";
    public decimal FundingRate { get; set; }
    public DateTimeOffset FundingTime { get; set; }
}

/// <summary>MC-898: open interest in base coin (never USD); derivative venues with open interest.</summary>
public class OpenInterestUpdateData
{
    public long ConnectionId { get; set; }
    public string Ticker { get; set; } = "";
    public decimal OpenInterest { get; set; }
    public DateTimeOffset Time { get; set; }
    public string Unit { get; set; } = "base";
}

public class OpenInterestPoint
{
    public DateTimeOffset Time { get; set; }
    public decimal OpenInterest { get; set; }
}

public class OpenInterestHistoryResponse
{
    public long ConnectionId { get; set; }
    public string Ticker { get; set; } = "";
    public string TimeFrame { get; set; } = "";
    public string Unit { get; set; } = "base";
    public bool HistoryAvailable { get; set; }
    public string? Reason { get; set; }
    public List<OpenInterestPoint> Points { get; set; } = new();
}

/// <summary>MET-2380: one open-interest candle by the second, from MetaScalp's cluster service (not from the exchange).</summary>
public class OpenInterestCandle
{
    /// <summary>START of the candle (UTC, on the timeframe grid).</summary>
    public DateTimeOffset Time { get; set; }
    /// <summary>The previous candle's close.</summary>
    public decimal Open { get; set; }
    public decimal High { get; set; }
    public decimal Low { get; set; }
    public decimal Close { get; set; }
}

/// <summary>Response of <c>GetOpenInterestCandlesAsync</c>. <see cref="Candles"/> is oldest first.</summary>
public class OpenInterestCandlesResponse
{
    public long ConnectionId { get; set; }
    public string Ticker { get; set; } = "";
    public string TimeFrame { get; set; } = "";
    public string Unit { get; set; } = "base";
    /// <summary>false when the service has nothing for the request (a contract it does not collect, a range with no
    /// candles, a time older than one day): Candles is empty, see Reason.</summary>
    public bool CandlesAvailable { get; set; }
    public string? Reason { get; set; }
    public List<OpenInterestCandle> Candles { get; set; } = new();
}

// ---- Candles, 24h values, mark price (MC-1262) ----

/// <summary>One price candle. Time is the candle's START (UTC); Volume is in the quote currency.</summary>
public class Candle
{
    public DateTimeOffset Time { get; set; }
    public decimal Open { get; set; }
    public decimal High { get; set; }
    public decimal Low { get; set; }
    public decimal Close { get; set; }
    public decimal Volume { get; set; }
}

/// <summary>Response of <c>GetCandlesAsync</c>. <see cref="Candles"/> is oldest first.</summary>
public class CandlesResponse
{
    public long ConnectionId { get; set; }
    public string Ticker { get; set; } = "";
    public string TimeFrame { get; set; } = "";
    public int Count { get; set; }
    /// <summary>The range holds more candles than the limit: the newest ones are returned.</summary>
    public bool Truncated { get; set; }
    /// <summary>Set when there are no candles.</summary>
    public string? Reason { get; set; }
    public List<Candle> Candles { get; set; } = new();
}

/// <summary>candle_update: the subscribed candle as it is now.</summary>
public class CandleUpdateData : Candle
{
    public long ConnectionId { get; set; }
    public string Ticker { get; set; } = "";
    public string TimeFrame { get; set; } = "";
    /// <summary>true on a candle whose time is over.</summary>
    public bool Closed { get; set; }
    /// <summary>true on a candle that was already running when the live data started: it can miss trades, its volume can be too low.</summary>
    public bool Partial { get; set; }
}

/// <summary>Response of <c>GetTickerStatsAsync</c>; both values null (with Reason) when the venue sent none in time.</summary>
public class TickerStatsResponse
{
    public long ConnectionId { get; set; }
    public string Ticker { get; set; } = "";
    public decimal? PriceChangePercent24h { get; set; }
    public double? VolumeUsdt24h { get; set; }
    public string? Reason { get; set; }
}

public class TickerStatsUpdateData
{
    public long ConnectionId { get; set; }
    public string Ticker { get; set; } = "";
    public decimal PriceChangePercent24h { get; set; }
    public double VolumeUsdt24h { get; set; }
}

/// <summary>Response of <c>GetMarkPriceAsync</c>; a value the venue did not send is null (a spot market has none).</summary>
public class MarkPriceResponse
{
    public long ConnectionId { get; set; }
    public string Ticker { get; set; } = "";
    public decimal? MarkPrice { get; set; }
    public decimal? IndexPrice { get; set; }
    public decimal? FundingRate { get; set; }
    public DateTimeOffset? FundingTime { get; set; }
    public string? Reason { get; set; }
}

// ---- One open chart (MC-1262) ----

public class ChartLevel
{
    /// <summary>Venue price.</summary>
    public decimal Price { get; set; }
    public DateTimeOffset Time { get; set; }
}

public class ChartLevels
{
    public List<ChartLevel> SwingHighs { get; set; } = new();
    public List<ChartLevel> SwingLows { get; set; } = new();
    public decimal? DayHigh { get; set; }
    public decimal? DayLow { get; set; }
}

public class DocumentChart
{
    /// <summary>Regular (SciChart) or TradingView.</summary>
    public string Engine { get; set; } = "";
    public long ConnectionId { get; set; }
    public string Ticker { get; set; } = "";
    public string TimeFrame { get; set; } = "";
    public bool AutoLevels { get; set; }
    public bool ShowTrades { get; set; }
    public bool ShowOrders { get; set; }
    /// <summary>null on a SciChart chart.</summary>
    public bool? ShowSignalUserLevels { get; set; }
    /// <summary>null on a SciChart chart.</summary>
    public bool? ShowSideToolbar { get; set; }
    /// <summary>null when the chart has no open-interest pane, or a TradingView page did not answer.</summary>
    public bool? ShowOpenInterest { get; set; }
    /// <summary>The levels auto levels draws now; null when they are off or a TradingView page did not answer.</summary>
    public ChartLevels? Levels { get; set; }
}

/// <summary>PUT /api/ui/documents/{externalId}/chart: at least one field; null fields are not sent.</summary>
public class UpdateDocumentChartRequest
{
    [JsonProperty("autoLevels", NullValueHandling = NullValueHandling.Ignore)]
    public bool? AutoLevels { get; set; }
    [JsonProperty("showTrades", NullValueHandling = NullValueHandling.Ignore)]
    public bool? ShowTrades { get; set; }
    [JsonProperty("showOrders", NullValueHandling = NullValueHandling.Ignore)]
    public bool? ShowOrders { get; set; }
    /// <summary>TradingView charts only.</summary>
    [JsonProperty("showSignalUserLevels", NullValueHandling = NullValueHandling.Ignore)]
    public bool? ShowSignalUserLevels { get; set; }
    /// <summary>TradingView charts only.</summary>
    [JsonProperty("showSideToolbar", NullValueHandling = NullValueHandling.Ignore)]
    public bool? ShowSideToolbar { get; set; }
    [JsonProperty("showOpenInterest", NullValueHandling = NullValueHandling.Ignore)]
    public bool? ShowOpenInterest { get; set; }
}

public class DocumentChartResponse
{
    public string Status { get; set; } = "";
    public DocumentChart Chart { get; set; } = new();
}

public class ChartDrawing
{
    public string Id { get; set; } = "";
    /// <summary>TradingView's tool name: trend_line, fib_retracement, rectangle, text ...</summary>
    public string Type { get; set; } = "";
    public List<ChartLevel> Points { get; set; } = new();
    public string? Text { get; set; }
}

public class ChartIndicator
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public bool Visible { get; set; }
    /// <summary>Keyed by the study's own input ids.</summary>
    public Dictionary<string, object?> Inputs { get; set; } = new();
}

public class TradingViewObjectsResponse
{
    public string ExternalId { get; set; } = "";
    public List<ChartDrawing> Drawings { get; set; } = new();
    public List<ChartIndicator> Indicators { get; set; } = new();
}

public class NotificationDto
{
    public string Type { get; set; } = "";
    public string Exchange { get; set; } = "";
    public long ExchangeId { get; set; }
    public string ExchangeLogo { get; set; } = "";
    public string Market { get; set; } = "";
    public string MarketType { get; set; } = "";
    public string Ticker { get; set; } = "";
    public decimal Price { get; set; }
    public decimal Size { get; set; }
    public string TabName { get; set; } = "";
    public string Color { get; set; } = "";
    public DateTimeOffset Date { get; set; }
}

public class NotificationSnapshotData
{
    public List<NotificationDto> Notifications { get; set; } = new();
}

public class NotificationUpdateData
{
    public List<NotificationDto> Notifications { get; set; } = new();
}

public class SignalLevelDto
{
    public long Id { get; set; }
    public long ConnectionId { get; set; }
    public string Ticker { get; set; } = "";
    public decimal Price { get; set; }
    public bool IsTriggered { get; set; }
    public DateTimeOffset? TriggerTime { get; set; }
    public string TriggerRule { get; set; } = "";
}

public class SignalLevelsResponse
{
    public long ConnectionId { get; set; }
    public string Ticker { get; set; } = "";
    public int Count { get; set; }
    public List<SignalLevelDto> SignalLevels { get; set; } = new();
}

public class PlaceSignalLevelRequest
{
    public string Ticker { get; set; } = "";
    public decimal Price { get; set; }
}

public class OrderBookSettingsDto
{
    // Trading
    public bool? NotificationTradeHasBeenMade { get; set; }
    public int? OrderTypeDefault { get; set; }
    public decimal? DefaultOrderCoin { get; set; }
    public decimal? DefaultOrderUsd { get; set; }
    public decimal? OrderSlippageCoin { get; set; }
    public decimal? OrderSlippageUsd { get; set; }
    public bool? CloseByMarket { get; set; }

    // OrderBook
    public decimal? AmountBarFilledAt { get; set; }
    public decimal? LargeAmount { get; set; }
    public decimal? LargeAmount2 { get; set; }
    public decimal? AmountBarFilter { get; set; }
    public decimal? AmountBarFilledAtUsd { get; set; }
    public decimal? LargeAmountUsd { get; set; }
    public decimal? LargeAmountUsd2 { get; set; }
    public decimal? AmountBarFilterUsd { get; set; }
    public bool? NotificationLargeAmountDetected { get; set; }
    public bool? NotificationLargeAmount2Detected { get; set; }
    /// <summary>Large volume levels 3 and 4 (coins, USD, their alerts): the same rows as LargeAmount / LargeAmount2.</summary>
    public decimal? LargeAmount3 { get; set; }
    public decimal? LargeAmount4 { get; set; }
    public decimal? LargeAmountUsd3 { get; set; }
    public decimal? LargeAmountUsd4 { get; set; }
    public bool? NotificationLargeAmount3Detected { get; set; }
    public bool? NotificationLargeAmount4Detected { get; set; }
    /// <summary>Show the expected PnL in $ under the stop-loss and take-profit labels.</summary>
    public bool? ShowSlTpPnl { get; set; }
    /// <summary>TradePrice | BestBidAsk — what triggers this instrument's signal levels. A row never changed reports TradePrice; any other value -> 400.</summary>
    public string? SignalLevelTriggerSource { get; set; }
    public bool? UseLargeAmountDetectionArea { get; set; }
    public decimal? LargeAmountDetectionMinValue { get; set; }
    public decimal? LargeAmountDetectionMaxValue { get; set; }
    public string? ShowRuler { get; set; }
    public string? ZoomType { get; set; }
    /// <summary>Linear | Logarithmic (rungs 1, 2, 3 … 9, 10, 20 …) | Logarithmic125 (rungs 1, 2, 5, 10, 20, 50 …) — how one wheel notch moves the compression. A row saved without the field reads Logarithmic.</summary>
    public string? ZoomStepMode { get; set; }
    public bool? AutoZoom { get; set; }
    public decimal? ZoomPercent { get; set; }
    public decimal? RowHeight { get; set; }
    public decimal? SlimLevelsFactor { get; set; }
    public decimal? BasicLevelsFactor { get; set; }
    public bool? NotificationSignalLevelTriggered { get; set; }
    /// <summary>Legacy: true when AutoCenterThreshold &gt; 0; false sets it to 0, true while it is 0 sets the default.</summary>
    public bool? Autoscroll { get; set; }
    /// <summary>Auto-centering threshold, whole 0..10 (0 = off; N = re-centre beyond (10 - N)/10 of the half window height).</summary>
    public int? AutoCenterThreshold { get; set; }
    public bool? FullDepth { get; set; }

    // Ticks
    public decimal? TicksLargeAmount { get; set; }
    public decimal? TicksLargeAmountUsd { get; set; }
    public string? SizeType { get; set; }
    public bool? NotificationTradeHasBeenMadeTicks { get; set; }
    /// <summary>Legacy bool of ExecutedOrdersDisplayMode: reads true for AllTrades and RemainingTrades; writing false sets Disabled; writing true keeps AllTrades / RemainingTrades and turns only Disabled into AllTrades.</summary>
    public bool? ShowExecutedOrders { get; set; }
    /// <summary>Tape mode: "Standard" | "Smooth" | "Animated" (the standard tape that glides smoothly to its new place on each new trade).</summary>
    public string? TicksDisplayMode { get; set; }
    /// <summary>The tape row «Show executed orders»: "Disabled", "AllTrades" (default) or "RemainingTrades" (only the entries still open; the next to close highlighted). A write also takes "off" / "all" / "remaining". Wins over ShowExecutedOrders when both are sent.</summary>
    public string? ExecutedOrdersDisplayMode { get; set; }

    // Clusters
    public bool? ShowClusters { get; set; }
    public string? ClusterTimeFrame { get; set; }

    // General
    public bool? SoundNotification { get; set; }

    // Iceberg orders (MC-1259)
    public bool? FindIcebergOrders { get; set; }
    /// <summary>Visible size to watch, base asset, &gt;= 0.</summary>
    public decimal? IcebergVisibleAmount { get; set; }
    /// <summary>Visible size to watch, USD, &gt;= 0.</summary>
    public decimal? IcebergVisibleAmountUsd { get; set; }
    /// <summary>Amount factor, &gt;= 0.01.</summary>
    public decimal? IcebergAmountFactor { get; set; }
    public bool? NotificationIcebergDetected { get; set; }

    // Widths in pixels (MC-1259): 0 = not set (the book's own width); a negative width -> 400
    public int? LimitOrdersZoneWidth { get; set; }
    public int? RightMarginWidth { get; set; }
    public int? TicksPanelWidth { get; set; }
    public int? ClustersPanelWidth { get; set; }
    public int? ClusterColumnWidth { get; set; }

    // Digit grouping (MC-1259)
    public bool? GroupLadderDigits { get; set; }
    public bool? GroupTicksDigits { get; set; }
    public bool? GroupClusterDigits { get; set; }

    // App-wide before MC-1278. Read as null when the book has no value of its own: it follows its connection, then the
    // app-wide value.
    /// <summary>Left | Right - the side the volume bars grow from.</summary>
    public string? AmountBarFillEdge { get; set; }
    /// <summary>Left | Right - the side the cluster bars grow from.</summary>
    public string? ClusterBarFillEdge { get; set; }
    /// <summary>Left | Right - the side the volume numbers stand at.</summary>
    public string? AmountTextEdge { get; set; }
    /// <summary>Left | Right - the side the volume numbers of the clusters stand at.</summary>
    public string? ClusterTextEdge { get; set; }
    public bool? ShowClusterChangePercent { get; set; }
    public bool? SaveClusterDataLocally { get; set; }
    /// <summary>Adaptive | Zero | One | Two.</summary>
    public string? PriceChangePercentDecimals { get; set; }
    /// <summary>Top | Bottom.</summary>
    public string? OpenPositionPanelPosition { get; set; }
}

public class OrderBookSettingsResponse
{
    public long ConnectionId { get; set; }
    public string Ticker { get; set; } = "";
    public OrderBookSettingsDto Settings { get; set; } = new();
}

// ============ Appearance (Settings -> Display) ============

public class AppearanceTheme
{
    public long Id { get; set; }
    public string Name { get; set; } = "";

    /// <summary>Built-in themes are read-only: copy one and change the copy.</summary>
    public bool IsBuiltIn { get; set; }
    public bool IsActive { get; set; }
}

public class AppearanceGeneral
{
    public string Language { get; set; } = "";
    public string Font { get; set; } = "";
    public double OrderBookFontSize { get; set; }
    public bool HighlightPricesOnBaseLevelsFactor { get; set; }
    public int ActionBarWidth { get; set; }
    public int ClusterColumnWidth { get; set; }
    public string LimitOrderButtonPosition { get; set; } = "";
    public int ErrorDisplayDuration { get; set; }
    public string DesignType { get; set; } = "";
    public string OrderSizeChipPosition { get; set; } = "";
    public string SlTpChipPosition { get; set; } = "";
    public string PriceMarkerPosition { get; set; } = "";
    public string ClusterColorBlendMode { get; set; } = "";
    /// <summary>«Отключить новогоднюю анимацию» (default false): true removes the snow, the snow button, the splash snow and the splash sound.</summary>
    public bool NewYearAnimationOff { get; set; }
    /// <summary>«Звук заставки»: "ChristmasWhoosh" (default), "Chimes", "HoHoHo", "SantaClaus", "NewYearSong", "SellingBananas", "HardYear", "KarginShnorhavor", "XoziBud", "BozheMoy", "EsKuzem", "None" or "Custom" (the user's own file, uploaded on the Display page). Heard at the next launch.</summary>
    public string SplashSound { get; set; } = "";
    /// <summary>«Скрывать иконки бирж в стаканах и графиках» (default false).</summary>
    public bool HideExchangeIcons { get; set; }
}

/// <summary>Every field is optional: null = not sent = unchanged.</summary>
public class AppearanceGeneralUpdate
{
    /// <summary>ru, en, zh-Hans, hy-AM or uk-UA.</summary>
    [JsonProperty("language", NullValueHandling = NullValueHandling.Ignore)]
    public string? Language { get; set; }

    /// <summary>One of GET /api/appearance/font-families.</summary>
    [JsonProperty("font", NullValueHandling = NullValueHandling.Ignore)]
    public string? Font { get; set; }

    /// <summary>8-20, whole.</summary>
    [JsonProperty("orderBookFontSize", NullValueHandling = NullValueHandling.Ignore)]
    public double? OrderBookFontSize { get; set; }

    [JsonProperty("highlightPricesOnBaseLevelsFactor", NullValueHandling = NullValueHandling.Ignore)]
    public bool? HighlightPricesOnBaseLevelsFactor { get; set; }

    /// <summary>0-40.</summary>
    [JsonProperty("actionBarWidth", NullValueHandling = NullValueHandling.Ignore)]
    public int? ActionBarWidth { get; set; }

    /// <summary>0-200; a change sets the cluster width of every order book.</summary>
    [JsonProperty("clusterColumnWidth", NullValueHandling = NullValueHandling.Ignore)]
    public int? ClusterColumnWidth { get; set; }

    /// <summary>Left or Right.</summary>
    [JsonProperty("limitOrderButtonPosition", NullValueHandling = NullValueHandling.Ignore)]
    public string? LimitOrderButtonPosition { get; set; }

    /// <summary>1-7 seconds.</summary>
    [JsonProperty("errorDisplayDuration", NullValueHandling = NullValueHandling.Ignore)]
    public int? ErrorDisplayDuration { get; set; }

    /// <summary>Standard or Simplified.</summary>
    [JsonProperty("designType", NullValueHandling = NullValueHandling.Ignore)]
    public string? DesignType { get; set; }

    /// <summary>Left or Right: the order-size chips («Объём заявок»).</summary>
    [JsonProperty("orderSizeChipPosition", NullValueHandling = NullValueHandling.Ignore)]
    public string? OrderSizeChipPosition { get; set; }

    /// <summary>Left or Right: the SL / TP labels.</summary>
    [JsonProperty("slTpChipPosition", NullValueHandling = NullValueHandling.Ignore)]
    public string? SlTpChipPosition { get; set; }

    /// <summary>Left or Right: the MP / IP / LP price markers.</summary>
    [JsonProperty("priceMarkerPosition", NullValueHandling = NullValueHandling.Ignore)]
    public string? PriceMarkerPosition { get; set; }

    /// <summary>Classic or Soft: cluster colour blending.</summary>
    [JsonProperty("clusterColorBlendMode", NullValueHandling = NullValueHandling.Ignore)]
    public string? ClusterColorBlendMode { get; set; }

    /// <summary>true removes the snow and the snow button at once, and the splash snow and the splash sound from the next launch.</summary>
    [JsonProperty("newYearAnimationOff", NullValueHandling = NullValueHandling.Ignore)]
    public bool? NewYearAnimationOff { get; set; }

    /// <summary>The splash sound (the names of AppearanceGeneral.SplashSound); "Custom" without an uploaded file is a 400. Silent while NewYearAnimationOff is true.</summary>
    [JsonProperty("splashSound", NullValueHandling = NullValueHandling.Ignore)]
    public string? SplashSound { get; set; }

    /// <summary>true removes the exchange icon from every order-book and chart header at once; false brings it back.</summary>
    [JsonProperty("hideExchangeIcons", NullValueHandling = NullValueHandling.Ignore)]
    public bool? HideExchangeIcons { get; set; }
}

public class AppearanceState
{
    public long ActiveThemeId { get; set; }
    public List<AppearanceTheme> Themes { get; set; } = new();
    public AppearanceGeneral General { get; set; } = new();
}

public class FontFamiliesResponse
{
    public int Count { get; set; }
    public List<string> Fonts { get; set; } = new();
}

public class CreateThemeRequest
{
    /// <summary>null = «&lt;source&gt; (N)».</summary>
    [JsonProperty("name", NullValueHandling = NullValueHandling.Ignore)]
    public string? Name { get; set; }

    /// <summary>Theme to copy; null = the active theme.</summary>
    [JsonProperty("copyFromThemeId", NullValueHandling = NullValueHandling.Ignore)]
    public long? CopyFromThemeId { get; set; }
}

public class DeleteThemeResponse
{
    public bool Deleted { get; set; }
    public long ThemeId { get; set; }
}

public class AppearanceColor
{
    public string Key { get; set; } = "";

    /// <summary>application, timeAndSales, chart or infoPanel.</summary>
    public string Section { get; set; } = "";
    public string Label { get; set; } = "";

    /// <summary>#AARRGGBB, or Light / Dark for a choice row.</summary>
    public string? Value { get; set; }

    /// <summary>Allowed values of a choice row; null for a colour row.</summary>
    public List<string>? Options { get; set; }
}

public class ThemeColorsResponse
{
    public long ThemeId { get; set; }
    public List<AppearanceColor> Colors { get; set; } = new();
}

public class AppearanceTextStyle
{
    public string Element { get; set; } = "";

    /// <summary>orderBook, tapeClusters, windows or charts.</summary>
    public string Group { get; set; } = "";
    public string Label { get; set; } = "";
    public double? Size { get; set; }
    public bool? Bold { get; set; }
    public bool? Italic { get; set; }
    public string? Color { get; set; }

    /// <summary>false for the two chip-background rows: colour only.</summary>
    public bool HasStyle { get; set; }
}

/// <summary>Every field is optional: null = not sent = unchanged.</summary>
public class AppearanceTextStyleUpdate
{
    [JsonProperty("size", NullValueHandling = NullValueHandling.Ignore)]
    public double? Size { get; set; }

    [JsonProperty("bold", NullValueHandling = NullValueHandling.Ignore)]
    public bool? Bold { get; set; }

    [JsonProperty("italic", NullValueHandling = NullValueHandling.Ignore)]
    public bool? Italic { get; set; }

    [JsonProperty("color", NullValueHandling = NullValueHandling.Ignore)]
    public string? Color { get; set; }
}

public class ThemeTextStylesResponse
{
    public long ThemeId { get; set; }
    public List<AppearanceTextStyle> TextStyles { get; set; } = new();
}

// ============ Chart settings (Settings -> Chart) ============

/// <summary>The rows of Settings -> Chart (terminal-wide: one value for every chart, SciChart and TradingView),
/// plus <see cref="Allowed"/> and, after an update, <see cref="Changed"/>.</summary>
public class ChartSettings
{
    /// <summary>None, Histogram or Chart: the open-interest pane («Отображение открытого интереса»). The pane appears
    /// only on markets with open interest.</summary>
    public string OpenInterestDisplayMode { get; set; } = "";

    /// <summary>Timeframe a new chart opens on (S1 ... D1).</summary>
    public string DefaultTimeFrame { get; set; } = "";

    /// <summary>Timeframes offered in a chart's timeframe list.</summary>
    public List<string> TimeFrames { get; set; } = new();

    /// <summary>Volume pane.</summary>
    public bool ShowVolume { get; set; }

    /// <summary>Volume pane height: 15 (small), 25 (medium) or 30 (large).</summary>
    public double VolumeHeight { get; set; }

    /// <summary>«Отображение объёмов»: None (no volume pane, the same as <see cref="ShowVolume"/> = false), Histogram (default),
    /// BuySell (buys up and sells down from zero) or HistogramAndBuySell (both as two panes).</summary>
    public string VolumeDisplayMode { get; set; } = "";

    /// <summary>«Объёмы в»: Currency (money, default) or Lots (the instrument's own size: MOEX lots, coins or contracts on crypto).</summary>
    public string VolumeUnit { get; set; } = "";

    /// <summary>Time left until the candle closes.</summary>
    public bool ShowTimeFrameCountdown { get; set; }

    /// <summary>Candle parameters (open, high, low, close) on hover.</summary>
    public bool ShowCandleParameters { get; set; }
    public bool ShowUserLevels { get; set; }
    public bool ShowSignalLevels { get; set; }

    /// <summary>Own trades on every chart.</summary>
    public bool ShowTradesOnAllCharts { get; set; }

    /// <summary>Own orders on every chart.</summary>
    public bool ShowOrdersOnAllCharts { get; set; }

    /// <summary>Percent from the current price at the crosshair.</summary>
    public bool ShowPercentFromCurrentPrice { get; set; }

    /// <summary>«Включить кластерные графики»: zoomed-in candles show the volume per price row (default false).</summary>
    public bool ClusterChartsEnabled { get; set; }

    /// <summary>Drawing magnet.</summary>
    public bool MagnetEnabled { get; set; }

    /// <summary>Weak, Medium or Strong.</summary>
    public string MagnetMode { get; set; } = "";

    /// <summary>SeparateWindow or Docked: where a chart opened from an order book goes.</summary>
    public string OpenChartFromOrderBook { get; set; } = "";

    /// <summary>Off or On: moving and cancelling orders and setting SL / TP by dragging on the chart.</summary>
    public string ChartOrderManagement { get; set; } = "";

    /// <summary>Whether each chart order action asks first.</summary>
    public bool ConfirmChartOrderActions { get; set; }

    /// <summary>Automatic levels: fractal width, 1-10.</summary>
    public int AutoLevelFractalWidth { get; set; }

    /// <summary>Automatic levels: candles scanned, 100-5000.</summary>
    public int AutoLevelHistoryDepth { get; set; }

    /// <summary>Automatic levels: levels drawn per side, 1-100.</summary>
    public int AutoLevelRenderedCap { get; set; }

    /// <summary>Hide the price scale on charts narrower than <see cref="NarrowChartPriceScaleMaxWidthPx"/> (MC-1259).</summary>
    public bool HidePriceScaleOnNarrowCharts { get; set; }

    /// <summary>The width below which the price scale is hidden, 50-2000 px (default 184).</summary>
    public int NarrowChartPriceScaleMaxWidthPx { get; set; }

    /// <summary>UpdateChartSettingsAsync only: the fields this request changed (a field sent with its current value is
    /// not one of them); null on a read.</summary>
    public List<string>? Changed { get; set; }

    /// <summary>The names and limits each choice row takes.</summary>
    public ChartSettingsAllowed Allowed { get; set; } = new();
}

public class ChartSettingsRange
{
    public int Min { get; set; }
    public int Max { get; set; }
}

public class ChartSettingsAllowed
{
    public List<string> OpenInterestDisplayMode { get; set; } = new();
    public List<string> TimeFrames { get; set; } = new();
    public List<double> VolumeHeight { get; set; } = new();
    public List<string> VolumeDisplayMode { get; set; } = new();
    public List<string> VolumeUnit { get; set; } = new();
    public List<string> MagnetMode { get; set; } = new();
    public List<string> OpenChartFromOrderBook { get; set; } = new();
    public List<string> ChartOrderManagement { get; set; } = new();
    public ChartSettingsRange AutoLevelFractalWidth { get; set; } = new();
    public ChartSettingsRange AutoLevelHistoryDepth { get; set; } = new();
    public ChartSettingsRange AutoLevelRenderedCap { get; set; } = new();
    public ChartSettingsRange NarrowChartPriceScaleMaxWidthPx { get; set; } = new();
}

/// <summary>The chart settings of one instrument (MC-1278).</summary>
public class InstrumentChartSettingsResponse
{
    [JsonProperty("connectionId")]
    public long ConnectionId { get; set; }

    [JsonProperty("ticker")]
    public string Ticker { get; set; } = "";

    /// <summary>Every key (ShowHeaderTicker, TimeFrame, VolumeBarWidthPercent, RayColor ...) as in effect: the
    /// instrument's own value, then its connection's, then the app-wide one. null = not set.</summary>
    [JsonProperty("values")]
    public Dictionary<string, object?> Values { get; set; } = new();
}

/// <summary>Every field is optional: null = not sent = unchanged.</summary>
public class ChartSettingsUpdate
{
    /// <summary>None, Histogram or Chart.</summary>
    [JsonProperty("openInterestDisplayMode", NullValueHandling = NullValueHandling.Ignore)]
    public string? OpenInterestDisplayMode { get; set; }

    /// <summary>S1 ... D1.</summary>
    [JsonProperty("defaultTimeFrame", NullValueHandling = NullValueHandling.Ignore)]
    public string? DefaultTimeFrame { get; set; }

    /// <summary>Replaces the whole list; needs at least one timeframe.</summary>
    [JsonProperty("timeFrames", NullValueHandling = NullValueHandling.Ignore)]
    public List<string>? TimeFrames { get; set; }

    [JsonProperty("showVolume", NullValueHandling = NullValueHandling.Ignore)]
    public bool? ShowVolume { get; set; }

    /// <summary>15, 25 or 30.</summary>
    [JsonProperty("volumeHeight", NullValueHandling = NullValueHandling.Ignore)]
    public double? VolumeHeight { get; set; }

    /// <summary>None, Histogram, BuySell or HistogramAndBuySell. None is the same as <see cref="ShowVolume"/> = false.</summary>
    [JsonProperty("volumeDisplayMode", NullValueHandling = NullValueHandling.Ignore)]
    public string? VolumeDisplayMode { get; set; }

    /// <summary>Currency or Lots.</summary>
    [JsonProperty("volumeUnit", NullValueHandling = NullValueHandling.Ignore)]
    public string? VolumeUnit { get; set; }

    [JsonProperty("showTimeFrameCountdown", NullValueHandling = NullValueHandling.Ignore)]
    public bool? ShowTimeFrameCountdown { get; set; }

    [JsonProperty("showCandleParameters", NullValueHandling = NullValueHandling.Ignore)]
    public bool? ShowCandleParameters { get; set; }

    [JsonProperty("showUserLevels", NullValueHandling = NullValueHandling.Ignore)]
    public bool? ShowUserLevels { get; set; }

    [JsonProperty("showSignalLevels", NullValueHandling = NullValueHandling.Ignore)]
    public bool? ShowSignalLevels { get; set; }

    [JsonProperty("showTradesOnAllCharts", NullValueHandling = NullValueHandling.Ignore)]
    public bool? ShowTradesOnAllCharts { get; set; }

    [JsonProperty("showOrdersOnAllCharts", NullValueHandling = NullValueHandling.Ignore)]
    public bool? ShowOrdersOnAllCharts { get; set; }

    [JsonProperty("showPercentFromCurrentPrice", NullValueHandling = NullValueHandling.Ignore)]
    public bool? ShowPercentFromCurrentPrice { get; set; }

    [JsonProperty("clusterChartsEnabled", NullValueHandling = NullValueHandling.Ignore)]
    public bool? ClusterChartsEnabled { get; set; }

    [JsonProperty("magnetEnabled", NullValueHandling = NullValueHandling.Ignore)]
    public bool? MagnetEnabled { get; set; }

    /// <summary>Weak, Medium or Strong.</summary>
    [JsonProperty("magnetMode", NullValueHandling = NullValueHandling.Ignore)]
    public string? MagnetMode { get; set; }

    /// <summary>SeparateWindow or Docked.</summary>
    [JsonProperty("openChartFromOrderBook", NullValueHandling = NullValueHandling.Ignore)]
    public string? OpenChartFromOrderBook { get; set; }

    /// <summary>Off or On.</summary>
    [JsonProperty("chartOrderManagement", NullValueHandling = NullValueHandling.Ignore)]
    public string? ChartOrderManagement { get; set; }

    [JsonProperty("confirmChartOrderActions", NullValueHandling = NullValueHandling.Ignore)]
    public bool? ConfirmChartOrderActions { get; set; }

    /// <summary>1-10.</summary>
    [JsonProperty("autoLevelFractalWidth", NullValueHandling = NullValueHandling.Ignore)]
    public int? AutoLevelFractalWidth { get; set; }

    /// <summary>100-5000.</summary>
    [JsonProperty("autoLevelHistoryDepth", NullValueHandling = NullValueHandling.Ignore)]
    public int? AutoLevelHistoryDepth { get; set; }

    /// <summary>1-100.</summary>
    [JsonProperty("autoLevelRenderedCap", NullValueHandling = NullValueHandling.Ignore)]
    public int? AutoLevelRenderedCap { get; set; }

    [JsonProperty("hidePriceScaleOnNarrowCharts", NullValueHandling = NullValueHandling.Ignore)]
    public bool? HidePriceScaleOnNarrowCharts { get; set; }

    /// <summary>50-2000.</summary>
    [JsonProperty("narrowChartPriceScaleMaxWidthPx", NullValueHandling = NullValueHandling.Ignore)]
    public int? NarrowChartPriceScaleMaxWidthPx { get; set; }
}

// ============ Signal Level Socket Models ============

public class SignalLevelsSnapshotData
{
    public List<SignalLevelDto> SignalLevels { get; set; } = new();
}

public class SignalLevelPlacedData
{
    public long Id { get; set; }
    public long ConnectionId { get; set; }
    public string Ticker { get; set; } = "";
    public decimal Price { get; set; }
    public bool IsTriggered { get; set; }
    public DateTimeOffset? TriggerTime { get; set; }
    public string TriggerRule { get; set; } = "";
}

public class SignalLevelTriggeredData
{
    public long Id { get; set; }
    public DateTimeOffset TriggerTime { get; set; }
}

public class SignalLevelRemovedData
{
    public long Id { get; set; }
}

/// <summary>A user (plain) level as sent on the user_level_* WebSocket family.</summary>
public class UserLevelDto
{
    public long Id { get; set; }
    public long ConnectionId { get; set; }
    public string Ticker { get; set; } = "";
    public decimal Price { get; set; }
    public string? Name { get; set; }
    public DateTimeOffset? Date { get; set; }
    public string? Note { get; set; }
    public double? LineThickness { get; set; }
    public string? LineStyle { get; set; }
    public string? LineColor { get; set; }
    public double? TextSize { get; set; }
    public string? TextColor { get; set; }
    public string? TextAlignment { get; set; }
    public string? TextStyle { get; set; }
}

/// <summary>Sent after every user_level_subscribe (empty list when nothing matches the optional filter).</summary>
public class UserLevelsSnapshotData
{
    public List<UserLevelDto> UserLevels { get; set; } = new();
}

public class UserLevelRemovedData
{
    public List<long> Ids { get; set; } = new();
}

// ============ MetaBroker Analytics Models ============
// Density map / large trades / liquidations — app-wide feeds relayed from the MetaBroker
// backend (the same data the terminal's analytics windows show). Enum-like fields are
// strings on the wire; the server accepts names ("binance", "futures") or wire numbers.

public class AnalyticsExchangeMarket
{
    /// <summary>binance, gate, bybit, kucoin, bitget, mexc, okx, bingx, htx, bitmart, lbank,
    /// hyperliquid, upbit, asterdex, lighter, xt, edgex, bitunix, ourbit, whitebit, blofin,
    /// weex, polymarket.</summary>
    public string Exchange { get; set; } = "";
    /// <summary>"spot" | "futures".</summary>
    public string Market { get; set; } = "futures";
}

/// <summary>One exchange market of a large trades subscription — the pair plus its manual/auto BDS choice.
/// The density map has no manual BDS (MetaBroker MB-702): a bdsMode "manual" or a bdsValue sent to
/// density_map_subscribe is refused with an error frame naming the field (MET-1828).</summary>
public class LargeTradesExchangeMarket : AnalyticsExchangeMarket
{
    /// <summary>"manual" | "auto" — 'auto' derives the base density size from the live order
    /// book. Default manual when omitted.</summary>
    public string? BdsMode { get; set; }
    /// <summary>Base density size in USD (manual mode, and the auto fallback). Default 1 000 000.</summary>
    public decimal? BdsValue { get; set; }
}

public class DensityMapSubscribeOptions
{
    /// <summary>Required, non-empty — an empty list is rejected.</summary>
    public List<AnalyticsExchangeMarket> ExchangeMarkets { get; set; } = new();
    /// <summary>Size-class coefficients over the effective BDS. Defaults: 3 / 2 / 1.</summary>
    public decimal? LargeCoefficient { get; set; }
    public decimal? MediumCoefficient { get; set; }
    public decimal? SmallCoefficient { get; set; }
    /// <summary>Minimum wall age per size class, minutes. Defaults: 5 / 5 / 5.</summary>
    public int? LargeLifetimeMinutes { get; set; }
    public int? MediumLifetimeMinutes { get; set; }
    public int? SmallLifetimeMinutes { get; set; }
    /// <summary>"USDT" | "USDC" | "OTHER". Default: ["USDT"].</summary>
    public List<string>? IncludedQuoteAssets { get; set; }
    /// <summary>The window's «asset classes» filter: any of "crypto" | "stablecoins" | "commodities" | "stocks" |
    /// "indices". null, empty or all five = no filter; an unknown name is refused with an error frame naming the field.</summary>
    public List<string>? AssetClasses { get; set; }
}

public class LargeTradesSubscribeOptions
{
    /// <summary>Required, non-empty — an empty list is rejected.</summary>
    public List<LargeTradesExchangeMarket> ExchangeMarkets { get; set; } = new();
    /// <summary>Tape-merge window, 0–60000 ms; 0 = every raw print individually. Default 500.</summary>
    public int? AggregationMs { get; set; }
    /// <summary>Optional USD floor below which prints are not emitted — applied by the terminal on top of the BDS
    /// threshold (MET-1832).</summary>
    public decimal? MinAmountUsd { get; set; }
    /// <summary>Size-class coefficients over the effective BDS. Defaults: 3 / 2 / 1.</summary>
    public decimal? LargeCoefficient { get; set; }
    public decimal? MediumCoefficient { get; set; }
    public decimal? SmallCoefficient { get; set; }
    /// <summary>"USDT" | "USDC" | "OTHER". Default: ["USDT", "USDC", "OTHER"].</summary>
    public List<string>? IncludedQuoteAssets { get; set; }
    /// <summary>The window's «asset classes» filter: any of "crypto" | "stablecoins" | "commodities" | "stocks" |
    /// "indices". null, empty or all five = no filter; an unknown name is refused with an error frame naming the field.</summary>
    public List<string>? AssetClasses { get; set; }
}

public class LiquidationsSubscribeOptions
{
    /// <summary>Required, non-empty. Valid names: binance, bybit, okx, bitget, gate, htx, aster, lighter.</summary>
    public List<string> Exchanges { get; set; } = new();
    /// <summary>Minimum USD size of a single liquidation. Default 0.</summary>
    public decimal? MinNotionalUsd { get; set; }
    /// <summary>Minimum notional / 24h turnover × 10000; rows with unknown turnover are dropped when set. Default off.</summary>
    public decimal? MinImpactBps { get; set; }
    /// <summary>"all" | "crypto" | "tradfi". Default all. The class is the one the terminal's Liquidations window
    /// shows for the coin (MET-1829); a live row of a coin first seen in the session waits up to 2 s for it.</summary>
    public string? AssetClass { get; set; }
    /// <summary>Side of the LIQUIDATED position: "all" | "long" | "short". Default all.</summary>
    public string? Side { get; set; }
    /// <summary>Case-insensitive prefix on the resolved coin ("BTC", not "BTCUSDT"). Default "".</summary>
    public string? Coin { get; set; }
    /// <summary>"m5" | "m15" | "h1" | "h4" | "h24" — affects totals / top tokens only. Default h1.</summary>
    public string? Window { get; set; }
    /// <summary>Snapshot row count, 0–500. Default 200.</summary>
    public int? Backfill { get; set; }
}

/// <summary>One density wall notification — each wall is reported exactly once, on first sight of its id.</summary>
public class DensityMapNotificationDto
{
    public Guid Id { get; set; }
    public string Exchange { get; set; } = "";
    public string ExchangeLogo { get; set; } = "";
    /// <summary>"spot" | "futures".</summary>
    public string Market { get; set; } = "";
    public string Ticker { get; set; } = "";
    /// <summary>"ask" (sell wall) | "bid" (buy wall).</summary>
    public string Side { get; set; } = "";
    public decimal Price { get; set; }
    /// <summary>Distance from the current price, ± percent, capped ±10.</summary>
    public decimal DistancePercent { get; set; }
    public decimal SizeUsd { get; set; }
    public DateTimeOffset Time { get; set; }
}

public class DensityMapSnapshotData
{
    public List<DensityMapNotificationDto> Notifications { get; set; } = new();
}

public class DensityMapUpdateData
{
    public List<DensityMapNotificationDto> Notifications { get; set; } = new();
}

/// <summary>One aggregated trade print — final and append-only, never updated or removed.</summary>
public class LargeTradeDto
{
    public Guid Id { get; set; }
    public string Exchange { get; set; } = "";
    public string ExchangeLogo { get; set; } = "";
    /// <summary>"spot" | "futures".</summary>
    public string Market { get; set; } = "";
    public string Ticker { get; set; } = "";
    /// <summary>"buy" | "sell".</summary>
    public string Side { get; set; } = "";
    public decimal MinPrice { get; set; }
    public decimal MaxPrice { get; set; }
    public decimal SizeUsd { get; set; }
    public int TradeCount { get; set; }
    /// <summary>"small" | "medium" | "large".</summary>
    public string Category { get; set; } = "";
    public DateTimeOffset Time { get; set; }
}

public class LargeTradesUpdateData
{
    public List<LargeTradeDto> Trades { get; set; } = new();
}

public class LiquidationRowDto
{
    public DateTimeOffset Time { get; set; }
    /// <summary>Lowercase venue name; null for a venue the terminal does not know.</summary>
    public string? Exchange { get; set; }
    /// <summary>Exchange-native instrument (BTCUSDT, BTC-USDT-SWAP, ...).</summary>
    public string Symbol { get; set; } = "";
    /// <summary>Resolved base token (1000BONKUSDT → BONK).</summary>
    public string Coin { get; set; } = "";
    /// <summary>Side of the LIQUIDATED position: "long" = longs got liquidated (price fell).</summary>
    public string Side { get; set; } = "";
    /// <summary>"crypto" | "tradfi" — the class the terminal's Liquidations window shows for the coin (MET-1829).</summary>
    public string AssetClass { get; set; } = "";
    public decimal Price { get; set; }
    public decimal Size { get; set; }
    public decimal NotionalUsd { get; set; }
    /// <summary>NotionalUsd / 24h turnover × 10000; null when turnover is unknown.</summary>
    public decimal? ImpactBps { get; set; }
}

public class LiquidationsTotalsDto
{
    public decimal LongUsd { get; set; }
    public decimal ShortUsd { get; set; }
    public int LongCount { get; set; }
    public int ShortCount { get; set; }
}

public class TopTokenDto
{
    public string Token { get; set; } = "";
    public decimal LongUsd { get; set; }
    public decimal ShortUsd { get; set; }
    public int LongCount { get; set; }
    public int ShortCount { get; set; }
}

public class LiquidationsSnapshotData
{
    public List<LiquidationRowDto> Liquidations { get; set; } = new();
    public LiquidationsTotalsDto? Totals { get; set; }
    public List<TopTokenDto> TopTokens { get; set; } = new();
}

public class LiquidationsUpdateData
{
    public List<LiquidationRowDto> Liquidations { get; set; } = new();
}

public class LiquidationsMetadataData
{
    public LiquidationsTotalsDto? Totals { get; set; }
    public List<TopTokenDto> TopTokens { get; set; } = new();
}

// ---- Aggregated order book (MC-1128) ----

public class OpenAggregatedOrderBookRequest
{
    /// <summary>A workspace or light-workspace tab id from GET /api/ui/state.</summary>
    [JsonProperty("tabId")]
    public long TabId { get; set; }

    /// <summary>With Ticker: the connection the book trades on (the main exchange).</summary>
    [JsonProperty("connectionId", NullValueHandling = NullValueHandling.Ignore)]
    public long? ConnectionId { get; set; }

    /// <summary>With ConnectionId: the coin on that connection.</summary>
    [JsonProperty("ticker", NullValueHandling = NullValueHandling.Ignore)]
    public string? Ticker { get; set; }

    /// <summary>The merged connections in the order the book shows them; needs the coin. null = the default set.</summary>
    [JsonProperty("sourceConnectionIds", NullValueHandling = NullValueHandling.Ignore)]
    public List<long>? SourceConnectionIds { get; set; }
}

public class AggregatedOrderBookSourcesRequest
{
    /// <summary>The merged connections in the order to show them; the main connection is always merged. null = keep.</summary>
    [JsonProperty("sourceConnectionIds", NullValueHandling = NullValueHandling.Ignore)]
    public List<long>? SourceConnectionIds { get; set; }

    /// <summary>The connection to trade on; one of SourceConnectionIds when both are given. null = keep.</summary>
    [JsonProperty("mainConnectionId", NullValueHandling = NullValueHandling.Ignore)]
    public long? MainConnectionId { get; set; }
}

public class AggregatedOrderBookResponse
{
    [JsonProperty("status")] public string Status { get; set; } = "";
    [JsonProperty("externalId")] public Guid ExternalId { get; set; }
    [JsonProperty("id")] public long? Id { get; set; }
    [JsonProperty("kind")] public string Kind { get; set; } = "";
    [JsonProperty("tabId")] public long? TabId { get; set; }
    [JsonProperty("connectionId")] public long? ConnectionId { get; set; }
    [JsonProperty("ticker")] public string? Ticker { get; set; }
    [JsonProperty("sourceConnectionIds")] public List<long> SourceConnectionIds { get; set; } = new();

    /// <summary>Set when the book was added but a later step did not land in time.</summary>
    [JsonProperty("warning")] public string? Warning { get; set; }
}

// ============ Density eat tasks (MC-1261) ============

/// <summary>
/// One row of the «Density tasks» window: a task that places an order by itself (REAL MONEY) when the density at
/// DensityPrice is eaten by ThresholdPercent (or pulled, with FireWhenPulled). Enum values travel as names.
/// </summary>
public class DensityTaskInfo
{
    [JsonProperty("id")] public long Id { get; set; }
    [JsonProperty("connectionId")] public long ConnectionId { get; set; }
    [JsonProperty("ticker")] public string Ticker { get; set; } = "";

    /// <summary>Buy = a bid density, Sell = an ask density.</summary>
    [JsonProperty("densitySide")] public string DensitySide { get; set; } = "";
    [JsonProperty("priceFrom")] public decimal PriceFrom { get; set; }
    [JsonProperty("priceTo")] public decimal PriceTo { get; set; }
    [JsonProperty("densityPrice")] public decimal DensityPrice { get; set; }
    [JsonProperty("thresholdPercent")] public int ThresholdPercent { get; set; }
    [JsonProperty("fireWhenPulled")] public bool FireWhenPulled { get; set; }

    /// <summary>Enter | Close | Reverse.</summary>
    [JsonProperty("action")] public string Action { get; set; } = "";

    /// <summary>None | Buy | Sell.</summary>
    [JsonProperty("direction")] public string Direction { get; set; } = "";
    [JsonProperty("sizeUsdt")] public decimal SizeUsdt { get; set; }

    /// <summary>null = no limit.</summary>
    [JsonProperty("maxSlippagePercent")] public decimal? MaxSlippagePercent { get; set; }
    [JsonProperty("baselineUsd")] public decimal BaselineUsd { get; set; }
    [JsonProperty("eatenPercent")] public int EatenPercent { get; set; }

    /// <summary>Waiting | Paused | Fired | Cancelled | Failed.</summary>
    [JsonProperty("status")] public string Status { get; set; } = "";

    /// <summary>None | Manual | Restart | FeedInterrupted | Pulled | LevelGone | OrderRejected | NoPosition.</summary>
    [JsonProperty("reason")] public string Reason { get; set; } = "";
    [JsonProperty("failureText")] public string? FailureText { get; set; }
    [JsonProperty("createDate")] public DateTimeOffset CreateDate { get; set; }
}

/// <summary>GET /api/density-tasks, and the data of density_tasks_snapshot / density_tasks_update (the whole list).</summary>
public class DensityTasksResponse
{
    [JsonProperty("count")] public int Count { get; set; }
    [JsonProperty("tasks")] public List<DensityTaskInfo> Tasks { get; set; } = new();
}

/// <summary>POST /api/connections/{connectionId}/density-tasks. Unknown body fields -> 400.</summary>
public class CreateDensityTaskRequest
{
    [JsonProperty("ticker")] public string Ticker { get; set; } = "";

    /// <summary>&gt; 0; the price level must have live volume on its side now.</summary>
    [JsonProperty("densityPrice")] public decimal DensityPrice { get; set; }

    /// <summary>Buy = bid density, Sell = ask density; null = from the best prices.</summary>
    [JsonProperty("densitySide", NullValueHandling = NullValueHandling.Ignore)]
    public string? DensitySide { get; set; }

    /// <summary>The row; null = the density price only.</summary>
    [JsonProperty("priceFrom", NullValueHandling = NullValueHandling.Ignore)]
    public decimal? PriceFrom { get; set; }

    [JsonProperty("priceTo", NullValueHandling = NullValueHandling.Ignore)]
    public decimal? PriceTo { get; set; }

    /// <summary>1..100, null = 70.</summary>
    [JsonProperty("thresholdPercent", NullValueHandling = NullValueHandling.Ignore)]
    public int? ThresholdPercent { get; set; }

    /// <summary>Enter (null = Enter) | Close | Reverse.</summary>
    [JsonProperty("action", NullValueHandling = NullValueHandling.Ignore)]
    public string? Action { get; set; }

    /// <summary>Buy | Sell; Enter only.</summary>
    [JsonProperty("direction", NullValueHandling = NullValueHandling.Ignore)]
    public string? Direction { get; set; }

    /// <summary>Enter only, &gt; 0.</summary>
    [JsonProperty("sizeUsdt", NullValueHandling = NullValueHandling.Ignore)]
    public decimal? SizeUsdt { get; set; }

    /// <summary>0..100, null = no limit; not for Close.</summary>
    [JsonProperty("maxSlippagePercent", NullValueHandling = NullValueHandling.Ignore)]
    public decimal? MaxSlippagePercent { get; set; }

    /// <summary>Fire when the density is pulled instead of eaten; null = false.</summary>
    [JsonProperty("fireWhenPulled", NullValueHandling = NullValueHandling.Ignore)]
    public bool? FireWhenPulled { get; set; }
}

public class DensityTaskResponse
{
    [JsonProperty("status")] public string Status { get; set; } = "";

    /// <summary>null after a delete.</summary>
    [JsonProperty("task")] public DensityTaskInfo? Task { get; set; }
}

public class DeleteDensityTasksResponse
{
    [JsonProperty("status")] public string Status { get; set; } = "";
    [JsonProperty("deleted")] public int Deleted { get; set; }
}

/// <summary>A template of the «Density task settings» window; «Default» (Id -1, IsDefault) is virtual and read only.</summary>
public class DensityTaskTemplateInfo
{
    [JsonProperty("id")] public long Id { get; set; }
    [JsonProperty("name")] public string Name { get; set; } = "";
    [JsonProperty("isDefault")] public bool IsDefault { get; set; }
    [JsonProperty("wholeRow")] public bool WholeRow { get; set; }
    [JsonProperty("thresholdPercent")] public int ThresholdPercent { get; set; }

    /// <summary>Enter | Close | Reverse.</summary>
    [JsonProperty("action")] public string Action { get; set; } = "";

    /// <summary>None | Buy | Sell.</summary>
    [JsonProperty("direction")] public string Direction { get; set; } = "";

    /// <summary>WorkingVolume | Fixed.</summary>
    [JsonProperty("sizeMode")] public string SizeMode { get; set; } = "";
    [JsonProperty("sizeUsdt")] public decimal SizeUsdt { get; set; }

    /// <summary>null = no limit.</summary>
    [JsonProperty("maxSlippagePercent")] public decimal? MaxSlippagePercent { get; set; }
    [JsonProperty("fireWhenPulled")] public bool FireWhenPulled { get; set; }

    /// <summary>Read only over the API.</summary>
    [JsonProperty("hotkey")] public string? Hotkey { get; set; }

    /// <summary>Read only over the API.</summary>
    [JsonProperty("hotkeyEnabled")] public bool HotkeyEnabled { get; set; }
}

public class DensityTaskTemplatesResponse
{
    [JsonProperty("count")] public int Count { get; set; }
    [JsonProperty("templates")] public List<DensityTaskTemplateInfo> Templates { get; set; } = new();
}

/// <summary>
/// POST / PUT /api/density-task-templates: Name is required on create; a PUT changes only the non-null fields. The hotkey
/// is read only (no field here; a body naming hotkey / hotkeyEnabled is refused with 400).
/// </summary>
public class DensityTaskTemplateRequest
{
    [JsonProperty("name", NullValueHandling = NullValueHandling.Ignore)]
    public string? Name { get; set; }

    [JsonProperty("wholeRow", NullValueHandling = NullValueHandling.Ignore)]
    public bool? WholeRow { get; set; }

    /// <summary>1..100.</summary>
    [JsonProperty("thresholdPercent", NullValueHandling = NullValueHandling.Ignore)]
    public int? ThresholdPercent { get; set; }

    /// <summary>Enter | Close | Reverse.</summary>
    [JsonProperty("action", NullValueHandling = NullValueHandling.Ignore)]
    public string? Action { get; set; }

    /// <summary>None | Buy | Sell.</summary>
    [JsonProperty("direction", NullValueHandling = NullValueHandling.Ignore)]
    public string? Direction { get; set; }

    /// <summary>WorkingVolume | Fixed (Fixed needs SizeUsdt &gt; 0).</summary>
    [JsonProperty("sizeMode", NullValueHandling = NullValueHandling.Ignore)]
    public string? SizeMode { get; set; }

    [JsonProperty("sizeUsdt", NullValueHandling = NullValueHandling.Ignore)]
    public decimal? SizeUsdt { get; set; }

    /// <summary>0..100.</summary>
    [JsonProperty("maxSlippagePercent", NullValueHandling = NullValueHandling.Ignore)]
    public decimal? MaxSlippagePercent { get; set; }

    /// <summary>true = remove the slippage limit; not together with MaxSlippagePercent.</summary>
    [JsonProperty("clearMaxSlippage", NullValueHandling = NullValueHandling.Ignore)]
    public bool? ClearMaxSlippage { get; set; }

    [JsonProperty("fireWhenPulled", NullValueHandling = NullValueHandling.Ignore)]
    public bool? FireWhenPulled { get; set; }
}

public class DensityTaskTemplateResponse
{
    [JsonProperty("status")] public string Status { get; set; } = "";
    [JsonProperty("template")] public DensityTaskTemplateInfo Template { get; set; } = new();
}

// ============ MC-1264: workspace layouts, tabs, windows, docking, connections, proxies, app settings ============

public class WorkspaceLayoutDto
{
    [JsonProperty("id")] public long Id { get; set; }
    [JsonProperty("name")] public string Name { get; set; } = "";
    [JsonProperty("savedAt")] public DateTime SavedAt { get; set; }
}

public class WorkspaceLayoutsResponse
{
    [JsonProperty("layouts")] public List<WorkspaceLayoutDto> Layouts { get; set; } = new();
}

/// <summary>POST /api/workspace-layouts. Unset fields are not sent.</summary>
public class SaveWorkspaceLayoutRequest
{
    /// <summary>1-100 characters.</summary>
    [JsonProperty("name")] public string Name { get; set; } = "";

    /// <summary>true = replace a layout of the same name (case-insensitive).</summary>
    [JsonProperty("overwrite", NullValueHandling = NullValueHandling.Ignore)] public bool? Overwrite { get; set; }
}

/// <summary>POST /api/ui/windows/{windowId}/tabs. Null name: the menu's name (Tab N).</summary>
public class AddTabRequest
{
    [JsonProperty("name", NullValueHandling = NullValueHandling.Ignore)] public string? Name { get; set; }
}

/// <summary>POST /api/ui/tabs/{tabId}/documents, the tab's «+» menu. Unset fields are not sent.</summary>
public class AddTabContentRequest
{
    /// <summary>orderBook, chart, tradingViewChart or orderBookWithChart.</summary>
    [JsonProperty("kind")] public string Kind { get; set; } = "orderBook";

    /// <summary>orderBookWithChart only: above or below (default below).</summary>
    [JsonProperty("chartPosition", NullValueHandling = NullValueHandling.Ignore)] public string? ChartPosition { get; set; }

    /// <summary>orderBookWithChart only: chart or tradingViewChart (default chart).</summary>
    [JsonProperty("chartType", NullValueHandling = NullValueHandling.Ignore)] public string? ChartType { get; set; }

    /// <summary>orderBookWithChart only: 1 or 2 (default 1).</summary>
    [JsonProperty("orderBooks", NullValueHandling = NullValueHandling.Ignore)] public int? OrderBooks { get; set; }
}

/// <summary>PUT /api/ui/tabs/{tabId}. Give at least one; unset fields are not sent.</summary>
public class UpdateTabRequest
{
    [JsonProperty("name", NullValueHandling = NullValueHandling.Ignore)] public string? Name { get; set; }

    /// <summary>"#RRGGBB", or "" to remove the colour.</summary>
    [JsonProperty("color", NullValueHandling = NullValueHandling.Ignore)] public string? Color { get; set; }

    /// <summary>The 0-based place among the window's tabs.</summary>
    [JsonProperty("position", NullValueHandling = NullValueHandling.Ignore)] public int? Position { get; set; }
}

/// <summary>PUT /api/ui/windows/{windowId}/placement. Give at least one; unset fields are not sent.</summary>
public class UpdateWindowPlacementRequest
{
    /// <summary>Screen pixels within ±20000.</summary>
    [JsonProperty("top", NullValueHandling = NullValueHandling.Ignore)] public double? Top { get; set; }
    [JsonProperty("left", NullValueHandling = NullValueHandling.Ignore)] public double? Left { get; set; }

    /// <summary>100-20000 pixels.</summary>
    [JsonProperty("width", NullValueHandling = NullValueHandling.Ignore)] public double? Width { get; set; }
    [JsonProperty("height", NullValueHandling = NullValueHandling.Ignore)] public double? Height { get; set; }

    /// <summary>normal, minimized or maximized.</summary>
    [JsonProperty("state", NullValueHandling = NullValueHandling.Ignore)] public string? State { get; set; }
    [JsonProperty("pinOnTop", NullValueHandling = NullValueHandling.Ignore)] public bool? PinOnTop { get; set; }
}

/// <summary>POST /api/ui/documents/{externalId}/dock.</summary>
public class DockDocumentRequest
{
    /// <summary>float, dock or move.</summary>
    [JsonProperty("action")] public string Action { get; set; } = "float";

    /// <summary>With action move only: the tab the document goes into.</summary>
    [JsonProperty("tabId", NullValueHandling = NullValueHandling.Ignore)] public long? TabId { get; set; }
}

/// <summary>POST /api/ui/settings-window. Null page: connections.</summary>
public class OpenSettingsWindowRequest
{
    [JsonProperty("page", NullValueHandling = NullValueHandling.Ignore)] public string? Page { get; set; }
}

/// <summary>POST /api/connections/connect-all-read-only.</summary>
public class ConnectAllReadOnlyRequest
{
    [JsonProperty("excludedMarketIds", NullValueHandling = NullValueHandling.Ignore)] public List<long>? ExcludedMarketIds { get; set; }
}

/// <summary>GET /api/connections/{connectionId}/settings: a connection card's non-secret settings.</summary>
public class ConnectionSettingsDto
{
    [JsonProperty("id")] public long Id { get; set; }
    [JsonProperty("name")] public string Name { get; set; } = "";
    [JsonProperty("marketId")] public long MarketId { get; set; }
    [JsonProperty("color")] public string? Color { get; set; }
    [JsonProperty("order")] public int Order { get; set; }
    [JsonProperty("autoConnect")] public bool AutoConnect { get; set; }
    [JsonProperty("depthType")] public string DepthType { get; set; } = "";
    [JsonProperty("proxyId")] public long? ProxyId { get; set; }
    [JsonProperty("proxyName")] public string? ProxyName { get; set; }
    [JsonProperty("useProxyForMarketData")] public bool UseProxyForMarketData { get; set; }
    [JsonProperty("syncOrderBookAndTape")] public bool SyncOrderBookAndTape { get; set; }

    /// <summary>The state as a name, e.g. Disconnected.</summary>
    [JsonProperty("state")] public string State { get; set; } = "";
}

/// <summary>PUT /api/connections/{connectionId}/settings. Give at least one; unset fields are not sent.</summary>
public class UpdateConnectionSettingsRequest
{
    [JsonProperty("name", NullValueHandling = NullValueHandling.Ignore)] public string? Name { get; set; }

    /// <summary>"#RRGGBB", or "" for no colour.</summary>
    [JsonProperty("color", NullValueHandling = NullValueHandling.Ignore)] public string? Color { get; set; }

    /// <summary>The 1-based place in the connection list.</summary>
    [JsonProperty("order", NullValueHandling = NullValueHandling.Ignore)] public int? Order { get; set; }
    [JsonProperty("autoConnect", NullValueHandling = NullValueHandling.Ignore)] public bool? AutoConnect { get; set; }

    /// <summary>A ConnectionDepthType name; Combined is HyperLiquid's only.</summary>
    [JsonProperty("depthType", NullValueHandling = NullValueHandling.Ignore)] public string? DepthType { get; set; }

    /// <summary>A proxy id from GetProxiesAsync; 0 = no proxy.</summary>
    [JsonProperty("proxyId", NullValueHandling = NullValueHandling.Ignore)] public long? ProxyId { get; set; }
    [JsonProperty("useProxyForMarketData", NullValueHandling = NullValueHandling.Ignore)] public bool? UseProxyForMarketData { get; set; }

    /// <summary>Binance USDⓈ-M futures only.</summary>
    [JsonProperty("syncOrderBookAndTape", NullValueHandling = NullValueHandling.Ignore)] public bool? SyncOrderBookAndTape { get; set; }
}

public class ProxyDto
{
    [JsonProperty("id")] public long Id { get; set; }
    [JsonProperty("name")] public string Name { get; set; } = "";

    /// <summary>Null for a built-in proxy.</summary>
    [JsonProperty("ip")] public string? Ip { get; set; }
    [JsonProperty("port")] public string? Port { get; set; }
    [JsonProperty("isDefault")] public bool IsDefault { get; set; }
}

public class ProxiesResponse
{
    [JsonProperty("proxies")] public List<ProxyDto> Proxies { get; set; } = new();
}

/// <summary>POST /api/proxies, PUT /api/proxies/{proxyId}: never a login or a password. Unset fields are not sent.</summary>
public class ProxyRequest
{
    [JsonProperty("name", NullValueHandling = NullValueHandling.Ignore)] public string? Name { get; set; }
    [JsonProperty("ip", NullValueHandling = NullValueHandling.Ignore)] public string? Ip { get; set; }

    /// <summary>1-65535.</summary>
    [JsonProperty("port", NullValueHandling = NullValueHandling.Ignore)] public string? Port { get; set; }
}

/// <summary>PUT /api/settings/background.</summary>
public class BackgroundSettingsRequest
{
    /// <summary>0-100.</summary>
    [JsonProperty("transparency")] public int Transparency { get; set; }
}

/// <summary>PUT /api/settings/title-bar. Give at least one; unset fields are not sent.</summary>
public class TitleBarSettingsRequest
{
    [JsonProperty("windowActivationSync", NullValueHandling = NullValueHandling.Ignore)] public bool? WindowActivationSync { get; set; }

    /// <summary>The clock's UTC offset in hours, -12 to 12.</summary>
    [JsonProperty("displayTimeZone", NullValueHandling = NullValueHandling.Ignore)] public int? DisplayTimeZone { get; set; }
    [JsonProperty("newYearSnow", NullValueHandling = NullValueHandling.Ignore)] public bool? NewYearSnow { get; set; }
}
