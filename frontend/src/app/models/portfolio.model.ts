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
  totals: CurrencyTotal[]
  exposure: Exposure
}
