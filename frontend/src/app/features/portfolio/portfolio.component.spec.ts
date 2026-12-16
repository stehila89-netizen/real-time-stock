import { signal } from '@angular/core'
import { TestBed } from '@angular/core/testing'
import { Observable, Subject, of, throwError } from 'rxjs'
import { describe, expect, it, vi } from 'vitest'
import { ApiService } from '../../core/api.service'
import { LiveService } from '../../core/live.service'
import { Portfolio } from '../../models/portfolio.model'
import { Position } from '../../models/position.model'
import { PortfolioComponent } from './portfolio.component'

vi.mock('ngx-sonner', () => ({ toast: { error: vi.fn() } }))

const empty: Portfolio = {
  asOf: '2026-12-16T10:00:00Z',
  positionCount: 0,
  totals: [],
  exposure: { stock: [], sector: [], country: [], currency: [] },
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
  },
]

function setup(
  getPortfolio: () => Observable<Portfolio>,
  getPositions: () => Observable<Position[]> = () => of([]),
) {
  TestBed.configureTestingModule({
    providers: [
      { provide: ApiService, useValue: { getPortfolio, getPositions } },
      { provide: LiveService, useValue: { portfolioChanged: signal(0) } },
    ],
  })
  const fixture = TestBed.createComponent(PortfolioComponent)
  return { fixture, el: fixture.nativeElement as HTMLElement }
}

describe('PortfolioComponent', () => {
  it('shows the loading state first', async () => {
    const { fixture, el } = setup(() => new Subject<Portfolio>())
    await fixture.whenStable()

    expect(el.querySelector('[data-testid="loading"]')).not.toBeNull()
  })

  it('shows the empty state and the four exposure sections when there are no positions', async () => {
    const { fixture, el } = setup(() => of(empty))
    await fixture.whenStable()

    expect(el.querySelector('[data-testid="position-count"]')?.textContent).toContain('0')
    expect(el.querySelector('[data-testid="empty-state"]')?.textContent).toContain(
      'אין עדיין פוזיציות',
    )
    expect(el.querySelectorAll('mat-expansion-panel').length).toBe(4)
    expect(el.querySelector('[data-testid="positions-panel"]')).toBeNull()
  })

  it('lists imported positions as table rows and as mobile cards', async () => {
    const { fixture, el } = setup(
      () => of({ ...empty, positionCount: 2 }),
      () => of(positions),
    )
    await fixture.whenStable()

    expect(el.querySelectorAll('mat-expansion-panel').length).toBe(5)
    expect(el.querySelector('[data-testid="empty-state"]')).toBeNull()
    expect(el.querySelectorAll('[data-testid="position-row"]').length).toBe(2)
    expect(el.querySelectorAll('[data-testid="position-card"]').length).toBe(2)
    const text = el.querySelector('[data-testid="positions-panel"]')?.textContent ?? ''
    expect(text).toContain('TEVA')
    expect(text).toContain('מיטב')
    expect(text).toContain('48.35')
    expect(text).toContain('₪')
    expect(text).toContain('$')
  })

  it('shows quantity and average buy price only, with no value, P&L or advice wording', async () => {
    const { fixture, el } = setup(
      () => of({ ...empty, positionCount: 2 }),
      () => of(positions),
    )
    await fixture.whenStable()

    const text = el.textContent ?? ''
    for (const word of ['שווי', 'רווח', 'הפסד', 'מומלץ', 'לקנות', 'למכור', 'כדאי']) {
      expect(text).not.toContain(word)
    }
  })

  it('shows an error state when the API fails', async () => {
    const { fixture, el } = setup(() => throwError(() => new Error('down')))
    await fixture.whenStable()

    expect(el.querySelector('[data-testid="empty-state"]')?.textContent).toContain(
      'לא הצלחנו לטעון',
    )
    expect(el.querySelector('[data-testid="summary"]')).toBeNull()
  })
})
