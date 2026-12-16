import { GroupKindCode, RuleTypeCode } from './rule.model'

/** One broken rule case, as a fact. Actual is a percent, negative for drops. */
export interface Violation {
  ruleId: number
  ruleType: RuleTypeCode
  /** A symbol, or the group value for MaxGroup. */
  subject: string
  actual: number
  limit: number
  groupKind: GroupKindCode | null
  isStub: boolean
}

export type NotCheckedReason =
  'no_prices' | 'fx_missing' | 'symbol_not_held' | 'no_positions_in_group'

export interface NotChecked {
  ruleId: number
  reason: NotCheckedReason
}

export interface Violations {
  asOf: string
  violations: Violation[]
  notChecked: NotChecked[]
  positionsWithoutPrice: number
}
