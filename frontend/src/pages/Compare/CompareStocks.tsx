import { useState } from 'react'
import { Link, useNavigate, useParams } from 'react-router-dom'
import Header from '../../components/Header'
import CompareStockModal from '../../components/CompareStockModal'
import ComparisonCard from './ComparisonCard'
import './CompareStocks.css'

// Route: /compare/:symbol/:other?
// :symbol is the stock the comparison started from (left), :other is the one picked to compare against (right).
export default function CompareStocks() {
  const params = useParams()
  const navigate = useNavigate()
  const [showPicker, setShowPicker] = useState(false)
  const symbol = params.symbol?.toUpperCase() ?? ''
  const other = params.other?.toUpperCase()
  const comparedWith = other && other !== symbol ? other : null

  function handleSelect(chosen: string) {
    setShowPicker(false)
    // replace, so "back" returns to the stock page instead of stepping through every pick
    navigate(`/compare/${symbol}/${chosen.toUpperCase()}`, { replace: true })
  }

  return (
    <>
      <Header />
      <div className="compare-page">
        <div className="compare-top">
          <h1 className="compare-title">Compare stocks</h1>
          <Link className="compare-back" to={`/${symbol}`}>← Back to {symbol}</Link>
        </div>

        <div className="compare-columns">
          <div className="compare-column">
            <ComparisonCard symbol={symbol} />
          </div>

          <div className="compare-vs" aria-hidden="true">VS</div>

          {comparedWith ? (
            <div className="compare-column">
              <ComparisonCard symbol={comparedWith} />
              <button
                type="button"
                className="compare-choose-button secondary"
                onClick={() => setShowPicker(true)}
              >
                Choose other stock
              </button>
            </div>
          ) : (
            <div className="compare-placeholder">
              <span className="compare-placeholder-icon" aria-hidden="true">⇄</span>
              <p>Pick a stock to compare with {symbol}</p>
              <button
                type="button"
                className="compare-choose-button"
                onClick={() => setShowPicker(true)}
              >
                Choose other stock
              </button>
            </div>
          )}
        </div>
      </div>

      {showPicker && (
        <CompareStockModal
          baseSymbol={symbol}
          onSelect={handleSelect}
          onClose={() => setShowPicker(false)}
        />
      )}
    </>
  )
}
