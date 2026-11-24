"use client";
import React from "react";
import Link from "next/link";
import { useParams } from "next/navigation";
import { ChevronLeft, Info, RefreshCw } from "lucide-react";
import { useResource } from "@/lib/use-resource";
import { useMarket } from "@/lib/use-market";
import type { Asset, Portfolio, MarketQuote } from "@/lib/types";
import { money, quantity, date } from "@/lib/utils";
import { AssetIcon, ErrorState, Loading } from "@/components/common";
import { TradeForm } from "@/components/trade-form";
import { MarketChart } from "@/components/market-chart";
import { Button } from "@/components/ui/button";
export default function AssetDetails() {
  const { id } = useParams<{ id: string }>(),
    asset = useResource<Asset>(`/assets/${id}`),
    portfolio = useResource<Portfolio>("/portfolio");
  const quote = useMarket<MarketQuote>(
    `/market/assets/${id}/quote`,
    asset.data?.liveProvider === "Kraken" ? 10000 : 60000,
  );
  const [now, setNow] = React.useState(Date.now());
  React.useEffect(() => {
    const t = window.setInterval(() => setNow(Date.now()), 1000);
    return () => clearInterval(t);
  }, []);
  if ((asset.loading && !asset.data) || (portfolio.loading && !portfolio.data))
    return <Loading />;
  if (asset.error || portfolio.error || !asset.data || !portfolio.data)
    return (
      <ErrorState
        message={asset.error || portfolio.error}
        retry={() => {
          asset.reload();
          portfolio.reload();
        }}
      />
    );
  if (asset.data.id !== Number(id)) return <Loading />;
  const a = asset.data,
    holding = portfolio.data.holdings.find((x) => x.assetId === a.id),
    q = quote.data?.symbol === a.symbol ? quote.data : null;
  const expired =
    !!q?.isLive &&
    now - new Date(q.retrievedAt).getTime() >
      (q.source === "Kraken" ? 30000 : 90000);
  const ready = !!q && !quote.error && !expired;
  const price = q?.price ?? a.currentPrice;
  return (
    <>
      <Link href="/assets" className="back-link">
        <ChevronLeft size={17} />
        Back to markets
      </Link>
      <div className="asset-detail-grid">
        <div>
          <div className="asset-detail-header">
            <AssetIcon symbol={a.symbol} />
            <div>
              <div className="flex-row">
                <span className="eyebrow">{a.symbol}</span>
                <span className="category-badge">{a.category}</span>
              </div>
              <h1>{a.name}</h1>
            </div>
          </div>
          <section className="panel asset-price-panel">
            <div className="quote-heading">
              <span className="muted">
                {a.liveProvider
                  ? "Market price · paper trading"
                  : "Manual simulation price"}
              </span>
              <span
                className={`feed-badge ${ready && q?.isLive ? "connected" : ""}`}
              >
                {quote.error || expired
                  ? "Feed unavailable"
                  : q?.isLive
                    ? `${q.source} · ${q.isMarketOpen === false ? "market closed" : "connected"}`
                    : "Manual"}
              </span>
            </div>
            <div className="big-price">
              {money(price, 4)}
              <span>USD</span>
            </div>
            <div className="quote-meta">
              <span>
                {q?.isLive
                  ? `Retrieved ${new Date(q.retrievedAt).toLocaleTimeString()}`
                  : "Administrator-set reference price"}
              </span>
              <Button
                variant="ghost"
                size="sm"
                onClick={quote.reload}
                disabled={quote.loading}
              >
                <RefreshCw size={14} />
                Refresh quote
              </Button>
            </div>
            {q?.marketTimestamp && (
              <p className="quote-timestamp muted">
                Provider timestamp:{" "}
                {new Date(q.marketTimestamp).toLocaleString()}. Availability and
                delay depend on the data plan.
              </p>
            )}
            {quote.error ? (
              <ErrorState message={quote.error} retry={quote.reload} />
            ) : expired ? (
              <p className="form-error" role="alert">
                This quote has expired. Refresh it before trading.
              </p>
            ) : (
              <p className="info-note">
                <Info size={17} />
                {q?.isLive
                  ? "Real market data, virtual execution. The server checks the latest quote before placing your paper trade."
                  : "This asset uses a manual simulation price while its market feed is not connected."}
              </p>
            )}
          </section>
          <MarketChart
            assetId={a.id}
            provider={a.liveProvider}
            quote={q}
            holding={holding}
          />
          <section className="panel detail-info">
            <h2>About {a.name}</h2>
            <p className="muted">{a.description}</p>
            <div className="detail-list">
              <div>
                <span>Asset category</span>
                <strong>{a.category}</strong>
              </div>
              <div>
                <span>Added to marketplace</span>
                <strong>{date(a.createdAt)}</strong>
              </div>
              <div>
                <span>Your position</span>
                <strong>
                  {quantity(holding?.quantity || 0)} {a.symbol}
                </strong>
              </div>
              <div>
                <span>Your position at this quote</span>
                <strong>{money((holding?.quantity || 0) * price)}</strong>
              </div>
            </div>
          </section>
        </div>
        <TradeForm
          asset={{ ...a, currentPrice: price }}
          portfolio={portfolio.data}
          quoteReady={ready}
          quote={q}
          onComplete={() => {
            asset.reload();
            portfolio.reload();
            quote.reload();
          }}
        />
      </div>
    </>
  );
}
