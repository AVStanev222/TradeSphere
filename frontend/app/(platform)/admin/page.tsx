"use client";
import Link from "next/link";
import { ShieldCheck, Settings2, Shapes, Users } from "lucide-react";
import { useResource } from "@/lib/use-resource";
import type { AdminStats } from "@/lib/types";
import { money, quantity } from "@/lib/utils";
import { PageHeading, ErrorState, Loading } from "@/components/common";
import { Button } from "@/components/ui/button";
export default function Admin() {
  const {
    data: s,
    error,
    loading,
    reload,
  } = useResource<AdminStats>("/admin/dashboard");
  if (loading) return <Loading />;
  if (error || !s) return <ErrorState message={error} retry={reload} />;
  return (
    <>
      <PageHeading
        eyebrow="ADMINISTRATION"
        title="A clear view of your platform."
        description="Manage the market, support your users, and keep the simulation running."
      />
      <div className="stat-grid">
        {[
          ["Registered users", s.users],
          ["Tradable assets", s.assets],
          ["Completed trades", s.transactions],
          ["Virtual trading volume", money(s.virtualVolume)],
        ].map(([label, value]) => (
          <div className="stat-card" key={label}>
            <div className="stat-label">
              {label}
              <ShieldCheck size={18} />
            </div>
            <div className="stat-value">
              {typeof value === "number" ? quantity(value) : value}
            </div>
            <small>Across the entire platform</small>
          </div>
        ))}
      </div>
      <div className="feature-grid">
        {[
          {
            href: "/admin/assets",
            title: "Asset management",
            description:
              "Create assets, set simulated prices, and update market information.",
            icon: Settings2,
          },
          {
            href: "/admin/categories",
            title: "Market categories",
            description: `Organize your marketplace across ${s.categories} categories.`,
            icon: Shapes,
          },
          {
            href: "/admin/users",
            title: "User management",
            description:
              "Review accounts, assign roles, and manage account access.",
            icon: Users,
          },
        ].map(({ href, title, description, icon: Icon }) => (
          <article className="panel admin-link-card" key={href}>
            <span className="feature-icon">
              <Icon size={24} />
            </span>
            <h2>{title}</h2>
            <p className="muted">{description}</p>
            <Button asChild variant="secondary">
              <Link href={href}>Open management</Link>
            </Button>
          </article>
        ))}
      </div>
    </>
  );
}
