"use client";
import Link from "next/link";
import {
  Activity,
  AlertCircle,
  ChevronLeft,
  ChevronRight,
  Layers3,
  Loader2,
} from "lucide-react";
import { Button } from "./ui/button";
import { cn } from "@/lib/utils";
export function Logo() {
  return (
    <Link href="/" className="logo">
      <span className="logo-mark">
        <Layers3 size={23} />
      </span>
      Trade<span>Sphere</span>
    </Link>
  );
}
export function PageHeading({
  eyebrow,
  title,
  description,
  action,
}: {
  eyebrow?: string;
  title: string;
  description: string;
  action?: React.ReactNode;
}) {
  return (
    <div className="page-heading">
      <div>
        {eyebrow && <div className="eyebrow">{eyebrow}</div>}
        <h1>{title}</h1>
        <p className="muted">{description}</p>
      </div>
      {action}
    </div>
  );
}
export function Loading() {
  return (
    <div role="status" className="loading">
      <Loader2 className="spin" size={24} />
      Loading your workspace…
    </div>
  );
}
export function ErrorState({
  message,
  retry,
}: {
  message: string;
  retry?: () => void;
}) {
  return (
    <div role="alert" className="error-box">
      <AlertCircle size={22} />
      <div>
        <strong>Something needs attention</strong>
        <p>{message}</p>
        {retry && (
          <Button onClick={retry} variant="secondary" size="sm">
            Try again
          </Button>
        )}
      </div>
    </div>
  );
}
export function Empty({
  title,
  description,
  action,
}: {
  title: string;
  description: string;
  action?: React.ReactNode;
}) {
  return (
    <div className="empty">
      <span className="empty-icon">
        <Activity size={26} />
      </span>
      <h3>{title}</h3>
      <p className="muted">{description}</p>
      {action}
    </div>
  );
}
export function AssetIcon({ symbol }: { symbol: string }) {
  return (
    <span className={cn("asset-icon", `asset-${symbol.toLowerCase()}`)}>
      {symbol === "BTC" ? "₿" : symbol === "ETH" ? "Ξ" : symbol.slice(0, 2)}
    </span>
  );
}
export function Pagination({
  page,
  totalPages,
  totalCount,
  pageSize,
  onPage,
  onSize,
}: {
  page: number;
  totalPages: number;
  totalCount: number;
  pageSize: number;
  onPage: (p: number) => void;
  onSize?: (s: number) => void;
}) {
  return (
    <div className="pagination">
      <span className="muted">
        {totalCount === 0
          ? "0 results"
          : `${(page - 1) * pageSize + 1}–${Math.min(page * pageSize, totalCount)} of ${totalCount} results`}
      </span>
      <div className="flex-row">
        {onSize && (
          <select
            aria-label="Rows per page"
            value={pageSize}
            onChange={(e) => onSize(Number(e.target.value))}
          >
            {[5, 10, 20, 50].map((n) => (
              <option key={n} value={n}>
                {n} per page
              </option>
            ))}
          </select>
        )}
        <Button
          size="icon"
          variant="secondary"
          aria-label="Previous page"
          disabled={page <= 1}
          onClick={() => onPage(page - 1)}
        >
          <ChevronLeft size={16} />
        </Button>
        <span className="page-number">
          {page} / {Math.max(1, totalPages)}
        </span>
        <Button
          size="icon"
          variant="secondary"
          aria-label="Next page"
          disabled={page >= totalPages}
          onClick={() => onPage(page + 1)}
        >
          <ChevronRight size={16} />
        </Button>
      </div>
    </div>
  );
}
