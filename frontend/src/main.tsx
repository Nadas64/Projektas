import React from 'react'
import ReactDOM from 'react-dom/client'
import { BrowserRouter, Routes, Route } from 'react-router-dom'
import Home from './pages/Home'
import StockChart from './pages/StockChart/StockChart'
import Leaderboard from './pages/Leaderboard/Leaderboard'
import { Portfolio } from './pages/Portfolio/Portfolio'
import TradingHistory from './pages/History/TradingHistory'
import CompareStocks from './pages/Compare/CompareStocks'
import Login from './pages/Login'
import Register from './pages/Register'
import './index.css'

ReactDOM.createRoot(document.getElementById('root')!).render(
  <React.StrictMode>
    <BrowserRouter>
      <Routes>
        <Route path="/" element={<Home />} />
        <Route path="/:symbol" element={<StockChart />} />
        <Route path="/compare/:symbol/:other?" element={<CompareStocks />} />
        <Route path="/portfolio" element={<Portfolio />} />
        <Route path="/history" element={<TradingHistory />} />
        <Route path="/leaderboard" element={<Leaderboard />} />
        <Route path="/login" element={<Login />} />
        <Route path="/register" element={<Register />} />
      </Routes>
    </BrowserRouter>
  </React.StrictMode>,
)
