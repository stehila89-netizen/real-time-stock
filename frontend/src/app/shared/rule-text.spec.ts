import { describe, expect, it } from 'vitest'
import { Rule } from '../models/rule.model'
import { Violation } from '../models/violation.model'
import {
  notCheckedLabel,
  percent,
  ruleSentence,
  ruleTypeLabel,
  violationSentence,
} from './rule-text'

const rule = (over: Partial<Rule>): Rule => ({
  id: 1,
  type: 'MaxPosition',
  symbol: null,
  groupKind: null,
  groupValue: null,
  threshold: 10,
  enabled: true,
  createdAt: '2026-12-16T10:00:00Z',
  ...over,
})

const violation = (over: Partial<Violation>): Violation => ({
  ruleId: 1,
  ruleType: 'MaxPosition',
  subject: 'TEVA',
  actual: 12.4,
  limit: 10,
  groupKind: null,
  isStub: false,
  ...over,
})

describe('rule-text', () => {
  it('formats percents without trailing zeros and without a sign', () => {
    expect(percent(10)).toBe('10')
    expect(percent(12.5)).toBe('12.5')
    expect(percent(12.3456)).toBe('12.35')
    expect(percent(-6.25)).toBe('6.25')
  })

  it('writes every rule type as a Hebrew sentence', () => {
    expect(ruleSentence(rule({ symbol: 'TEVA' }))).toBe('מקסימום 10% מהתיק ב-TEVA')
    expect(ruleSentence(rule({}))).toBe('מקסימום 10% מהתיק בכל מניה')
    expect(
      ruleSentence(
        rule({ type: 'MaxGroup', groupKind: 'Sector', groupValue: 'Tech', threshold: 15 }),
      ),
    ).toBe('מקסימום 15% מהתיק בסקטור: Tech')
    expect(
      ruleSentence(
        rule({ type: 'MaxGroup', groupKind: 'Currency', groupValue: 'Usd', threshold: 60 }),
      ),
    ).toBe('מקסימום 60% מהתיק במטבע: $ דולר')
    expect(ruleSentence(rule({ type: 'Drawdown', symbol: 'AAPL', threshold: 20 }))).toBe(
      'ירידה של 20% או יותר ממחיר הקנייה הממוצע של AAPL',
    )
    expect(ruleSentence(rule({ type: 'DailyChange', threshold: 5 }))).toBe(
      'ירידה יומית של 5% או יותר בכל מניה',
    )
  })

  it('writes a violation as the user rule and then the fact', () => {
    expect(violationSentence(violation({}))).toBe('הכלל שלך: מקסימום 10% מהתיק במניה. TEVA: 12.4%')
    expect(
      violationSentence(
        violation({
          ruleType: 'MaxGroup',
          groupKind: 'Country',
          subject: 'Israel',
          actual: 93.2458,
          limit: 80,
        }),
      ),
    ).toBe('הכלל שלך: מקסימום 80% מהתיק במדינה. Israel: 93.25%')
    expect(
      violationSentence(
        violation({ ruleType: 'Drawdown', subject: 'AAPL', actual: -21.4, limit: 20 }),
      ),
    ).toBe('הכלל שלך: ירידה של 20% או יותר ממחיר הקנייה הממוצע. AAPL: ירידה של 21.4%')
    expect(
      violationSentence(
        violation({ ruleType: 'DailyChange', subject: 'TEVA', actual: -5, limit: 5 }),
      ),
    ).toBe('הכלל שלך: ירידה יומית של 5% או יותר. TEVA: ירידה של 5% היום')
  })

  it('names every reason a rule was not checked', () => {
    expect(notCheckedLabel({ ruleId: 1, reason: 'no_prices' })).toContain('אין מחיר')
    expect(notCheckedLabel({ ruleId: 1, reason: 'fx_missing' })).toContain('שער דולר-שקל')
    expect(notCheckedLabel({ ruleId: 1, reason: 'symbol_not_held' })).toContain('לא נמצא בתיק')
    expect(notCheckedLabel({ ruleId: 1, reason: 'no_positions_in_group' })).toContain(
      'לא נמצאו פוזיציות',
    )
  })

  it('never uses advice words', () => {
    const all = [
      ruleTypeLabel('MaxPosition'),
      ruleTypeLabel('MaxGroup'),
      ruleTypeLabel('Drawdown'),
      ruleTypeLabel('DailyChange'),
      ruleSentence(rule({ type: 'Drawdown', threshold: 20 })),
      violationSentence(violation({ ruleType: 'Drawdown', actual: -30 })),
    ].join(' ')
    for (const word of ['מומלץ', 'לקנות', 'למכור', 'כדאי', 'הזדמנות', 'להחזיק']) {
      expect(all).not.toContain(word)
    }
  })
})
