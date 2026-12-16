import { signal } from '@angular/core'
import { TestBed } from '@angular/core/testing'
import { Subject, of, throwError } from 'rxjs'
import { describe, expect, it, vi } from 'vitest'
import { ApiService } from '../../core/api.service'
import { LiveService } from '../../core/live.service'
import { Portfolio } from '../../models/portfolio.model'
import { PortfolioComponent } from './portfolio.component'

vi.mock('ngx-sonner', () => ({ toast: { error: vi.fn() } }))

const empty: Portfolio = {
  asOf: '2026-12-16T10:00:00Z',
  positionCount: 0,
  totals: [],
  exposure: { stock: [], sector: [], country: [], currency: [] },
}

function setup(getPortfolio: () => unknown) {
  TestBed.configureTestingModule({
    providers: [
      { provide: ApiService, useValue: { getPortfolio } },
      { provide: LiveService, useValue: { portfolioChanged: signal(0) } },
    ],
  })
  const fixture = TestBed.createComponent(PortfolioComponent)
  return { fixture, el: fixture.nativeElement as HTMLElement }
}

describe('PortfolioComponent', () => {
  it('shows the loading state first', async () => {
    const { fixture, el } = setup(() => new Subject())
    await fixture.whenStable()

    expect(el.querySelector('[data-testid="loading"]')).not.toBeNull()
  })

  it('shows the empty state and the four exposure sections', async () => {
    const { fixture, el } = setup(() => of(empty))
    await fixture.whenStable()

    expect(el.querySelector('[data-testid="position-count"]')?.textContent).toContain('0')
    expect(el.querySelector('[data-testid="empty-state"]')?.textContent).toContain(
      'אין עדיין פוזיציות',
    )
    expect(el.querySelectorAll('mat-expansion-panel').length).toBe(4)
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
