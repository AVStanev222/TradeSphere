"use client";
import { useEffect, useRef, useState } from "react";
import {
  CandlestickSeries,
  LineSeries,
  ColorType,
  LineStyle,
  createChart,
  type IChartApi,
  type ISeriesApi,
  type UTCTimestamp,
} from "lightweight-charts";
import { CandlestickChart, ChartNoAxesCombined, RefreshCw } from "lucide-react";
import type { Holding, MarketHistory, MarketQuote } from "@/lib/types";
import { useMarket } from "@/lib/use-market";
import { money } from "@/lib/utils";
import { Empty, ErrorState, Loading } from "./common";
import { Button } from "./ui/button";

function CanvasChart({
  history,
  style,
  holding,
}: {
  history: MarketHistory;
  style: "candles" | "line";
  holding?: Holding;
}) {
  const element = useRef<HTMLDivElement>(null),
    chartRef = useRef<IChartApi | null>(null),
    seriesRef = useRef<ISeriesApi<"Candlestick"> | ISeriesApi<"Line"> | null>(
      null,
    );
  const initialFit = useRef(true);
  useEffect(() => {
    if (!element.current) return;
    const chart = createChart(element.current, {
      autoSize: true,
      height: 365,
      layout: {
        background: { type: ColorType.Solid, color: "#121c26" },
        textColor: "#93a1af",
        attributionLogo: true,
      },
      grid: {
        vertLines: { color: "#22303b" },
        horzLines: { color: "#22303b" },
      },
      rightPriceScale: { borderColor: "#34444f" },
      timeScale: {
        borderColor: "#34444f",
        timeVisible: history.range !== "1Y",
        secondsVisible: false,
      },
      localization: {
        locale: "en-US",
        priceFormatter: (value: number) => money(value, 4),
      },
    });
    const series =
      style === "candles"
        ? chart.addSeries(CandlestickSeries, {
            upColor: "#a1f4c3",
            downColor: "#ff9099",
            borderVisible: false,
            wickUpColor: "#a1f4c3",
            wickDownColor: "#ff9099",
            priceFormat: { type: "price", precision: 4, minMove: 0.0001 },
          })
        : chart.addSeries(LineSeries, {
            color: "#a1f4c3",
            lineWidth: 2,
            priceFormat: { type: "price", precision: 4, minMove: 0.0001 },
          });
    chartRef.current = chart;
    seriesRef.current = series;
    initialFit.current = true;
    return () => {
      chart.remove();
      chartRef.current = null;
      seriesRef.current = null;
    };
  }, [style, history.symbol, history.range]);
  useEffect(() => {
    const series = seriesRef.current,
      chart = chartRef.current;
    if (!series || !chart) return;
    const visible = chart.timeScale().getVisibleLogicalRange();
    if (style === "candles")
      (series as ISeriesApi<"Candlestick">).setData(
        history.candles.map((c) => ({
          time: c.time as UTCTimestamp,
          open: c.open,
          high: c.high,
          low: c.low,
          close: c.close,
        })),
      );
    else
      (series as ISeriesApi<"Line">).setData(
        history.candles.map((c) => ({
          time: c.time as UTCTimestamp,
          value: c.close,
        })),
      );
    if (initialFit.current) {
      chart.timeScale().fitContent();
      initialFit.current = false;
    } else if (visible) chart.timeScale().setVisibleLogicalRange(visible);
  }, [history, style]);
  useEffect(() => {
    const series = seriesRef.current;
    if (!series || !holding) return;
    const line = series.createPriceLine({
      price: holding.averagePurchasePrice,
      color: "#9ca7ee",
      lineWidth: 1,
      lineStyle: LineStyle.Dashed,
      axisLabelVisible: true,
      title: "Your average",
    });
    return () => {
      if (seriesRef.current === series) series.removePriceLine(line);
    };
  }, [holding, style, history.symbol, history.range]);
  return (
    <div
      className="live-chart-canvas"
      ref={element}
      role="img"
      aria-label={`${history.symbol} historical ${style === "candles" ? "OHLC candlestick" : "closing price"} chart in UTC. Drag to pan and scroll to zoom.`}
    />
  );
}
export function MarketChart({
  assetId,
  provider,
  quote,
  holding,
}: {
  assetId: number;
  provider: string | null | undefined;
  quote: MarketQuote | null;
  holding?: Holding;
}) {
  const [range, setRange] = useState("1D"),
    [style, setStyle] = useState<"candles" | "line">("candles");
  const history = useMarket<MarketHistory>(
    provider ? `/market/assets/${assetId}/candles?range=${range}` : null,
    60000,
  );
  const candles = history.data?.candles,
    first = candles?.[0],
    last = candles?.[candles.length - 1];
  const change =
    first && last ? ((last.close - first.open) / first.open) * 100 : null;
  return (
    <section className="panel market-chart-panel">
      <div className="market-chart-top">
        <div>
          <h2>Market chart</h2>
          <p className="muted">
            {provider
              ? `${provider} · USD · UTC`
              : "Manual price · stock feed not connected"}
            {change !== null && (
              <span className={change >= 0 ? "positive" : "negative"}>
                {" "}
                · {change >= 0 ? "+" : ""}
                {change.toFixed(2)}% in view
              </span>
            )}
          </p>
        </div>
        <div className="flex-row chart-style">
          <Button
            size="icon"
            variant={style === "candles" ? "secondary" : "ghost"}
            aria-label="Candlestick chart"
            aria-pressed={style === "candles"}
            onClick={() => setStyle("candles")}
          >
            <CandlestickChart size={18} />
          </Button>
          <Button
            size="icon"
            variant={style === "line" ? "secondary" : "ghost"}
            aria-label="Line chart"
            aria-pressed={style === "line"}
            onClick={() => setStyle("line")}
          >
            <ChartNoAxesCombined size={18} />
          </Button>
        </div>
      </div>
      <div className="chart-range-bar">
        <div className="range-tabs" aria-label="Chart range">
          {["1D", "1W", "1M", "1Y"].map((r) => (
            <button
              key={r}
              aria-pressed={range === r}
              className={range === r ? "selected" : ""}
              onClick={() => setRange(r)}
            >
              {r}
            </button>
          ))}
        </div>
        <Button
          variant="ghost"
          size="sm"
          onClick={history.reload}
          disabled={history.loading}
        >
          <RefreshCw size={14} />
          Refresh
        </Button>
      </div>
      {!provider ? (
        <Empty
          title="Connect stocks and ETFs"
          description="Stock/ETF market data is not connected. Ask an administrator to enable it. Manual paper trading remains available."
        />
      ) : history.loading && !history.data ? (
        <Loading />
      ) : history.error ? (
        <ErrorState message={history.error} retry={history.reload} />
      ) : history.data ? (
        <>
          <div className="candle-summary">
            {last && (
              <>
                <span>
                  O <strong>{money(last.open, 4)}</strong>
                </span>
                <span>
                  H <strong>{money(last.high, 4)}</strong>
                </span>
                <span>
                  L <strong>{money(last.low, 4)}</strong>
                </span>
                <span>
                  C <strong>{money(last.close, 4)}</strong>
                </span>
              </>
            )}
          </div>
          <CanvasChart history={history.data} style={style} holding={holding} />
          <p className="chart-instructions">
            Drag to pan · Scroll to zoom · Dashed line shows your average
            purchase price
          </p>
        </>
      ) : null}
      <div className="market-chart-footer">
        <span>
          {quote?.isLive
            ? `Quotes refresh every ${quote.refreshSeconds}s; candles every 60s.`
            : "Virtual funds. No real orders are sent."}
        </span>
        <a href="https://www.tradingview.com/" target="_blank" rel="noreferrer">
          Charts by TradingView
        </a>
      </div>
    </section>
  );
}
