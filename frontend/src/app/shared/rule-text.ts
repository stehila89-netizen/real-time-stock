import { GroupKindCode, Rule, RuleTypeCode } from '../models/rule.model'
import { NotChecked, NotCheckedReason, Violation } from '../models/violation.model'

/** All rule and violation wording lives here, so the screens cannot drift apart. Facts only, never advice. */

const typeLabels: Record<RuleTypeCode, string> = {
  MaxPosition: 'מקסימום במניה',
  MaxGroup: 'מקסימום בקבוצה',
  Drawdown: 'ירידה ממחיר הקנייה הממוצע',
  DailyChange: 'ירידה יומית',
}

const groupKindLabels: Record<GroupKindCode, string> = {
  Sector: 'סקטור',
  Country: 'מדינה',
  Currency: 'מטבע',
}

const inGroupKind: Record<GroupKindCode, string> = {
  Sector: 'בסקטור',
  Country: 'במדינה',
  Currency: 'במטבע',
}

const currencyNames: Record<string, string> = { Ils: '₪ שקל', Usd: '$ דולר' }

const notCheckedLabels: Record<NotCheckedReason, string> = {
  no_prices: 'לא נבדק: אין מחיר לפוזיציה',
  fx_missing: 'לא נבדק: שער דולר-שקל לא הוגדר',
  symbol_not_held: 'לא נבדק: הסימול לא נמצא בתיק',
  no_positions_in_group: 'לא נבדק: לא נמצאו פוזיציות בקבוצה',
}

export const ruleTypes: RuleTypeCode[] = ['MaxPosition', 'MaxGroup', 'Drawdown', 'DailyChange']
export const groupKinds: GroupKindCode[] = ['Sector', 'Country', 'Currency']

export const ruleTypeLabel = (type: RuleTypeCode): string => typeLabels[type] ?? type
export const groupKindLabel = (kind: GroupKindCode): string => groupKindLabels[kind] ?? kind
export const currencyName = (code: string): string => currencyNames[code] ?? code

/** A percent without trailing zeros: 12.5 -> "12.5", 10 -> "10", 12.3456 -> "12.35". */
export const percent = (value: number): string => String(Number(Math.abs(value).toFixed(2)))

const groupValueLabel = (kind: GroupKindCode | null, value: string | null): string =>
  kind === 'Currency' ? currencyName(value ?? '') : (value ?? '')

/** The user's rule in one Hebrew sentence. */
export function ruleSentence(
  rule: Pick<Rule, 'type' | 'symbol' | 'groupKind' | 'groupValue' | 'threshold'>,
): string {
  const t = percent(rule.threshold)
  switch (rule.type) {
    case 'MaxPosition':
      return rule.symbol ? `מקסימום ${t}% מהתיק ב-${rule.symbol}` : `מקסימום ${t}% מהתיק בכל מניה`
    case 'MaxGroup': {
      const kind = rule.groupKind ? inGroupKind[rule.groupKind] : 'בקבוצה'
      return `מקסימום ${t}% מהתיק ${kind}: ${groupValueLabel(rule.groupKind, rule.groupValue)}`
    }
    case 'Drawdown':
      return rule.symbol
        ? `ירידה של ${t}% או יותר ממחיר הקנייה הממוצע של ${rule.symbol}`
        : `ירידה של ${t}% או יותר ממחיר הקנייה הממוצע של כל מניה`
    case 'DailyChange':
      return rule.symbol
        ? `ירידה יומית של ${t}% או יותר ב-${rule.symbol}`
        : `ירידה יומית של ${t}% או יותר בכל מניה`
  }
}

/** A violation as two facts: the user's rule, then what is true now. */
export function violationSentence(v: Violation): string {
  const limit = percent(v.limit)
  const actual = percent(v.actual)
  switch (v.ruleType) {
    case 'MaxPosition':
      return `הכלל שלך: מקסימום ${limit}% מהתיק במניה. ${v.subject}: ${actual}%`
    case 'MaxGroup': {
      const kind = v.groupKind ? inGroupKind[v.groupKind] : 'בקבוצה'
      return `הכלל שלך: מקסימום ${limit}% מהתיק ${kind}. ${groupValueLabel(v.groupKind, v.subject)}: ${actual}%`
    }
    case 'Drawdown':
      return `הכלל שלך: ירידה של ${limit}% או יותר ממחיר הקנייה הממוצע. ${v.subject}: ירידה של ${actual}%`
    case 'DailyChange':
      return `הכלל שלך: ירידה יומית של ${limit}% או יותר. ${v.subject}: ירידה של ${actual}% היום`
  }
}

export const notCheckedLabel = (item: NotChecked): string =>
  notCheckedLabels[item.reason] ?? 'לא נבדק'
