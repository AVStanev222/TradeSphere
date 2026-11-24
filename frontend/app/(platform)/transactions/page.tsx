"use client";
import { useState } from "react";
import { useResource } from "@/lib/use-resource";
import { params } from "@/lib/api";
import type { Page, Transaction } from "@/lib/types";
import {
  PageHeading,
  ErrorState,
  Loading,
  Pagination,
} from "@/components/common";
import { TransactionsTable } from "@/components/transactions-table";
export default function Transactions() {
  const [type, setType] = useState(""),
    [from, setFrom] = useState(""),
    [to, setTo] = useState(""),
    [sort, setSort] = useState("date"),
    [direction, setDirection] = useState("desc"),
    [page, setPage] = useState(1),
    [size, setSize] = useState(10);
  const query = params({
    type,
    from: from ? new Date(`${from}T00:00:00`).toISOString() : "",
    to: to ? new Date(`${to}T23:59:59.999`).toISOString() : "",
    sortBy: sort,
    direction,
    page,
    pageSize: size,
  });
  const history = useResource<Page<Transaction>>(`/transactions?${query}`);
  function change(set: (s: string) => void, value: string) {
    set(value);
    setPage(1);
  }
  return (
    <>
      <PageHeading
        eyebrow="A RECORD OF EVERY MOVE"
        title="Your transactions."
        description="Follow your decisions. Every completed trade, all in one place."
      />
      <section className="panel">
        <div className="transaction-filters">
          <label>
            Trade type
            <select
              value={type}
              onChange={(e) => change(setType, e.target.value)}
            >
              <option value="">All transactions</option>
              <option>Buy</option>
              <option>Sell</option>
            </select>
          </label>
          <label>
            From date
            <input
              type="date"
              value={from}
              max={to || undefined}
              onChange={(e) => change(setFrom, e.target.value)}
            />
          </label>
          <label>
            To date
            <input
              type="date"
              value={to}
              min={from || undefined}
              onChange={(e) => change(setTo, e.target.value)}
            />
          </label>
          <label>
            Sort by
            <select
              value={sort}
              onChange={(e) => change(setSort, e.target.value)}
            >
              <option value="date">Date</option>
              <option value="amount">Amount</option>
            </select>
          </label>
          <label>
            Direction
            <select
              value={direction}
              onChange={(e) => change(setDirection, e.target.value)}
            >
              <option value="desc">Descending</option>
              <option value="asc">Ascending</option>
            </select>
          </label>
        </div>
        {history.error ? (
          <ErrorState message={history.error} retry={history.reload} />
        ) : history.loading ? (
          <Loading />
        ) : (
          <TransactionsTable items={history.data?.items || []} />
        )}{" "}
        {history.data && (
          <Pagination
            page={page}
            pageSize={size}
            totalPages={history.data.totalPages}
            totalCount={history.data.totalCount}
            onPage={setPage}
            onSize={(s) => {
              setSize(s);
              setPage(1);
            }}
          />
        )}
      </section>
    </>
  );
}
