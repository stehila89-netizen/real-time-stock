export type RuleTypeCode = 'MaxPosition' | 'MaxGroup' | 'Drawdown' | 'DailyChange'
export type GroupKindCode = 'Sector' | 'Country' | 'Currency'

export interface Rule {
  id: number
  type: RuleTypeCode
  /** Empty means every stock (MaxPosition, Drawdown, DailyChange). */
  symbol: string | null
  /** MaxGroup only. */
  groupKind: GroupKindCode | null
  groupValue: string | null
  /** Positive percent. */
  threshold: number
  enabled: boolean
  createdAt: string
}

export interface RuleRequest {
  type: RuleTypeCode
  symbol: string | null
  groupKind: GroupKindCode | null
  groupValue: string | null
  threshold: number
  enabled: boolean
}
