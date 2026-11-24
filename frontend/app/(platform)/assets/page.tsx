"use client";
import Link from "next/link";
import { Search, SlidersHorizontal } from "lucide-react";
import { useState, useEffect } from "react";
import {
  PageHeading,
  ErrorState,
  Loading,
  AssetIcon,
  Empty,
  Pagination,
} from "@/components/common";
import { Button } from "@/components/ui/button";
import { useResource } from "@/lib/use-resource";
import { useMarket } from "@/lib/use-market";
import { params } from "@/lib/api";
import type { Asset, Category, Page } from "@/lib/types";
import { money } from "@/lib/utils";
export default function Markets() {
  const [search, setSearch] = useState(""),
    [term, setTerm] = useState(""),
    [category, setCategory] = useState(""),
    [sort, setSort] = useState("name"),
    [direction, setDirection] = useState("asc"),
    [page, setPage] = useState(1),
    [size, setSize] = useState(10);
  useEffect(() => {
    const timer = setTimeout(() => {
      setTerm(search);
      setPage(1);
    }, 300);
    return () => clearTimeout(timer);
  }, [search]);
  const assets = useMarket<Page<Asset>>(
      `/assets?${params({ search: term, categoryId: category, sortBy: sort, direction, page, pageSize: size })}`,
      20000,
    ),
    categories = useResource<Category[]>("/categories");
  return (
    <>
      <PageHeading
        eyebrow="EXPLORE YOUR POSSIBILITIES"
        title="The markets."
        description="Discover your next investment. Live crypto prices, real market history, and a virtual balance."
      />
      <div className="market-intro">
        <div>
          <span className="eyebrow">YOUR NEXT MOVE</span>
          <h2>
            Big ideas start
            <br />
            with a little exploration.
          </h2>
          <p className="muted">
            Stocks, crypto, and ETFs. Find what speaks to you.
          </p>
        </div>
        <div className="market-art" aria-hidden="true">
          <span>₿</span>
          <span>Ξ</span>
          <span>S</span>
        </div>
      </div>
      <section className="panel">
        <div className="market-toolbar">
          <div className="search-input">
            <Search size={18} />
            <input
              aria-label="Search assets"
              value={search}
              onChange={(e) => setSearch(e.target.value)}
              placeholder="Search name or symbol…"
              maxLength={100}
            />
          </div>
          <div className="flex-row filters">
            <SlidersHorizontal size={17} className="muted" />
            <select
              aria-label="Asset category"
              value={category}
              onChange={(e) => {
                setCategory(e.target.value);
                setPage(1);
              }}
            >
              <option value="">All categories</option>
              {categories.data?.map((c) => (
                <option value={c.id} key={c.id}>
                  {c.name}
                </option>
              ))}
            </select>
            <select
              aria-label="Sort assets by"
              value={sort}
              onChange={(e) => {
                setSort(e.target.value);
                setPage(1);
              }}
            >
              <option value="name">Name</option>
              <option value="price">Price</option>
              <option value="date">Date added</option>
            </select>
            <select
              aria-label="Sort direction"
              value={direction}
              onChange={(e) => {
                setDirection(e.target.value);
                setPage(1);
              }}
            >
              <option value="asc">Ascending</option>
              <option value="desc">Descending</option>
            </select>
          </div>
        </div>
        {categories.error && (
          <ErrorState message={categories.error} retry={categories.reload} />
        )}{" "}
        {assets.error ? (
          <ErrorState message={assets.error} retry={assets.reload} />
        ) : assets.loading ? (
          <Loading />
        ) : !assets.data?.items.length ? (
          <Empty
            title="No assets found"
            description="Try a different search or category."
          />
        ) : (
          <div className="table-scroll">
            <table>
              <thead>
                <tr>
                  <th>Asset</th>
                  <th>Category</th>
                  <th>Reference price (USD)</th>
                  <th>Currency</th>
                  <th className="align-right">Your next move</th>
                </tr>
              </thead>
              <tbody>
                {assets.data.items.map((x) => (
                  <tr key={x.id}>
                    <td>
                      <Link href={`/assets/${x.id}`} className="asset-cell">
                        <AssetIcon symbol={x.symbol} />
                        <span>
                          <strong>{x.name}</strong>
                          <small>{x.symbol}</small>
                        </span>
                      </Link>
                    </td>
                    <td>
                      <span className="category-badge">{x.category}</span>
                    </td>
                    <td className="numeric strong">
                      {money(x.currentPrice, 4)}
                      <small className="block muted">
                        {x.liveProvider
                          ? `${x.liveProvider} · ${x.priceUpdatedAt ? new Date(x.priceUpdatedAt).toLocaleTimeString() : "awaiting quote"}`
                          : "Manual price"}
                      </small>
                    </td>
                    <td className="muted">
                      USD <small>virtual</small>
                    </td>
                    <td className="align-right">
                      <Button asChild variant="secondary" size="sm">
                        <Link href={`/assets/${x.id}`}>View & trade</Link>
                      </Button>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
        {assets.data && (
          <Pagination
            page={page}
            totalPages={assets.data.totalPages}
            totalCount={assets.data.totalCount}
            pageSize={size}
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
