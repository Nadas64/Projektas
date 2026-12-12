import { useEffect, useState } from 'react'
import { Link, useNavigate, useParams } from 'react-router-dom'
import {
  createPriceAlert,
  deletePriceAlert,
  getPortfolio,
  getPriceAlerts,
  getQuote,
  getWatchlist,
  trade,
  type AlertDirection,
  type PortfolioData,
  type PriceAlert,
  type WatchlistData,
  toggleWatchlist
} from '../../api'
import Header from '../../components/Header'
import CompanyNews from '../../components/CompanyNews'
import PriceAlertModal from '../../components/PriceAlertModal'
import './StockChart.css'

const CONTAINER_ID = 'tradingview-chart'
const WIDTH = 800
const HEIGHT = 500
const POLL_MS = 10000

export default function StockChart() {
  const { symbol } = useParams()
  const navigate = useNavigate()
  const [price, setPrice] = useState<number | null>(null)
  const [portfolio, setPortfolio] = useState<PortfolioData | null>(null)
  const [isBuy, setIsBuy] = useState<boolean>(true)
  const [watchlist, setWatchlist] = useState<WatchlistData | null>(null)
  const [portfolioLoading, setPortfolioLoading] = useState(true)
  const [showAlerts, setShowAlerts] = useState(false)
  const [alerts, setAlerts] = useState<PriceAlert[] | null>(null)
  const [alertsLoading, setAlertsLoading] = useState(false)
  const [alertsError, setAlertsError] = useState('')
  const isLoggedIn = portfolio !== null
  const held = portfolio?.holdings.find((h) => h.symbol === symbol)?.quantity ?? 0
  const [quantity, setQuantity] = useState("1")
  const [error, setError] = useState('')
  const text = buttonText();
  const isError = !text.startsWith(isBuy ? "Buy" : "Sell");
  const isWatchlisted =
    watchlist ? watchlist.some(item => item.symbol === symbol) : false;

  useEffect(() => {
    getPortfolio()
      .then(setPortfolio)
      .catch(() => setPortfolio(null))
      .finally(() => setPortfolioLoading(false));
    getWatchlist()
      .then(setWatchlist)
      .catch(() => setWatchlist(null));
  }, []);

  useEffect(() => {
    if (!symbol || !isLoggedIn) {
      setAlerts(null);
      setAlertsError('');
      setAlertsLoading(false);
      return;
    }

    let cancelled = false;
    setAlerts(null);
    setAlertsLoading(true);
    setAlertsError('');

    getPriceAlerts(symbol)
      .then((data) => {
        if (!cancelled) setAlerts(data);
      })
      .catch((e) => {
        if (!cancelled) {
          setAlerts(null);
          setAlertsError((e as Error).message);
        }
      })
      .finally(() => {
        if (!cancelled) setAlertsLoading(false);
      });

    return () => {
      cancelled = true;
    };
  }, [symbol, isLoggedIn]);

  useEffect(() => {
    setShowAlerts(false);
  }, [symbol]);

  useEffect(() => {
    if (!symbol) return

    const container = document.getElementById(CONTAINER_ID)
    if (container) container.innerHTML = ''

    const script = document.createElement('script')
    script.src = 'https://s3.tradingview.com/tv.js'
    script.onload = () => {
      new (window as any).TradingView.widget({
        width: WIDTH,
        height: HEIGHT,
        symbol,
        allow_symbol_change: false,
        container_id: CONTAINER_ID,
        theme: 'dark',
        backgroundColor: '#0a1128',
        gridColor: '#1f3a66',
      })
    }
    document.body.appendChild(script)
    return () => {
      script.remove()
    }
  }, [symbol])

  useEffect(() => {
    if (!symbol) return

    const poll = async () => {
      try {
        const data = await getQuote(symbol)
        setPrice(data?.current ?? null)
      } catch {
        console.error("Failed to fetch quote:", error)
        setPrice(null)
      }
    }

    poll()
    const id = setInterval(poll, POLL_MS)
    return () => clearInterval(id)
  }, [symbol])

  async function handleTrade(type: 'BUY' | 'SELL') {
    if (!portfolio) {
      navigate('/login')
      return
    }
    if (!symbol || isError) return
    try {
      setPortfolio(await trade(symbol, type, Number(quantity)))
      setError('')
    } catch (e) {
      setError((e as Error).message)
    }
  }

  function maxShares() {
    if(isBuy) {
      return purchasableShares()
    }
    if(!isBuy)
      return held
  }

  function purchasableShares() {
    if(portfolio && price)
      return Math.floor(portfolio.buyingPower / price)
    else
      return 0;
  }

  function increaseQuantity(count: number, percent: number) {
    if(isBuy) {
      if(count == 0)
        setQuantity(String(purchasableShares()))
      else
        setQuantity(String(count + Number(quantity)))
    } else {
      if(held) {
        setQuantity(String(Math.ceil(held * percent)))
      }
    }
  }

  function buttonText() {
    if(Number(quantity) <= 0)
      return "Quantity must be positive number"
    if(!price)
      return "Error while loading price"
    if(!portfolio)
      return "Login to be able to trade"

    let totalOrderValue = (Number(quantity) * price)

    if(isBuy && totalOrderValue > portfolio.buyingPower)
      return "Insufficient funds"

    if(!isBuy && held == 0)
      return "You don't own any shares"
    if(!isBuy && Number(quantity) > held)
      return "Don't have enough shares to sell"
    return `${isBuy ? "Buy" : "Sell"} • $${(totalOrderValue.toFixed(2))}`
  }

  function onWatchlistButtonClick() {
    if (portfolioLoading) return
    if (!portfolio) {
      navigate('/login')
      return
    }
    toggleWatchlist(symbol!, !isWatchlisted)
      .then(setWatchlist)
      .catch(() => setWatchlist(null));
  }

  async function handleCreateAlert(targetPrice: number, direction: AlertDirection) {
    if (!symbol) return;
    try {
      setAlertsError('');
      setAlerts(await createPriceAlert(symbol, targetPrice, direction));
    } catch (e) {
      setAlertsError((e as Error).message);
      throw e;
    }
  }

  async function handleDeleteAlert(id: number) {
    try {
      setAlertsError('');
      setAlerts(await deletePriceAlert(id));
    } catch (e) {
      setAlertsError((e as Error).message);
      throw e;
    }
  }

  return (
    <>
      <Header />
      <div
        style={{
          margin: '10px 0 0 0',
          minHeight: '100vh',
          display: 'flex',
          flexDirection: 'column',
          alignItems: 'center',
          justifyContent: 'center',
        }}
      >
        <div className="flex">
          <div id={CONTAINER_ID} style={{ width: WIDTH, height: HEIGHT }} />
          <div className='trade-container'>
            <button
              className={isWatchlisted ? "watchlist-button active" : "watchlist-button inactive"}
              onClick={onWatchlistButtonClick}
            >{isWatchlisted ? '★ In Watchlist' : '☆ Add to Watchlist'} </button>
            <button
              className="alert-button"
              onClick={() => setShowAlerts(true)}
            >🔔 {alerts && alerts.length > 0 ? `Price Alerts (${alerts.length})` : 'Set Price Alert'}</button>
            <Link className="compare-button" to={`/compare/${symbol}`}>⇄ Compare Stock</Link>
            <div className="trade-rows">
              <div className="text">Current Price</div>
              <div className="text">{price != null ? `$${price.toFixed(2)}` : 'loading...'}</div>
            </div>
            <div className="trade-rows">
              <div className="text">Holding</div>
              <div className="text">{held} shares</div>
            </div>
            <div className="trade-rows">
              <div className="text">Cash</div>
              <div className="text">{portfolio ? `$${portfolio.buyingPower.toFixed(2)}` : '–'}</div>
            </div>
            <div className="trade-toggle">
              <button
                type="button" className={isBuy ? "active buy" : ""} onClick={() => setIsBuy(true)}>
                Buy
              </button>
              <button
                type="button" className={!isBuy ? "active sell" : ""} onClick={() => setIsBuy(false)}>
                Sell
              </button>
            </div>
            <div className="small-text-row">
              <div className="text">Number of Shares</div>
              <div className="small-text">Max: {maxShares()} shares</div>
            </div>
            <input className='trade-input' min="1" value={quantity} type="number" onChange={(e) => setQuantity(e.target.value)} />
            <div className="button-row">
              <button className="quantity-buttons" onClick={() => increaseQuantity(1, 0.25)}>{isBuy ? "+1" : "25%"}</button>
              <button className="quantity-buttons" onClick={() => increaseQuantity(5, 0.5)}>{isBuy ? "+5" : "50%"}</button>
              <button className="quantity-buttons" onClick={() => increaseQuantity(0, 1)}>MAX</button>
            </div>
            <button className={`${isBuy ? 'buy-button' : 'sell-button'} ${isError ? 'small-text-button' : ''}`}
             onClick={() => handleTrade(isBuy ? 'BUY' : 'SELL')}>
              {buttonText()}</button>
             {error && <p className="error">{error}</p>}
          </div>
        </div>

        {showAlerts && symbol && (
          <PriceAlertModal
            symbol={symbol}
            currentPrice={price}
            alerts={alerts}
            loading={alertsLoading}
            error={alertsError}
            isLoggedIn={isLoggedIn}
            authLoading={portfolioLoading}
            onClose={() => setShowAlerts(false)}
            onCreate={handleCreateAlert}
            onDelete={handleDeleteAlert}
          />
        )}

        {symbol && <CompanyNews symbol={symbol} />}
      </div>
    </>
  )
}
