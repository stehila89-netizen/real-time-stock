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
}
