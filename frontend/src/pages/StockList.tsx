import { useNavigate } from 'react-router-dom'
import { STOCKS } from '../stocks'

type StockListProps = {
  // called with the clicked symbol; defaults to opening that stock's page
  onSelect?: (symbol: string) => void
  // symbol to leave out of the list
  exclude?: string
}

export default function StockList({ onSelect, exclude }: StockListProps) {
  const navigate = useNavigate()
  const select = onSelect ?? ((symbol: string) => navigate(`/${symbol}`))

  return (
    <div className="stock-grid">
      {STOCKS.filter((symbol) => symbol !== exclude).map((symbol) => (
        <button
          key={symbol}
          className="stock-tile"
          onClick={() => select(symbol)}
        >
          {symbol}
        </button>
      ))}
    </div>
  )
}
