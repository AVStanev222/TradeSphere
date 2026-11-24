import Link from "next/link";
import { Logo } from "@/components/common";
import { Button } from "@/components/ui/button";
export default function NotFound() {
  return (
    <main className="standalone-state">
      <Logo />
      <h1>A little off course.</h1>
      <p className="muted">
        This page doesn’t exist. Your next move is back home.
      </p>
      <Button asChild>
        <Link href="/">Back to TradeSphere</Link>
      </Button>
    </main>
  );
}
