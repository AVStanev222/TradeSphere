"use client";
import Link from "next/link";
import {
  Wallet,
  ChartNoAxesCombined,
  Layers3,
  TrendingUp,
  Plus,
  CircleHelp,
} from "lucide-react";
import { useAuth } from "@/components/auth-provider";
import { useResource } from "@/lib/use-resource";
import { useMarket } from "@/lib/use-market";
import type { Portfolio, Page, Transaction, Activity } from "@/lib/types";
import { money } from "@/lib/utils";
import { PageHeading, ErrorState, Loading } from "@/components/common";
import { Button } from "@/components/ui/button";
import { ActivityChart, AllocationChart } from "@/components/charts";
import { TransactionsTable } from "@/components/transactions-table";
export default function Dashboard() {
  const { user } = useAuth(),
    portfolio = useMarket<Portfolio>("/portfolio", 20000),
    transactions = useResource<Page<Transaction>>(
      "/transactions?pageSize=5&direction=desc",
    ),
    activity = useResource<Activity[]>("/portfolio/activity");
  if (portfolio.loading) return <Loading />;
  if (portfolio.error || !portfolio.data)
    return <ErrorState message={portfolio.error} retry={portfolio.reload} />;
  const p = portfolio.data;
  return (
    <>
      <PageHeading
        eyebrow="YOUR WORKSPACE, AT A GLANCE"
        title={`Welcome back, ${user?.fullName.split(" ")[0]}.`}
        description="A fresh perspective on your portfolio. Make your next move count."
        action={
          <Button asChild>
            <Link href="/assets">
              <Plus size={17} />
              New trade
            </Link>
          </Button>
        }
      />
      <div className="stat-grid">
        {[
          {
            label: "Total equity",
            value: p.totalEquity,
            icon: Layers3,
            note: "Wallet + portfolio value",
            primary: true,
          },
          {
            label: "Virtual balance",
            value: p.walletBalance,
            icon: Wallet,
            note: "Available to invest",
          },
          {
            label: "Portfolio value",
            value: p.portfolioValue,
            icon: ChartNoAxesCombined,
            note: `Across ${p.holdings.length} assets`,
          },
          {
            label: "Unrealized return",
            value: p.profitLoss,
            icon: TrendingUp,
            note: p.costBasis
              ? `${((p.profitLoss / p.costBasis) * 100).toFixed(2)}% on invested capital`
              : "Your holdings at current prices",
          },
        ].map(({ label, value, icon: Icon, note, primary }) => (
          <article
            key={label}
            className={`stat-card ${primary ? "stat-primary" : ""}`}
          >
            <div className="stat-label">
              {label}
              <Icon size={19} />
            </div>
            <div
              className={`stat-value ${label === "Unrealized return" && value < 0 ? "negative" : ""}`}
            >
              {money(value)}
            </div>
            <small>{note}</small>
          </article>
        ))}
      </div>
      <div className="dashboard-charts">
        <section className="panel">
          <div className="panel-heading">
            <div>
              <h2>Trading activity</h2>
              <p className="muted">Your 30 most recent trading days</p>
            </div>
            <div className="chart-key">
              <span>
                <i />
                Buy
              </span>
              <span>
                <i />
                Sell
              </span>
            </div>
          </div>
          {activity.error ? (
            <ErrorState message={activity.error} retry={activity.reload} />
          ) : activity.loading ? (
            <Loading />
          ) : (
            <ActivityChart data={activity.data || []} />
          )}
        </section>
        <section className="panel">
          <div className="panel-heading">
            <div>
              <h2>Asset allocation</h2>
              <p className="muted">How your investments are distributed</p>
            </div>
          </div>
          <AllocationChart holdings={p.holdings} />
        </section>
      </div>
      <section className="panel">
        <div className="panel-heading">
          <div>
            <h2>Recent transactions</h2>
            <p className="muted">A record of your latest moves</p>
          </div>
          <Button asChild variant="ghost" size="sm">
            <Link href="/transactions">View all transactions</Link>
          </Button>
        </div>
        {transactions.error ? (
          <ErrorState
            message={transactions.error}
            retry={transactions.reload}
          />
        ) : transactions.loading ? (
          <Loading />
        ) : (
          <TransactionsTable items={transactions.data?.items || []} />
        )}
      </section>
      <div className="info-note">
        <CircleHelp size={17} />
        <p>
          Crypto holdings use the latest stored Kraken quotes. Stocks and ETFs
          use manual prices until a provider key is configured. Activity charts
          show your executed trades.
        </p>
      </div>
    </>
  );
}
