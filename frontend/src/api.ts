const API_BASE = (import.meta.env.VITE_API_URL ?? "").replace(/\/$/, "");

function apiFetch(path: string, init?: RequestInit) {
  return fetch(`${API_BASE}${path}`, {
    credentials: "include",
    ...init,
  });
}

export type HoldingData = {
  symbol: string;
  companyName: string;
  quantity: number;
  averageBuyPrice: number;
  currentValue: number;
  gainPercent: number;
  gainDollars: number;
};
export type PortfolioData = {
  totalBalance: number;
  buyingPower: number;
  todaysGain: number;
  todaysGainPercent: number;
  totalGains: number;
  totalGainsPercent: number;
  holdings: HoldingData[];
};
export type WatchlistItem = {
  symbol: string,
  companyName: string,
}
export type WatchlistData = WatchlistItem[];

export type SymbolData = {
  description: string;
  displaySymbol: string;
  symbol: string;
  type: string;
};

export type SearchResultData = {
  count: number;
  result: SymbolData[];
};

export type QuoteData = {
  current: number;
  previousClose: number;
  updatedAt: string;
};

export type PortfolioHistoryPoint = { date: string; value: number };

export type TradeHistoryItem  = {
  id: number;
  symbol: string;
  companyName: string;
  type: "Buy" | "Sell";
  quantity: number;
  price: number;
  total: number;
  portfolioValueAfter: number | null;
  createdAt: string;
};

export type LeaderboardItem = {
  rank: number;
  user: string;
  accountValue: number;
  totalReturn: number;
  profitLoss: number;
};


export type NewsItemData = {
  headline: string;
  summary: string;
  source: string;
  url: string;
  datetime: number;
};

// Percent fields are already percentages (24.3 means 24.3%).
// marketCapitalization is in millions of USD, averageVolume in millions of shares.
export type StockComparisonData = {
  symbol: string;
  companyName: string | null;
  logo: string | null;
  industry: string | null;
  exchange: string | null;
  price: number | null;
  changePercent: number | null;
  marketCapitalization: number | null;
  fiftyTwoWeekHigh: number | null;
  fiftyTwoWeekLow: number | null;
  fiftyTwoWeekReturn: number | null;
  peRatio: number | null;
  eps: number | null;
  priceToBook: number | null;
  dividendYield: number | null;
  netProfitMargin: number | null;
  returnOnEquity: number | null;
  revenueGrowth: number | null;
  debtToEquity: number | null;
  beta: number | null;
  averageVolume: number | null;
};

export type AlertDirection = "Above" | "Below";

export type PriceAlert = {
  id: number;
  targetPrice: number;
  direction: AlertDirection;
  createdAt: string;
  triggeredAt: string | null;
};

// GET /api/portfolio -> Portfolio
export async function getPortfolio(): Promise<PortfolioData> {
  const res = await apiFetch("/api/portfolio");
  return res.json();
}

// POST /api/trade { symbol, type, quantity } -> new Portfolio
export async function trade(
  symbol: string,
  type: "BUY" | "SELL",
  quantity: number,
): Promise<PortfolioData> {
  const res = await apiFetch("/api/trade", {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify({ symbol, type, quantity }),
  });
  if (!res.ok) throw new Error(await res.text());
  return res.json();
}

// POST /api/auth/login | /api/auth/register { username, password }
export async function authenticate(
  mode: "login" | "register",
  username: string,
  password: string,
  email: string,
): Promise<void> {
  const res = await apiFetch(`/api/auth/${mode}`, {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify({ username, password, ...(email && { email })}),
  });
  if (!res.ok) throw new Error((await res.text()) || "Request failed");
}

// POST /api/auth/logout
export async function logout(): Promise<void> {
  await apiFetch("/api/auth/logout", { method: "POST" });
}

// GET /api/auth/me -> { username }, or null when not logged in
export async function getCurrentUser(): Promise<{ username: string } | null> {
  const res = await apiFetch("/api/auth/me");
  return res.ok ? res.json() : null;
}

