"use client";
import Link from "next/link";
import { useRouter } from "next/navigation";
import { useState } from "react";
import { Check, Eye, EyeOff, Layers3, Loader2 } from "lucide-react";
import { toast } from "sonner";
import { api } from "@/lib/api";
import type { User } from "@/lib/types";
import { useAuth } from "./auth-provider";
import { Logo } from "./common";
import { Button } from "./ui/button";
export function AuthForm({ mode }: { mode: "login" | "register" }) {
  const register = mode === "register",
    router = useRouter(),
    { setUser } = useAuth();
  const [busy, setBusy] = useState(false),
    [error, setError] = useState(""),
    [show, setShow] = useState(false);
  async function submit(e: React.FormEvent<HTMLFormElement>) {
    e.preventDefault();
    setBusy(true);
    setError("");
    const form = new FormData(e.currentTarget);
    try {
      const result = await api<{ user: User }>(`/auth/${mode}`, {
        method: "POST",
        body: JSON.stringify({
          email: form.get("email"),
          password: form.get("password"),
          ...(register ? { fullName: form.get("fullName") } : {}),
        }),
      });
      setUser(result.user);
      toast.success(register ? "Your workspace is ready." : "Welcome back.");
      router.push("/dashboard");
    } catch (e) {
      setError((e as Error).message);
    } finally {
      setBusy(false);
    }
  }
  return (
    <main className="auth-page">
      <section className="auth-story">
        <Logo />
        <div>
          <span className="auth-illustration">
            <Layers3 size={86} strokeWidth={1} />
          </span>
          <div className="eyebrow">YOUR PERSPECTIVE. YOUR POTENTIAL.</div>
          <h1>
            Great moves
            <br />
            start with
            <br />
            <span className="accent">curiosity.</span>
          </h1>
          <p>Build your confidence, one virtual trade at a time.</p>
          <div className="auth-points">
            <span>
              <Check size={17} /> A personal virtual wallet
            </span>
            <span>
              <Check size={17} /> Stocks, crypto, and ETFs
            </span>
            <span>
              <Check size={17} /> A clear view of every decision
            </span>
          </div>
        </div>
        <small>All money is virtual. This is your space to learn.</small>
      </section>
      <section className="auth-main">
        <div className="auth-mobile-logo">
          <Logo />
        </div>
        <div className="auth-card">
          <div className="eyebrow">
            {register ? "A NEW PERSPECTIVE" : "BACK IN YOUR ELEMENT"}
          </div>
          <h2>{register ? "Make your first move." : "Welcome back."}</h2>
          <p className="muted">
            {register
              ? "Create your account and start exploring."
              : "Sign in to pick up where you left off."}
          </p>
          <form onSubmit={submit}>
            {register && (
              <label>
                Full name
                <input
                  name="fullName"
                  autoComplete="name"
                  placeholder="Jordan Taylor"
                  required
                  minLength={2}
                  maxLength={100}
                />
              </label>
            )}
            <label>
              Email address
              <input
                type="email"
                name="email"
                autoComplete="email"
                placeholder="you@example.com"
                required
                maxLength={256}
              />
            </label>
            <label>
              Password
              <div className="password-field">
                <input
                  name="password"
                  type={show ? "text" : "password"}
                  autoComplete={register ? "new-password" : "current-password"}
                  placeholder={
                    register
                      ? "Choose a strong password"
                      : "Enter your password"
                  }
                  minLength={register ? 10 : 1}
                  maxLength={128}
                  required
                />
                <button
                  type="button"
                  aria-label={show ? "Hide password" : "Show password"}
                  onClick={() => setShow(!show)}
                >
                  {show ? <EyeOff size={18} /> : <Eye size={18} />}
                </button>
              </div>
              {register && (
                <small>
                  10+ characters with uppercase, lowercase, a number, and a
                  symbol.
                </small>
              )}
            </label>
            {error && (
              <div className="form-error" role="alert">
                {error}
              </div>
            )}
            <Button type="submit" disabled={busy} className="full-width">
              {busy && <Loader2 size={17} className="spin" />}
              {register ? "Create account" : "Sign in"}
            </Button>
          </form>
          <p className="auth-switch">
            {register ? "Already have an account?" : "New to TradeSphere?"}{" "}
            <Link href={register ? "/login" : "/register"}>
              {register ? "Sign in" : "Create an account"}
            </Link>
          </p>
          {!register && (
            <div className="demo-hint">
              <strong>Trying the local demo?</strong>
              <p>demo@tradesphere.local · UserDemo123!</p>
              <small>
                Available after the database is initialized with demo seeding
                enabled.
              </small>
            </div>
          )}
        </div>
        <Link className="back-home" href="/">
          Back to TradeSphere
        </Link>
      </section>
    </main>
  );
}
