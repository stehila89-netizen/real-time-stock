export type CurrencyCode = 'Ils' | 'Usd'

export interface CurrencyTotal {
  currency: CurrencyCode
  value: number
  dayPnl: number
}

export interface ExposureItem {
  key: string
  percent: number
}

export interface Exposure {
  stock: ExposureItem[]
  sector: ExposureItem[]
  country: ExposureItem[]
  currency: ExposureItem[]
}

export interface Portfolio {
  asOf: string
  positionCount: number
  positionsWithoutPrice: number
  totals: CurrencyTotal[]
  /** Combined value in ILS; null when a USD position needs the manual rate and it is not set. */
  totalValueIls: number | null
  totalDayPnlIls: number | null
  fxUsdIls: number | null
  fxMissing: boolean
  hasStubQuotes: boolean
  hasStaleQuotes: boolean
  /** The oldest price time among priced positions. */
  oldestQuoteAsOf: string | null
  exposure: Exposure
}
