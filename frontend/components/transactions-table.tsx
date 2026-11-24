import Link from "next/link";
import { ArrowDownLeft, ArrowUpRight } from "lucide-react";
import type { Transaction } from "@/lib/types";
import { money, quantity, date } from "@/lib/utils";
import { AssetIcon, Empty } from "./common";
export function TransactionsTable({ items }: { items: Transaction[] }) {
  return !items.length ? (
    <Empty
      title="Your story starts with a trade"
      description="Your completed buys and sells will appear here."
    />
  ) : (
    <div className="table-scroll">
      <table>
        <thead>
          <tr>
            <th>Asset</th>
            <th>Type</th>
            <th>Quantity</th>
            <th>Price</th>
            <th>Total value</th>
            <th>Date</th>
          </tr>
        </thead>
        <tbody>
          {items.map((x) => (
            <tr key={x.id}>
              <td>
                <Link className="asset-cell" href={`/assets/${x.assetId}`}>
                  <AssetIcon symbol={x.symbol} />
                  <span>
                    <strong>{x.symbol}</strong>
                    <small>{x.assetName}</small>
                  </span>
                </Link>
              </td>
              <td>
                <span className={`trade-badge ${x.type.toLowerCase()}`}>
                  {x.type === "Buy" ? (
                    <ArrowDownLeft size={14} />
                  ) : (
                    <ArrowUpRight size={14} />
                  )}{" "}
                  {x.type}
                </span>
              </td>
              <td className="numeric">{quantity(x.quantity)}</td>
              <td className="numeric">{money(x.unitPrice, 4)}</td>
              <td className="numeric strong">{money(x.totalAmount, 4)}</td>
              <td className="muted nowrap">{date(x.createdAt)}</td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  );
}
