import { BrokerCode, MarketCode, Position } from '../models/position.model'

const brokers: Record<BrokerCode, string> = { Meitav: 'מיטב', Colmex: 'קולמקס' }
const markets: Record<MarketCode, string> = { Tase: 'ת"א', Us: 'ארה"ב' }
const currencies: Record<Position['currency'], string> = { Ils: '₪', Usd: '$' }

export const brokerLabel = (code: BrokerCode): string => brokers[code] ?? code
export const marketLabel = (code: MarketCode): string => markets[code] ?? code
export const currencyLabel = (code: Position['currency']): string => currencies[code] ?? code
