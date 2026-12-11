import { useEffect, useState, type ReactNode } from 'react'
import { Link } from 'react-router-dom'
import { getComparisonData, type StockComparisonData } from '../../api'

type Status = 'loading' | 'ready' | 'not-found' | 'error'

type Row = {
  label: string
  hint: string
  render: (data: StockComparisonData) => ReactNode
}

const DASH = '—'
const usd = new Intl.NumberFormat('en-US', { style: 'currency', currency: 'USD' })
const twoDecimals = new Intl.NumberFormat('en-US', { minimumFractionDigits: 2, maximumFractionDigits: 2 })

const money = (value: number | null) => (value == null ? DASH : usd.format(value))
const ratio = (value: number | null) => (value == null ? DASH : twoDecimals.format(value))
const percent = (value: number | null) => (value == null ? DASH : `${twoDecimals.format(value)}%`)

function signedPercent(value: number | null) {
  if (value == null) return DASH
  const className = value > 0 ? 'positive' : value < 0 ? 'negative' : undefined
  return <span className={className}>{value > 0 ? '+' : ''}{twoDecimals.format(value)}%</span>
}

function priceRange(low: number | null, high: number | null) {
  return low == null || high == null ? DASH : `${usd.format(low)} – ${usd.format(high)}`
}

// Finnhub reports market cap in millions of USD
function marketCap(millions: number | null) {
  if (millions == null) return DASH
  if (millions >= 1_000_000) return `$${(millions / 1_000_000).toFixed(2)}T`
  if (millions >= 1_000) return `$${(millions / 1_000).toFixed(2)}B`
  return `$${millions.toFixed(2)}M`
}

// Finnhub reports volume in millions of shares
const volume = (millions: number | null) => (millions == null ? DASH : `${twoDecimals.format(millions)}M`)

// Both cards render the same rows in the same order, so they line up side by side.
const SECTIONS: { title: string; rows: Row[] }[] = [
  {
    title: 'Price',
    rows: [
      { label: 'Price', hint: 'Latest trade price', render: (d) => money(d.price) },
      { label: 'Today', hint: 'Change since the previous close', render: (d) => signedPercent(d.changePercent) },
      { label: '52-week range', hint: 'Lowest and highest price over the last year', render: (d) => priceRange(d.fiftyTwoWeekLow, d.fiftyTwoWeekHigh) },
      { label: '52-week return', hint: 'Price change over the last year', render: (d) => signedPercent(d.fiftyTwoWeekReturn) },
    ],
  },
  {
    title: 'Valuation',
    rows: [
      { label: 'Market cap', hint: 'Total value of all shares', render: (d) => marketCap(d.marketCapitalization) },
      { label: 'P/E (TTM)', hint: 'Price divided by earnings per share over the last 12 months', render: (d) => ratio(d.peRatio) },
      { label: 'EPS (TTM)', hint: 'Earnings per share over the last 12 months', render: (d) => money(d.eps) },
      { label: 'Price / Book', hint: 'Price divided by book value per share', render: (d) => ratio(d.priceToBook) },
      { label: 'Dividend yield', hint: 'Yearly dividend as a percentage of the price', render: (d) => percent(d.dividendYield) },
    ],
  },
  {
    title: 'Profitability',
    rows: [
      { label: 'Net profit margin', hint: 'Share of revenue kept as profit over the last 12 months', render: (d) => percent(d.netProfitMargin) },
      { label: 'Return on equity', hint: 'Profit relative to shareholder equity over the last 12 months', render: (d) => percent(d.returnOnEquity) },
      { label: 'Revenue growth', hint: 'Revenue over the last 12 months compared with a year before', render: (d) => signedPercent(d.revenueGrowth) },
    ],
  },
  {
    title: 'Risk & trading',
    rows: [
      { label: 'Beta', hint: 'Volatility relative to the market (1 = moves with the market)', render: (d) => ratio(d.beta) },
      { label: 'Debt / Equity', hint: 'Total debt divided by shareholder equity', render: (d) => ratio(d.debtToEquity) },
      { label: 'Avg volume (10d)', hint: 'Average shares traded per day over the last 10 days', render: (d) => volume(d.averageVolume) },
    ],
  },
]

export default function ComparisonCard({ symbol }: { symbol: string }) {
  const [data, setData] = useState<StockComparisonData | null>(null)
  const [status, setStatus] = useState<Status>('loading')
  const [logoFailed, setLogoFailed] = useState(false)

  useEffect(() => {
    let cancelled = false
    setData(null)
    setStatus('loading')
    setLogoFailed(false)

    getComparisonData(symbol)
      .then((result) => {
        if (cancelled) return
        setData(result)
        setStatus(result ? 'ready' : 'not-found')
      })
      .catch((e) => {
        if (cancelled) return
        console.error(`Failed to load comparison data for ${symbol}`, e)
        setStatus('error')
      })

    return () => {
      cancelled = true
    }
  }, [symbol])

  const subtitle = [data?.industry, data?.exchange].filter(Boolean).join(' · ')

  return (
    <div className="compare-card">
      <div className="compare-card-header">
        <div className="compare-logo">
          {data?.logo && !logoFailed
            ? <img src={data.logo} alt="" onError={() => setLogoFailed(true)} />
            : <span>{symbol.charAt(0)}</span>}
        </div>
        <div className="compare-identity">
          <Link className="compare-symbol" to={`/${symbol}`} title={`Open ${symbol}`}>{symbol}</Link>
          <span className="compare-company">
            {data?.companyName ?? (status === 'loading' ? 'Loading...' : DASH)}
          </span>
          <span className="compare-subtitle">{subtitle || ' '}</span>
        </div>
      </div>

      {status === 'not-found' && (
        <p className="compare-message">No market data found for {symbol}.</p>
      )}
      {status === 'error' && (
        <p className="compare-message error">Could not load data for {symbol}. Try again later.</p>
      )}
      {(status === 'loading' || status === 'ready') && SECTIONS.map((section) => (
        <section key={section.title} className="compare-section">
          <h3 className="compare-section-title">{section.title}</h3>
          {section.rows.map((row) => (
            <div key={row.label} className="compare-row">
              <span className="compare-label" title={row.hint}>{row.label}</span>
              <span className="compare-value">{data ? row.render(data) : '...'}</span>
            </div>
          ))}
        </section>
      ))}
    </div>
  )
}
