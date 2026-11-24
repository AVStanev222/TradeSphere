"use client";
import { useState } from "react";
import { toast } from "sonner";
import { Check, Loader2, ShieldCheck } from "lucide-react";
import type { Asset, Portfolio, MarketQuote, Transaction } from "@/lib/types";
import { api } from "@/lib/api";
import { money, quantity } from "@/lib/utils";
import {
  Dialog,
  DialogContent,
  DialogTitle,
  DialogDescription,
} from "./ui/dialog";
import { Button } from "./ui/button";
export function TradeForm({
  asset,
  portfolio,
  onComplete,
  quoteReady,
  quote,
}: {
  asset: Asset;
  portfolio: Portfolio;
  onComplete: () => void;
  quoteReady: boolean;
  quote: MarketQuote | null;
}) {
  const [type, setType] = useState<"Buy" | "Sell">("Buy"),
    [amount, setAmount] = useState(""),
    [confirm, setConfirm] = useState(false),
    [busy, setBusy] = useState(false),
    [error, setError] = useState("");
  const owned =
      portfolio.holdings.find((x) => x.assetId === asset.id)?.quantity || 0,
    q = Number(amount),
    total = Math.round(q * asset.currentPrice * 10000) / 10000;
  const valid =
    quoteReady &&
    /^\d+(\.\d{1,8})?$/.test(amount) &&
    q > 0 &&
    q <= 1000000000 &&
    total > 0 &&
    (type === "Buy" ? total <= portfolio.walletBalance : q <= owned);
  async function execute() {
    if (!quoteReady || !valid) {
      setConfirm(false);
      setError("Refresh your market quote before trading.");
      return;
    }
    setBusy(true);
    setError("");
    try {
      const executed = await api<Transaction>("/transactions", {
        method: "POST",
        body: JSON.stringify({ assetId: asset.id, quantity: amount, type }),
      });
      toast.success(
        `${type} completed: ${quantity(executed.quantity)} ${asset.symbol} at ${money(executed.unitPrice, 4)} · ${money(executed.totalAmount, 4)} total`,
      );
      setConfirm(false);
      setAmount("");
      onComplete();
    } catch (e) {
      setError((e as Error).message);
      toast.error((e as Error).message);
      setConfirm(false);
    } finally {
      setBusy(false);
    }
  }
  return (
    <section className="panel trade-panel">
      <h2>Make your move</h2>
      <p className="muted">Trade {asset.symbol} with virtual USD</p>
      <div className="trade-tabs">
        {(["Buy", "Sell"] as const).map((t) => (
          <button
            key={t}
            onClick={() => {
              setType(t);
              setError("");
            }}
            className={type === t ? "selected" : ""}
          >
            {t}
          </button>
        ))}
      </div>
      <form
        onSubmit={(e) => {
          e.preventDefault();
          if (valid) setConfirm(true);
        }}
      >
        <div className="trade-available">
          <span className="muted">
            {type === "Buy" ? "Available balance" : "Available to sell"}
          </span>
          <strong>
            {type === "Buy"
              ? money(portfolio.walletBalance, 4)
              : `${quantity(owned)} ${asset.symbol}`}
          </strong>
        </div>
        <label>
          Quantity
          <div className="quantity-field">
            <input
              aria-label="Trade quantity"
              type="number"
              min="0.00000001"
              max="1000000000"
              step="0.00000001"
              required
              value={amount}
              onChange={(e) => setAmount(e.target.value)}
              placeholder="0.00"
            />
            <span>{asset.symbol}</span>
          </div>
          <small>Up to 8 decimal places</small>
        </label>
        <div className="quantity-shortcuts">
          <Button
            type="button"
            variant="ghost"
            size="sm"
            onClick={() =>
              setAmount(
                type === "Sell"
                  ? String(owned)
                  : (
                      Math.floor(
                        (Math.max(0, portfolio.walletBalance - 0.0001) /
                          asset.currentPrice) *
                          1e8,
                      ) / 1e8
                    ).toFixed(8),
              )
            }
          >
            {type === "Buy" ? "Use available balance" : "Sell all"}
          </Button>
        </div>
        <div className="order-summary">
          <div>
            <span>Price per unit</span>
            <strong>{money(asset.currentPrice, 4)}</strong>
          </div>
          <div>
            <span>Trading fee</span>
            <strong>$0.00</strong>
          </div>
          <div className="order-total">
            <span>Estimated total</span>
            <strong>{money(Number.isFinite(total) ? total : 0, 4)}</strong>
          </div>
        </div>
        {!quoteReady && (
          <p role="alert" className="form-error">
            Waiting for a valid quote. Refresh the price to continue.
          </p>
        )}
        {quoteReady && q > 0 && !valid && (
          <p role="alert" className="form-error">
            {type === "Buy" && total > portfolio.walletBalance
              ? "Insufficient virtual balance."
              : type === "Sell" && q > owned
                ? "You don’t own enough of this asset."
                : "Enter a valid quantity with up to 8 decimals and a total of at least $0.0001."}
          </p>
        )}
        {error && (
          <p role="alert" className="form-error">
            {error}
          </p>
        )}
        <Button type="submit" className="full-width" disabled={!valid || busy}>
          Review {type.toLowerCase()}
        </Button>
      </form>
      <div className="trade-footnote">
        <ShieldCheck size={15} />
        <span>Virtual funds. No real money at risk.</span>
      </div>
      <Dialog
        open={confirm}
        onOpenChange={(value) => {
          if (!busy) setConfirm(value);
        }}
      >
        <DialogContent>
          <DialogTitle>Confirm your {type.toLowerCase()}</DialogTitle>
          <DialogDescription>
            This order uses virtual money.{" "}
            {quote?.isLive
              ? "The server refreshes the market quote at execution; the final total may differ from this estimate."
              : "This asset currently uses a manual simulation price."}
          </DialogDescription>
          <div className="confirm-trade">
            <strong>
              {quantity(q)} {asset.symbol}
            </strong>
            <span>
              {type === "Buy" ? "Estimated cost" : "Estimated proceeds"}:{" "}
              {money(total, 4)}
            </span>
          </div>
          <div className="dialog-actions">
            <Button
              variant="secondary"
              disabled={busy}
              onClick={() => setConfirm(false)}
            >
              Cancel
            </Button>
            <Button onClick={execute} disabled={busy || !quoteReady}>
              {busy ? (
                <Loader2 size={16} className="spin" />
              ) : (
                <Check size={16} />
              )}
              Confirm {type.toLowerCase()}
            </Button>
          </div>
        </DialogContent>
      </Dialog>
    </section>
  );
}
