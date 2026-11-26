import { useEffect, useRef, useState, type FormEvent } from "react";
import { Link } from "react-router-dom";
import type { AlertDirection, PriceAlert } from "../api";
import "./PriceAlertModal.css";

type PriceAlertModalProps = {
  symbol: string;
  currentPrice: number | null;
  alerts: PriceAlert[] | null;
  loading: boolean;
  error: string;
  isLoggedIn: boolean;
  authLoading: boolean;
  onClose: () => void;
  onCreate: (targetPrice: number, direction: AlertDirection) => Promise<void>;
  onDelete: (id: number) => Promise<void>;
};

export default function PriceAlertModal({
  symbol,
  currentPrice,
  alerts,
  loading,
  error,
  isLoggedIn,
  authLoading,
  onClose,
  onCreate,
  onDelete,
}: PriceAlertModalProps) {
  const [targetPrice, setTargetPrice] = useState(
    currentPrice != null ? currentPrice.toFixed(2) : "",
  );
  const [direction, setDirection] = useState<AlertDirection>("Above");
  const [formError, setFormError] = useState("");
  const [isSubmitting, setIsSubmitting] = useState(false);
  const [deletingId, setDeletingId] = useState<number | null>(null);
  const inputRef = useRef<HTMLInputElement>(null);

  useEffect(() => {
    inputRef.current?.focus();
  }, []);

  useEffect(() => {
    function handleKeyDown(event: KeyboardEvent) {
      if (event.key === "Escape") onClose();
    }

    document.addEventListener("keydown", handleKeyDown);
    return () => document.removeEventListener("keydown", handleKeyDown);
  }, [onClose]);

  async function handleSubmit(event: FormEvent) {
    event.preventDefault();

    const parsed = Number(targetPrice);
    if (targetPrice.trim() === "") {
      setFormError("Enter a target price.");
      return;
    }
    if (!Number.isFinite(parsed)) {
      setFormError("Target price must be a number.");
      return;
    }
    if (parsed <= 0) {
      setFormError("Target price must be greater than zero.");
      return;
    }

    setFormError("");
    setIsSubmitting(true);
    try {
      await onCreate(parsed, direction);
    } catch {
    } finally {
      setIsSubmitting(false);
    }
  }

  async function handleDelete(id: number) {
    setDeletingId(id);
    try {
      await onDelete(id);
    } catch {
    } finally {
      setDeletingId(null);
    }
  }

  return (
    <div
      className="alert-modal-overlay"
      onMouseDown={(event) => {
        if (event.target === event.currentTarget) onClose();
      }}
    >
      <div
        className="alert-modal"
        role="dialog"
        aria-modal="true"
        aria-labelledby="price-alert-title"
      >
        <div className="alert-modal-header">
          <h2 className="alert-modal-title" id="price-alert-title">
            Price alerts — {symbol.toUpperCase()}
          </h2>
          <button
            type="button"
            className="alert-modal-close"
            onClick={onClose}
            aria-label="Close price alerts"
          >
            ✕
          </button>
        </div>

        {authLoading ? (
          <p className="alert-empty">Checking login...</p>
        ) : !isLoggedIn ? (
          <div className="alert-login">
            <p>Login to set price alerts.</p>
            <Link className="alert-login-link" to="/login" onClick={onClose}>
              Go to login
            </Link>
          </div>
        ) : (
          <>
            <form className="alert-form" onSubmit={handleSubmit}>
              <label className="alert-label" htmlFor="alert-target-price">
                Notify me when the price goes
              </label>

              <div className="alert-direction-toggle">
                <button
                  type="button"
                  className={direction === "Above" ? "active" : ""}
                  onClick={() => setDirection("Above")}
                >
                  ↑ Above
                </button>
                <button
                  type="button"
                  className={direction === "Below" ? "active" : ""}
                  onClick={() => setDirection("Below")}
                >
                  ↓ Below
                </button>
              </div>

              <input
                id="alert-target-price"
                ref={inputRef}
                className="alert-input"
                type="number"
                min="0.01"
                step="0.01"
                inputMode="decimal"
                placeholder="Target price"
                value={targetPrice}
                onChange={(event) => setTargetPrice(event.target.value)}
              />

              {formError && <p className="alert-error">{formError}</p>}

              <button
                type="submit"
                className="alert-submit"
                disabled={isSubmitting}
              >
                {isSubmitting ? "Creating..." : "Create alert"}
              </button>
            </form>

            {error && <p className="alert-error">{error}</p>}

            <div className="alert-list-header">Your alerts</div>

            {loading ? (
              <p className="alert-empty">Loading alerts...</p>
            ) : alerts && alerts.length > 0 ? (
              <ul className="alert-list">
                {alerts.map((alert) => (
                  <li className="alert-item" key={alert.id}>
                    <div className="alert-item-main">
                      <span className="alert-item-target">
                        {alert.direction === "Above" ? "↑" : "↓"} $
                        {alert.targetPrice.toFixed(2)}
                        {alert.isTriggered && (
                          <span className="alert-badge">Triggered</span>
                        )}
                      </span>
                      <span className="alert-item-meta">
                        Created {new Date(alert.createdAt).toLocaleString()}
                      </span>
                    </div>
                    <button
                      type="button"
                      className="alert-delete"
                      onClick={() => handleDelete(alert.id)}
                      disabled={deletingId === alert.id}
                      aria-label={`Delete ${alert.direction.toLowerCase()} $${alert.targetPrice.toFixed(2)} alert`}
                    >
                      {deletingId === alert.id ? "..." : "✕"}
                    </button>
                  </li>
                ))}
              </ul>
            ) : (
              <p className="alert-empty">
                No alerts for {symbol.toUpperCase()} yet.
              </p>
            )}
          </>
        )}
      </div>
    </div>
  );
}
