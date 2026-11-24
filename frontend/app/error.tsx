"use client";
import { ErrorState } from "@/components/common";
export default function Error({ reset }: { error: Error; reset: () => void }) {
  return (
    <main className="standalone-state">
      <ErrorState message="This page could not be loaded." retry={reset} />
    </main>
  );
}
