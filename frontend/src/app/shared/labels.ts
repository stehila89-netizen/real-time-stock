import { BrokerCode, MarketCode, Position } from '../models/position.model'

const brokers: Record<BrokerCode, string> = { Meitav: 'מיטב', Colmex: 'קולמקס' }
const markets: Record<MarketCode, string> = { Tase: 'ת"א', Us: 'ארה"ב' }
const currencies: Record<Position['currency'], string> = { Ils: '₪', Usd: '$' }

export const brokerLabel = (code: BrokerCode): string => brokers[code] ?? code
export const marketLabel = (code: MarketCode): string => markets[code] ?? code
export const currencyLabel = (code: Position['currency']): string => currencies[code] ?? code

const exposureKeys: Record<string, string> = {
  unknown: 'לא ידוע',
  Ils: '₪ שקל',
  Usd: '$ דולר',
}

/** Exposure keys are data (symbols, sectors, countries) except the few the server sends as codes. */
export const exposureKeyLabel = (key: string): string => exposureKeys[key] ?? key

/** "+1.25" / "-3.40" / "0.00": always shows the sign of a change. */
export const signed = (value: number, digits = 2): string => {
  const text = value.toFixed(digits)
  return value > 0 ? `+${text}` : text
}

/** Tailwind color class for a change: green up, red down, neutral at zero. */
export const changeClass = (value: number | null): string =>
  value === null || value === 0 ? '' : value > 0 ? 'text-ok' : 'text-danger'
