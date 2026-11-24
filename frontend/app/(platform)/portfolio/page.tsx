"use client";
import Link from "next/link";
import { Plus } from "lucide-react";
import { useResource } from "@/lib/use-resource";
import { useMarket } from "@/lib/use-market";
import type { Portfolio } from "@/lib/types";
import { money, quantity } from "@/lib/utils";
import {
  PageHeading,
  ErrorState,
  Loading,
  Empty,
  AssetIcon,
} from "@/components/common";
import { Button } from "@/components/ui/button";
import { AllocationChart } from "@/components/charts";
export default function PortfolioPage() {
  const {
    data: p,
    error,
    loading,
    reload,
  } = useMarket<Portfolio>("/portfolio", 20000);
  if (loading) return <Loading />;
  if (error || !p) return <ErrorState message={error} retry={reload} />;
  return (
    <>
      <PageHeading
        eyebrow="THE BIGGER PICTURE"
        title="Your portfolio."
        description="Every position, in perspective. Track what you own and how it’s doing."
        action={
          <Button asChild>
            <Link href="/assets">
              <Plus size={16} />
              Explore assets
            </Link>
          </Button>
        }
      />
      <div className="portfolio-top">
        <section className="panel portfolio-summary">
          <div className="eyebrow">INVESTED IN YOUR FUTURE</div>
          <span className="muted">Current portfolio value</span>
          <div className="big-price">{money(p.portfolioValue)}</div>
          <div className="portfolio-metrics">
            <div>
              <span>Cost basis</span>
              <strong>{money(p.costBasis)}</strong>
            </div>
            <div>
              <span>Unrealized return</span>
              <strong className={p.profitLoss < 0 ? "negative" : "positive"}>
                {money(p.profitLoss)}
              </strong>
            </div>
            <div>
              <span>Available balance</span>
              <strong>{money(p.walletBalance)}</strong>
            </div>
          </div>
        </section>
        <section className="panel">
          <div className="panel-heading">
            <h2>Your allocation</h2>
          </div>
          <AllocationChart holdings={p.holdings} />
        </section>
      </div>
      <section className="panel">
        <div className="panel-heading">
          <div>
            <h2>Your holdings</h2>
            <p className="muted">
              {p.holdings.length} assets in your portfolio
            </p>
          </div>
        </div>
        {!p.holdings.length ? (
          <Empty
            title="Your portfolio is a blank canvas"
            description="Explore the markets and make your first virtual investment."
            action={
              <Button asChild>
                <Link href="/assets">Explore markets</Link>
              </Button>
            }
          />
        ) : (
          <div className="table-scroll">
            <table>
              <thead>
                <tr>
                  <th>Asset</th>
                  <th>Quantity</th>
                  <th>Average cost</th>
                  <th>Current price</th>
                  <th>Market value</th>
                  <th>Unrealized return</th>
                  <th />
                </tr>
              </thead>
              <tbody>
                {p.holdings.map((h) => (
                  <tr key={h.assetId}>
                    <td>
                      <Link
                        href={`/assets/${h.assetId}`}
                        className="asset-cell"
                      >
                        <AssetIcon symbol={h.symbol} />
                        <span>
                          <strong>{h.symbol}</strong>
                          <small>{h.name}</small>
                        </span>
                      </Link>
                    </td>
                    <td className="numeric">{quantity(h.quantity)}</td>
                    <td className="numeric">
                      {money(h.averagePurchasePrice, 4)}
                    </td>
                    <td className="numeric">{money(h.currentPrice, 4)}</td>
                    <td className="numeric strong">{money(h.value)}</td>
                    <td
                      className={`numeric ${h.profitLoss < 0 ? "negative" : "positive"}`}
                    >
                      {money(h.profitLoss)}
                    </td>
                    <td>
                      <Button asChild variant="secondary" size="sm">
                        <Link href={`/assets/${h.assetId}`}>Trade</Link>
                      </Button>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </section>
    </>
  );
}
