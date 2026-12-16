import { signal } from '@angular/core'
import { TestBed } from '@angular/core/testing'
import { Observable, Subject, of, throwError } from 'rxjs'
import { describe, expect, it, vi } from 'vitest'
import { ApiService } from '../../core/api.service'
import { LiveService } from '../../core/live.service'
import { ViolationService } from '../../core/violation.service'
import { Portfolio } from '../../models/portfolio.model'
import { Position } from '../../models/position.model'
import { Violations } from '../../models/violation.model'
import { PortfolioComponent } from './portfolio.component'

vi.mock('ngx-sonner', () => ({ toast: { error: vi.fn() } }))

const empty: Portfolio = {
  asOf: '2026-12-16T10:00:00Z',
  positionCount: 0,
  positionsWithoutPrice: 0,
  totals: [],
  totalValueIls: null,
  totalDayPnlIls: null,
  fxUsdIls: null,
  fxMissing: false,
  hasStubQuotes: false,
  hasStaleQuotes: false,
  oldestQuoteAsOf: null,
  exposure: { stock: [], sector: [], country: [], currency: [] },
}

const priced: Portfolio = {
  ...empty,
  positionCount: 2,
  totals: [
    { currency: 'Ils', value: 5000, dayPnl: 200 },
    { currency: 'Usd', value: 2000, dayPnl: -100 },
  ],
  totalValueIls: 12000,
  totalDayPnlIls: -50.5,
  fxUsdIls: 3.5,
  hasStubQuotes: true,
  oldestQuoteAsOf: '2026-12-16T09:40:00Z',
  exposure: {
    stock: [
      { key: 'AAPL', percent: 58.3333 },
      { key: 'TEVA', percent: 41.6667 },
    ],
    sector: [
      { key: 'unknown', percent: 58.3333 },
      { key: 'בריאות', percent: 41.6667 },
    ],
    country: [],
    currency: [
      { key: 'Usd', percent: 58.3333 },
      { key: 'Ils', percent: 41.6667 },
    ],
  },
}

const withoutQuote = {
  price: null,
  value: null,
  dayChangePercent: null,
  dayPnl: null,
  quoteAsOf: null,
  isStub: false,
  isStale: false,
}

const positions: Position[] = [
  {
    id: 1,
    broker: 'Meitav',
    symbol: 'TEVA',
    market: 'Tase',
    quantity: 120,
    avgBuyPrice: 48.35,
    currency: 'Ils',
    sector: 'בריאות',
    country: 'Israel',
    updatedAt: '2026-12-16T10:00:00Z',
    ...withoutQuote,
  },
  {
    id: 2,
    broker: 'Colmex',
    symbol: 'AAPL',
    market: 'Us',
    quantity: 25,
    avgBuyPrice: 172.4,
    currency: 'Usd',
    sector: null,
    country: null,
    updatedAt: '2026-12-16T10:00:00Z',
    ...withoutQuote,
  },
]

const pricedPositions: Position[] = [
  {
    ...positions[0],
    price: 50,
    value: 6000,
    dayChangePercent: 4.1667,
    dayPnl: 240,
    quoteAsOf: '2026-12-16T09:40:00Z',
    isStub: true,
  },
  {
    ...positions[1],
    price: 200,
    value: 5000,
    dayChangePercent: -1.5,
    dayPnl: -75,
    quoteAsOf: '2026-12-16T09:55:00Z',
    isStale: true,
  },
]

const noViolations: Violations = {
  asOf: '2026-12-16T10:00:00Z',
  violations: [],
  notChecked: [],
  positionsWithoutPrice: 0,
}

function setup(
  getPortfolio: () => Observable<Portfolio>,
  getPositions: () => Observable<Position[]> = () => of([]),
  violations: Violations | null = noViolations,
) {
  const live = { portfolioChanged: signal(0), quoteUpdated: signal(0) }
  TestBed.configureTestingModule({
    providers: [
      { provide: ApiService, useValue: { getPortfolio, getPositions } },
      { provide: LiveService, useValue: live },
      {
        provide: ViolationService,
        useValue: { result: signal(violations), refresh: () => undefined },
      },
    ],
  })
  const fixture = TestBed.createComponent(PortfolioComponent)
  return { fixture, el: fixture.nativeElement as HTMLElement, live }
}

const text = (el: HTMLElement, testId: string) =>
  (el.querySelector(`[data-testid="${testId}"]`)?.textContent ?? '').replace(/\s+/g, ' ').trim()

