import { useEffect } from "react";
import SearchBox from "./SearchBox";
import StockList from "../pages/StockList";
import "./CompareStockModal.css";

type CompareStockModalProps = {
  // the stock the comparison started from; it is hidden from the choices
  baseSymbol: string;
  onSelect: (symbol: string) => void;
  onClose: () => void;
};

export default function CompareStockModal({ baseSymbol, onSelect, onClose }: CompareStockModalProps) {
  useEffect(() => {
    function handleKeyDown(event: KeyboardEvent) {
      if (event.key === "Escape") onClose();
    }

    document.addEventListener("keydown", handleKeyDown);
    return () => document.removeEventListener("keydown", handleKeyDown);
  }, [onClose]);

  return (
    <div
      className="compare-modal-overlay"
      onMouseDown={(event) => {
        if (event.target === event.currentTarget) onClose();
      }}
    >
      <div
        className="compare-modal"
        role="dialog"
        aria-modal="true"
        aria-labelledby="compare-modal-title"
      >
        <div className="compare-modal-header">
          <h2 className="compare-modal-title" id="compare-modal-title">
            Compare {baseSymbol} with...
          </h2>
          <button
            type="button"
            className="compare-modal-close"
            onClick={onClose}
            aria-label="Close stock picker"
          >
            ✕
          </button>
        </div>

        <SearchBox onSelect={onSelect} exclude={baseSymbol} autoFocus />

        <div className="compare-modal-subtitle">Featured stocks</div>
        <div className="compare-modal-list">
          <StockList onSelect={onSelect} exclude={baseSymbol} />
        </div>
      </div>
    </div>
  );
}