// GET /api/portfolio/history -> PortfolioHistoryPoint[]
export async function getPortfolioHistory(): Promise<PortfolioHistoryPoint[]> {
  const res = await apiFetch("/api/portfolio/history");
  return res.json();
}

// GET /api/portfolio/trades -> TradeHistoryItem[], newest first
export async function getTradeHistory(): Promise<TradeHistoryItem[]> {
  const res = await apiFetch("/api/portfolio/trades");
  if (!res.ok) {
    throw new Error((await res.text()) || "Error loading trading history :(");
  }
  return res.json();
}

export async function getLeaderBoard(): Promise<LeaderboardItem[]> {
  const res = await apiFetch("/api/leaderboard");
  if (!res.ok) {
    throw new Error((await res.text()) || "Error loading leaderboard :(");
  }
  return res.json();
}

// GET /api/symbol/search?query=... -> SearchResultData
export async function searchSymbols(query: string): Promise<SearchResultData> {
  const res = await apiFetch(
    `/api/symbol/search?query=${encodeURIComponent(query)}`,
  );
  return res.json();
}

// GET /api/quote/{symbol} -> QuoteData, or null when no quote is available
export async function getQuote(symbol: string): Promise<QuoteData | null> {
  const res = await apiFetch(`/api/quote/${encodeURIComponent(symbol)}`);
  if (!res.ok || res.status === 204) return null;
  return res.json();
}

// GET /api/news/{symbol} -> NewsItemData[]
export async function getCompanyNews(symbol: string): Promise<NewsItemData[]> {
  const res = await apiFetch(`/api/news/${encodeURIComponent(symbol)}`);
  return res.ok ? res.json() : [];
}

// GET /api/compare/{symbol} -> StockComparisonData, or null when the symbol is unknown
export async function getComparisonData(symbol: string): Promise<StockComparisonData | null> {
  const res = await apiFetch(`/api/compare/${encodeURIComponent(symbol)}`);
  if (res.status === 404) return null;
  if (!res.ok) {
    throw new Error((await res.text()) || "Could not load comparison data.");
  }
  return res.json();
}

// GET /api/watchlist -> WatchlistData
export async function getWatchlist(): Promise<WatchlistData> {
  const res = await apiFetch("/api/watchlist");
  return res.json();
}

// POST or DELETE /api/watchlist/{symbol} -> WatchlistData
export async function toggleWatchlist(symbol: string, add: boolean) {
  const res = await apiFetch(
    `/api/watchlist/${symbol.toUpperCase()}`,
    { method: add ? "POST" : "DELETE" }
  );
  return res.json();
}

// GET /api/pricealert?symbol=AAPL -> PriceAlert[]
export async function getPriceAlerts(symbol: string): Promise<PriceAlert[]> {
  const res = await apiFetch(`/api/pricealert?symbol=${encodeURIComponent(symbol)}`);
  if (!res.ok) {
    throw new Error((await res.text()) || "Error loading price alerts :(");
  }
  return res.json();
}

// POST /api/pricealert { symbol, targetPrice, direction } -> updated PriceAlert[]
export async function createPriceAlert(
  symbol: string,
  targetPrice: number,
  direction: AlertDirection,
): Promise<PriceAlert[]> {
  const res = await apiFetch("/api/pricealert", {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify({ symbol, targetPrice, direction }),
  });
  if (!res.ok) {
    throw new Error((await res.text()) || "Could not create the price alert.");
  }
  return res.json();
}

// DELETE /api/pricealert/{id} -> updated PriceAlert[]
export async function deletePriceAlert(id: number): Promise<PriceAlert[]> {
  const res = await apiFetch(`/api/pricealert/${id}`, { method: "DELETE" });
  if (!res.ok) {
    throw new Error((await res.text()) || "Could not delete the price alert.");
  }
  return res.json();
}