describe('PortfolioComponent', () => {
  it('shows the loading state first', async () => {
    const { fixture, el } = setup(() => new Subject<Portfolio>())
    await fixture.whenStable()

    expect(el.querySelector('[data-testid="loading"]')).not.toBeNull()
  })

  it('shows the empty state and the four exposure sections when there are no positions', async () => {
    const { fixture, el } = setup(() => of(empty))
    await fixture.whenStable()

    expect(text(el, 'position-count')).toBe('0')
    expect(text(el, 'empty-state')).toContain('אין עדיין פוזיציות')
    expect(el.querySelectorAll('mat-expansion-panel').length).toBe(5)
    expect(el.querySelector('[data-testid="positions-panel"]')).toBeNull()
    expect(text(el, 'total-value')).toBe('—')
    expect(el.querySelector('[data-testid="quote-age"]')).toBeNull()
  })

  it('lists positions as table rows and as mobile cards', async () => {
    const { fixture, el } = setup(
      () => of({ ...empty, positionCount: 2, positionsWithoutPrice: 2 }),
      () => of(positions),
    )
    await fixture.whenStable()

    expect(el.querySelectorAll('mat-expansion-panel').length).toBe(6)
    expect(el.querySelector('[data-testid="empty-state"]')).toBeNull()
    expect(el.querySelectorAll('[data-testid="position-row"]').length).toBe(2)
    expect(el.querySelectorAll('[data-testid="position-card"]').length).toBe(2)
    const panel = text(el, 'positions-panel')
    expect(panel).toContain('TEVA')
    expect(panel).toContain('מיטב')
    expect(panel).toContain('48.35')
    expect(panel).toContain('אין מחיר')
  })

  it('says how many positions have no price and leaves the totals empty', async () => {
    const { fixture, el } = setup(
      () => of({ ...empty, positionCount: 2, positionsWithoutPrice: 2 }),
      () => of(positions),
    )
    await fixture.whenStable()

    expect(text(el, 'missing-prices')).toContain('2 פוזיציות ללא מחיר')
    expect(text(el, 'total-value')).toBe('—')
  })

  it('shows value, daily change, the rate and the price age when prices exist', async () => {
    const { fixture, el } = setup(
      () => of(priced),
      () => of(pricedPositions),
    )
    await fixture.whenStable()

    expect(text(el, 'total-value')).toBe('₪12,000')
    expect(text(el, 'day-pnl')).toBe('₪-50.50')
    expect(text(el, 'fx-rate')).toBe('3.5')
    expect(text(el, 'quote-age')).toContain('מחירים נכונים ל-')
    expect(text(el, 'quote-age')).toContain('מעוכבים עד 15 דקות')
    expect(text(el, 'currency-totals')).toContain('₪5,000')
    expect(text(el, 'currency-totals')).toContain('$2,000')
    expect(el.querySelector('[data-testid="fx-missing"]')).toBeNull()
  })

  it('colors gains green and losses red', async () => {
    const { fixture, el } = setup(
      () => of(priced),
      () => of(pricedPositions),
    )
    await fixture.whenStable()

    expect(el.querySelector('[data-testid="day-pnl"]')?.className).toContain('text-danger')
    const cells = Array.from(el.querySelectorAll('td.mat-column-dayChange'))
    expect(cells[0].className).toContain('text-ok')
    expect(cells[1].className).toContain('text-danger')
  })

  it('labels demo prices and stale prices', async () => {
    const { fixture, el } = setup(
      () => of({ ...priced, hasStaleQuotes: true }),
      () => of(pricedPositions),
    )
    await fixture.whenStable()

    expect(text(el, 'stub-notice')).toContain('נתוני הדגמה')
    expect(text(el, 'stale-notice')).toContain('המחיר האחרון שהתקבל')
    expect(el.querySelectorAll('[data-testid="demo-label"]').length).toBe(1)
    expect(el.querySelectorAll('[data-testid="stale-label"]').length).toBe(1)
  })

  it('tells the user the rate is missing instead of showing a combined total', async () => {
    const { fixture, el } = setup(
      () =>
        of({
          ...priced,
          totalValueIls: null,
          totalDayPnlIls: null,
          fxUsdIls: null,
          fxMissing: true,
        }),
      () => of(pricedPositions),
    )
    await fixture.whenStable()

    expect(text(el, 'fx-missing')).toContain('שער דולר-שקל לא הוגדר')
    expect(text(el, 'fx-rate')).toBe('לא הוגדר')
    expect(text(el, 'total-value')).toBe('—')
    expect(text(el, 'currency-totals')).toContain('$2,000')
  })

  it('fills the exposure sections with labels and percents', async () => {
    const { fixture, el } = setup(
      () => of(priced),
      () => of(pricedPositions),
    )
    await fixture.whenStable()

    const items = Array.from(el.querySelectorAll('[data-testid="exposure-item"]')).map((li) =>
      (li.textContent ?? '').replace(/\s+/g, '').trim(),
    )
    expect(items).toContain('AAPL58.33%')
    expect(items).toContain('לאידוע58.33%')
    expect(items).toContain('$דולר58.33%')
    expect(items).toContain('₪שקל41.67%')
  })

  it('reloads without the loading flash when a QuoteUpdated event arrives', async () => {
    const getPortfolio = vi.fn(() => of(priced))
    const { fixture, el, live } = setup(getPortfolio, () => of(pricedPositions))
    await fixture.whenStable()
    expect(getPortfolio).toHaveBeenCalledTimes(1)

    live.quoteUpdated.update((n) => n + 1)
    fixture.detectChanges()
    await fixture.whenStable()

    expect(getPortfolio).toHaveBeenCalledTimes(2)
    expect(el.querySelector('[data-testid="loading"]')).toBeNull()
    expect(el.querySelector('[data-testid="summary"]')).not.toBeNull()
  })

  it('says there are no violations when none are broken', async () => {
    const { fixture, el } = setup(
      () => of(priced),
      () => of(pricedPositions),
    )
    await fixture.whenStable()

    expect(text(el, 'no-violations')).toContain('אין הפרות')
    expect(el.querySelector('[data-testid="violation-item"]')).toBeNull()
  })

  it('shows each violation as the rule and the fact, with a demo label on demo prices', async () => {
    const broken: Violations = {
      ...noViolations,
      violations: [
        {
          ruleId: 1,
          ruleType: 'MaxPosition',
          subject: 'TEVA',
          actual: 12.4,
          limit: 10,
          groupKind: null,
          isStub: true,
        },
        {
          ruleId: 2,
          ruleType: 'DailyChange',
          subject: 'AAPL',
          actual: -6.25,
          limit: 5,
          groupKind: null,
          isStub: false,
        },
      ],
    }
    const { fixture, el } = setup(
      () => of(priced),
      () => of(pricedPositions),
      broken,
    )
    await fixture.whenStable()

    const items = Array.from(el.querySelectorAll('[data-testid="violation-item"]')).map((li) =>
      (li.textContent ?? '').replace(/\s+/g, ' ').trim(),
    )
    expect(items).toHaveLength(2)
    expect(items[0]).toContain('הכלל שלך: מקסימום 10% מהתיק במניה. TEVA: 12.4%')
    expect(items[0]).toContain('(הדגמה)')
    expect(items[1]).toContain('AAPL: ירידה של 6.25% היום')
    expect(el.querySelector('[data-testid="no-violations"]')).toBeNull()
  })

  it('counts the rules that could not be checked', async () => {
    const skipped: Violations = {
      ...noViolations,
      notChecked: [{ ruleId: 3, reason: 'fx_missing' }],
    }
    const { fixture, el } = setup(
      () => of(priced),
      () => of(pricedPositions),
      skipped,
    )
    await fixture.whenStable()

    expect(text(el, 'not-checked-note')).toContain('1 כללים לא נבדקו')
    expect(text(el, 'no-violations')).toContain('אין הפרות')
  })

  it('uses data wording only, with no advice words', async () => {
    const { fixture, el } = setup(
      () => of(priced),
      () => of(pricedPositions),
    )
    await fixture.whenStable()

    const all = el.textContent ?? ''
    for (const word of ['מומלץ', 'לקנות', 'למכור', 'כדאי', 'הזדמנות', 'חסר ערך']) {
      expect(all).not.toContain(word)
    }
  })

  it('shows an error state when the API fails', async () => {
    const { fixture, el } = setup(() => throwError(() => new Error('down')))
    await fixture.whenStable()

    expect(text(el, 'empty-state')).toContain('לא הצלחנו לטעון')
    expect(el.querySelector('[data-testid="summary"]')).toBeNull()
  })
})
