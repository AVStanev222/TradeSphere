"use client";
import { useState } from "react";
import { toast } from "sonner";
import { ShieldCheck, FlaskConical, Loader2 } from "lucide-react";
import { useAuth } from "@/components/auth-provider";
import { api } from "@/lib/api";
import type { User } from "@/lib/types";
import { date } from "@/lib/utils";
import { PageHeading } from "@/components/common";
import { Button } from "@/components/ui/button";
export default function Profile() {
  const { user, setUser } = useAuth(),
    [busy, setBusy] = useState(false),
    [error, setError] = useState("");
  async function save(e: React.FormEvent<HTMLFormElement>) {
    e.preventDefault();
    setBusy(true);
    setError("");
    try {
      setUser(
        await api<User>("/auth/profile", {
          method: "PUT",
          body: JSON.stringify({
            fullName: new FormData(e.currentTarget).get("fullName"),
          }),
        }),
      );
      toast.success("Profile updated.");
    } catch (e) {
      setError((e as Error).message);
    } finally {
      setBusy(false);
    }
  }
  if (!user) return null;
  return (
    <>
      <PageHeading
        eyebrow="YOUR PERSONAL SPACE"
        title="My profile."
        description="A few details that make this workspace yours."
      />
      <div className="profile-grid">
        <section className="panel profile-form">
          <h2>Personal information</h2>
          <p className="muted">Update how your name appears in TradeSphere.</p>
          <form onSubmit={save}>
            <label>
              Full name
              <input
                name="fullName"
                defaultValue={user.fullName}
                minLength={2}
                maxLength={100}
                required
                autoComplete="name"
              />
            </label>
            <label>
              Email address
              <input value={user.email} readOnly className="read-only" />
              <small>Your email is your account identifier.</small>
            </label>
            {error && (
              <p className="form-error" role="alert">
                {error}
              </p>
            )}
            <Button disabled={busy}>
              {busy && <Loader2 className="spin" size={16} />}Save changes
            </Button>
          </form>
        </section>
        <section className="panel account-details">
          <span className="feature-icon">
            <ShieldCheck size={26} />
          </span>
          <h2>Your account</h2>
          <div className="detail-list">
            <div>
              <span>Account role</span>
              <strong>{user.role}</strong>
            </div>
            <div>
              <span>Member since</span>
              <strong>{date(user.createdAt)}</strong>
            </div>
            <div>
              <span>Status</span>
              <span className="category-badge">Active</span>
            </div>
          </div>
          <div className="info-note">
            <FlaskConical size={18} />
            <p>Your wallet holds virtual funds for simulated trading.</p>
          </div>
        </section>
      </div>
    </>
  );
}
