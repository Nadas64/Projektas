import { useEffect, useRef, useState, KeyboardEvent } from "react";
import { useNavigate } from "react-router-dom";
import SearchIcon from "../components/icons/SearchIcon";
import ClearIcon from "../components/icons/ClearIcon";
import SearchInput from "../components/SearchInput";
import SearchResultsDropdown from "../components/SearchResultsDropdown";
import { searchSymbols, type SymbolData } from "../api";

type SearchBoxProps = {
  // called with the chosen symbol; defaults to opening that stock's page
  onSelect?: (symbol: string) => void;
  // symbol to leave out of the results
  exclude?: string;
  autoFocus?: boolean;
};

export default function SearchBox({ onSelect, exclude, autoFocus }: SearchBoxProps = {}) {
  const navigate = useNavigate();
  const [query, setQuery] = useState("");
  const [results, setResults] = useState<SymbolData[]>([]); // stock symbols returned by our backend
  const [showResults, setShowResults] = useState(false);
  const debounceRef = useRef<ReturnType<typeof setTimeout>>();
  const inputRef = useRef<HTMLInputElement>(null);
  const select = onSelect ?? ((symbol: string) => navigate(`/${symbol}`));
  const visibleResults = exclude ? results.filter((r) => r.symbol !== exclude) : results;

  useEffect(() => {
    if (autoFocus) inputRef.current?.focus();
  }, [autoFocus]);

  useEffect(() => {
    clearTimeout(debounceRef.current);

    const trimmed = query.trim();
    if (!trimmed) {
      setResults([]);
      return;
    }

    debounceRef.current = setTimeout(() => {
      handleTypeahead(trimmed);
    }, 350); // let's keep the debounce longer (to not throttle our free API requests)

    return () => clearTimeout(debounceRef.current);
  }, [query]);

  const handleTypeahead = async (value: string) => {
    try {
      const data = await searchSymbols(value);
      setResults(data.result);
    } catch (error) {
      console.error(`Unexpected error while searching for "${value}"`, error);
    };
  };

  const handleSearch = () => {
    // The user clicks Enter on their search query, the app takes them to the chart for the first result.
    if (visibleResults[0]) {
      select(visibleResults[0].symbol);
    }
  };

  const handleClear = () => {
    setShowResults(false);
    setQuery("");
    setResults([]);
  };

  const handleKeyDown = (e: KeyboardEvent<HTMLInputElement>) => {
    if (e.key === "Enter") {
      handleSearch();
      setShowResults(false);
    } else if (e.key === "Escape") {
      handleClear();
      inputRef.current?.blur();
    }
  };

  const handleSelect = (symbol: string) => {
    setShowResults(false);
    setQuery("");
    select(symbol);
  };

  return (
    <div className="search-box">
      <SearchIcon />
      <SearchInput
        ref={inputRef}
        value={query}
        onChange={setQuery}
        onKeyDown={handleKeyDown}
        onFocus={() => setShowResults(true)}
        onBlur={() => setTimeout(() => setShowResults(false), 150)}
      />
      {query && <ClearIcon onClick={handleClear} />}
      {showResults && query.trim() && visibleResults.length > 0 && (
        <SearchResultsDropdown results={visibleResults} onSelect={handleSelect} />
      )}
    </div>
  );
}
