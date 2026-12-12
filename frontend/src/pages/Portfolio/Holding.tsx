import { type HoldingData } from "../../api";

type HoldingProps = {
  holding: HoldingData;
};

export default function Holding({holding} : HoldingProps) {
  const currentPrice = holding.quantity > 0 ? holding.currentValue / holding.quantity : 0;

  return (
    <div className="holding-column-names-values">
      <p className="name">{holding.symbol}</p>
      <p className="name">{holding.companyName || holding.symbol}</p>
      <p className="name">{holding.quantity}</p>
      <p className="name">${holding.averageBuyPrice.toFixed(2)}</p>
      <p className="name">${currentPrice.toFixed(2)}</p>
      <p className={`name ${holding.gainPercent >= 0 ? "green" : "red"}`}>
        {holding.gainPercent >= 0 ? "+" : "-"}{Math.abs(holding.gainPercent).toFixed(2)}%
      </p>
      <p className={`name ${holding.gainDollars >= 0 ? "green" : "red"}`}>
        {holding.gainDollars >= 0 ? "+" : "-"}${Math.abs(holding.gainDollars).toFixed(2)}
      </p>
    </div>
  )
}