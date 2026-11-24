import Link from "next/link";
import {
  ChartNoAxesCombined,
  ShieldCheck,
  Wallet,
  FlaskConical,
  Check,
  Layers3,
  Sparkles,
} from "lucide-react";
import { Logo } from "@/components/common";
import { Button } from "@/components/ui/button";
export default function Home() {
  return (
    <div className="landing">
      <header className="landing-nav">
        <Logo />
        <nav aria-label="Public navigation">
          <a href="#experience">The experience</a>
          <a href="#how-it-works">How it works</a>
        </nav>
        <div className="flex-row">
          <Button asChild variant="ghost">
            <Link href="/login">Sign in</Link>
          </Button>
          <Button asChild size="sm">
            <Link href="/register">Get started</Link>
          </Button>
        </div>
      </header>
      <main>
        <section className="hero">
          <div className="hero-copy">
            <div className="eyebrow">
              <span className="eyebrow-line" />
              THE MARKET IS YOUR CLASSROOM
            </div>
            <h1>
              Your next move.
              <br />
              <span>A world of</span>
              <br />
              <span className="accent">possibility.</span>
            </h1>
            <p>
              Find your footing in the markets. Explore assets, build a
              portfolio, and trade with confidence — using virtual money.
            </p>
            <div className="hero-actions">
              <Button asChild>
                <Link href="/register">Start your trading journey</Link>
              </Button>
              <Button asChild variant="secondary">
                <Link href="/login">Explore your workspace</Link>
              </Button>
            </div>
            <div className="hero-assurances">
              <span>
                <Check size={15} />
                No real money
              </span>
              <span>
                <Check size={15} />
                No experience needed
              </span>
              <span>
                <Check size={15} />
                Your pace
              </span>
            </div>
          </div>
          <div
            className="hero-art"
            aria-label="An abstract sphere representing connected markets"
          >
            <div className="orbit orbit-one" />
            <div className="orbit orbit-two" />
            <div className="sphere">
              <div className="sphere-grid" />
              <Layers3 className="sphere-logo" size={92} strokeWidth={1} />
            </div>
            <div className="orbit-label label-stocks">
              <span className="orbit-symbol">S</span>
              <div>
                <strong>Stocks</strong>
                <small>Own a piece of possibility</small>
              </div>
            </div>
            <div className="orbit-label label-crypto">
              <span className="orbit-symbol crypto">₿</span>
              <div>
                <strong>Crypto</strong>
                <small>Explore a new frontier</small>
              </div>
            </div>
            <div className="orbit-label label-etfs">
              <span className="orbit-symbol etf">E</span>
              <div>
                <strong>ETFs</strong>
                <small>Broaden your perspective</small>
              </div>
            </div>
            <div className="art-caption">
              <span />
              ONE WORKSPACE. ENDLESS POTENTIAL.
            </div>
          </div>
        </section>
        <div className="landing-strip">
          <span>CURIOUS MINDS. CONFIDENT MOVES.</span>
          <div>
            <FlaskConical size={18} />
            100% simulated trading
          </div>
          <div>
            <ShieldCheck size={18} />A safe space to learn
          </div>
          <div>
            <Wallet size={18} />
            Your own virtual wallet
          </div>
        </div>
        <section className="feature-section" id="experience">
          <div className="section-intro">
            <div>
              <div className="eyebrow">BUILT FOR YOUR GROWTH</div>
              <h2>
                See the bigger picture.
                <br />
                <span className="muted">Make your own moves.</span>
              </h2>
            </div>
            <p className="muted">
              Everything you need to go from market-curious to
              portfolio-confident, in one considered workspace.
            </p>
          </div>
          <div className="feature-grid">
            {[
              {
                icon: ChartNoAxesCombined,
                title: "A market to explore",
                text: "Discover stocks, crypto, and ETFs. Search, compare prices, and find the assets that interest you.",
              },
              {
                icon: Wallet,
                title: "A portfolio that’s yours",
                text: "Put your virtual balance to work. See your holdings, allocation, and unrealized gains in one clear view.",
              },
              {
                icon: ShieldCheck,
                title: "Room to learn",
                text: "Practice buying and selling without financial risk. Every transaction is recorded so you can follow your decisions.",
              },
            ].map(({ icon: Icon, title, text }) => (
              <article className="feature-card" key={title}>
                <span className="feature-icon">
                  <Icon size={25} />
                </span>
                <h3>{title}</h3>
                <p>{text}</p>
              </article>
            ))}
          </div>
        </section>
        <section className="getting-started" id="how-it-works">
          <div>
            <div className="eyebrow">
              <Sparkles size={15} /> A FRESH PERSPECTIVE
            </div>
            <h2>
              A little curiosity.
              <br />
              Your first investment.
            </h2>
            <p className="muted">
              Create an account, receive your starting virtual balance, and
              choose your first asset. Your workspace keeps track of the rest.
            </p>
            <Button asChild>
              <Link href="/register">Create a free account</Link>
            </Button>
          </div>
          <div className="steps">
            {[
              [
                "Create your account",
                "A personal workspace, ready when you are.",
              ],
              [
                "Find your opportunity",
                "Browse a curated market of simulated assets.",
              ],
              [
                "Build your perspective",
                "Trade, track, and learn with every decision.",
              ],
            ].map(([title, text]) => (
              <div className="step" key={title}>
                <span>
                  <Check size={19} />
                </span>
                <div>
                  <h3>{title}</h3>
                  <p className="muted">{text}</p>
                </div>
              </div>
            ))}
          </div>
        </section>
      </main>
      <footer className="landing-footer">
        <Logo />
        <p>A simulated trading platform. All money is virtual.</p>
        <span>Built for learning.</span>
      </footer>
    </div>
  );
}
