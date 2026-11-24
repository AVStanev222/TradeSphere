export type User = {
  id: string;
  email: string;
  fullName: string;
  role: "Admin" | "User";
  isActive: boolean;
  createdAt: string;
};
export type Asset = {
  id: number;
  symbol: string;
  name: string;
  description: string;
  currentPrice: number;
  categoryId: number;
  category: string;
  createdAt: string;
  priceSource: string;
  priceUpdatedAt: string | null;
  liveProvider: string | null;
};
export type Category = { id: number; name: string; description: string };
export type Holding = {
  assetId: number;
  symbol: string;
  name: string;
  category: string;
  quantity: number;
  averagePurchasePrice: number;
  currentPrice: number;
  value: number;
  costBasis: number;
  profitLoss: number;
};
export type Portfolio = {
  walletBalance: number;
  portfolioValue: number;
  totalEquity: number;
  costBasis: number;
  profitLoss: number;
  holdings: Holding[];
};
export type Transaction = {
  id: number;
  assetId: number;
  symbol: string;
  assetName: string;
  type: "Buy" | "Sell";
  quantity: number;
  unitPrice: number;
  totalAmount: number;
  createdAt: string;
};
export type Page<T> = {
  items: T[];
  totalCount: number;
  page: number;
  pageSize: number;
  totalPages: number;
};
export type Activity = { date: string; buyVolume: number; sellVolume: number };
export type AdminStats = {
  users: number;
  assets: number;
  categories: number;
  transactions: number;
  virtualVolume: number;
};

export type MarketQuote = {
  symbol: string;
  price: number;
  source: string;
  retrievedAt: string;
  marketTimestamp: string | null;
  isMarketOpen: boolean | null;
  refreshSeconds: number;
  isLive: boolean;
};
export type MarketCandle = {
  time: number;
  open: number;
  high: number;
  low: number;
  close: number;
  volume: number;
};
export type MarketHistory = {
  symbol: string;
  source: string;
  range: string;
  retrievedAt: string;
  candles: MarketCandle[];
};
