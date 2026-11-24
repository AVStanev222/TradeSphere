"use client";
import Link from "next/link";
import { usePathname, useRouter } from "next/navigation";
import { useEffect, useState } from "react";
import {
  ChartNoAxesCombined,
  LayoutDashboard,
  Wallet,
  ArrowLeftRight,
  UserRound,
  ShieldCheck,
  Menu,
  LogOut,
  X,
  FlaskConical,
  Settings2,
  Shapes,
  Users,
} from "lucide-react";
import { toast } from "sonner";
import { useAuth } from "./auth-provider";
import { ErrorState, Loading, Logo } from "./common";
import { Button } from "./ui/button";
const navigation = [
  { href: "/dashboard", label: "Overview", icon: LayoutDashboard },
  { href: "/assets", label: "Markets", icon: ChartNoAxesCombined },
  { href: "/portfolio", label: "Portfolio", icon: Wallet },
  { href: "/transactions", label: "Transactions", icon: ArrowLeftRight },
];
const admin = [
  { href: "/admin", label: "Admin overview", icon: ShieldCheck },
  { href: "/admin/assets", label: "Manage assets", icon: Settings2 },
  { href: "/admin/categories", label: "Categories", icon: Shapes },
  { href: "/admin/users", label: "Users", icon: Users },
];
export function AppShell({ children }: { children: React.ReactNode }) {
  const { user, loading, error, refresh, logout } = useAuth(),
    router = useRouter(),
    path = usePathname();
  const [open, setOpen] = useState(false);
  useEffect(() => {
    if (!loading && !user && !error) router.replace("/login");
  }, [loading, user, error, router]);
  useEffect(() => setOpen(false), [path]);
  if (loading) return <Loading />;
  if (error)
    return (
      <main className="standalone-state">
        <Logo />
        <ErrorState message={error} retry={refresh} />
        <Button asChild variant="secondary">
          <Link href="/login">Go to sign in</Link>
        </Button>
      </main>
    );
  if (!user) return <Loading />;
  if (path.startsWith("/admin") && user.role !== "Admin")
    return (
      <main className="standalone-state">
        <ErrorState message="This area requires an administrator account." />
        <Button asChild>
          <Link href="/dashboard">Back to overview</Link>
        </Button>
      </main>
    );
  const links = (items: typeof navigation) =>
    items.map(({ href, label, icon: Icon }) => (
      <Link
        key={href}
        href={href}
        aria-current={path === href ? "page" : undefined}
        className={`nav-link ${path === href || (href === "/assets" && path.startsWith("/assets/")) ? "active" : ""}`}
      >
        <Icon size={19} />
        {label}
      </Link>
    ));
  return (
    <div className="app-shell">
      {open && (
        <button
          className="sidebar-backdrop"
          onClick={() => setOpen(false)}
          aria-label="Close navigation"
        />
      )}
      <aside className={`sidebar ${open ? "is-open" : ""}`}>
        <div className="sidebar-brand">
          <Logo />
          <button
            className="mobile-only icon-button"
            aria-label="Close navigation"
            onClick={() => setOpen(false)}
          >
            <X />
          </button>
        </div>
        <div className="workspace-label">WORKSPACE</div>
        <nav aria-label="Main navigation">{links(navigation)}</nav>
        {user.role === "Admin" && (
          <>
            <div className="workspace-label">ADMINISTRATION</div>
            <nav aria-label="Admin navigation">{links(admin)}</nav>
          </>
        )}
        <div className="sidebar-bottom">
          <div className="simulation-note">
            <FlaskConical size={19} />
            <strong>A space to practice.</strong>
            <p>Virtual money. Real experience.</p>
            <span>Simulation mode</span>
          </div>
          <Link
            href="/profile"
            className={`nav-link ${path === "/profile" ? "active" : ""}`}
          >
            <UserRound size={19} />
            My profile
          </Link>
          <button
            className="nav-link logout"
            onClick={async () => {
              try {
                await logout();
                router.push("/login");
              } catch (e) {
                toast.error((e as Error).message);
              }
            }}
          >
            <LogOut size={18} />
            Sign out
          </button>
        </div>
      </aside>
      <div className="workspace">
        <header className="topbar">
          <div className="flex-row">
            <button
              className="mobile-only icon-button"
              onClick={() => setOpen(true)}
              aria-label="Open navigation"
            >
              <Menu />
            </button>
            <span className="breadcrumb">
              Workspace <span>/</span>{" "}
              {path.startsWith("/admin")
                ? "Administration"
                : path.split("/")[1]}
            </span>
          </div>
          <div className="flex-row">
            <span className="simulation-pill">
              <FlaskConical size={14} />
              Paper trading
            </span>
            <Link
              href="/profile"
              className="user-avatar"
              aria-label="Your profile"
            >
              {user.fullName
                .split(" ")
                .map((s) => s[0])
                .slice(0, 2)
                .join("")}
            </Link>
          </div>
        </header>
        <main className="main-content">{children}</main>
        <footer className="app-footer">
          <span>© {new Date().getFullYear()} TradeSphere</span>
          <span>All balances and trades are simulated.</span>
        </footer>
      </div>
    </div>
  );
}
