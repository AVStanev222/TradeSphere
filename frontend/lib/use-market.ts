"use client";
import { useCallback, useEffect, useState } from "react";
import { api } from "./api";

// Keep the chart and order input mounted while polling; discard requests from old symbols/ranges.
export function useMarket<T>(path: string | null, interval: number) {
  const [data, setData] = useState<T | null>(null),
    [error, setError] = useState(""),
    [loading, setLoading] = useState(true),
    [revision, setRevision] = useState(0);
  const reload = useCallback(() => setRevision((x) => x + 1), []);
  useEffect(() => {
    let active = true,
      pending = false;
    if (!path) {
      setData(null);
      setLoading(false);
      setError("");
      return;
    }
    const endpoint = path;
    const controller = new AbortController();
    setData(null);
    setError("");
    setLoading(true);
    async function load() {
      if (pending) return;
      pending = true;
      try {
        const value = await api<T>(endpoint, { signal: controller.signal });
        if (active) {
          setData(value);
          setError("");
        }
      } catch (e) {
        if (active) setError((e as Error).message);
      } finally {
        pending = false;
        if (active) setLoading(false);
      }
    }
    void load();
    const timer = window.setInterval(() => {
      if (document.visibilityState === "visible") void load();
    }, interval);
    const focus = () => void load();
    window.addEventListener("focus", focus);
    return () => {
      active = false;
      controller.abort();
      window.clearInterval(timer);
      window.removeEventListener("focus", focus);
    };
  }, [path, interval, revision]);
  return { data, error, loading, reload };
}
