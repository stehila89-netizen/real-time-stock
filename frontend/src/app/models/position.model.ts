export type BrokerCode = 'Meitav' | 'Colmex'
export type MarketCode = 'Tase' | 'Us'

export interface Position {
  id: number
  broker: BrokerCode
  symbol: string
  market: MarketCode
  quantity: number
  avgBuyPrice: number
  currency: 'Ils' | 'Usd'
  sector: string | null
  country: string | null
  updatedAt: string
  /** Price fields are null while no quote is stored for the symbol. */
  price: number | null
  value: number | null
  dayChangePercent: number | null
  dayPnl: number | null
  quoteAsOf: string | null
  isStub: boolean
  isStale: boolean
}
