import { signal } from '@angular/core'
import { TestBed } from '@angular/core/testing'
import { of, throwError } from 'rxjs'
import { describe, expect, it, vi } from 'vitest'
import { Violations } from '../models/violation.model'
import { ApiService } from './api.service'
import { LiveService } from './live.service'
import { ViolationService } from './violation.service'

const sample: Violations = {
  asOf: '2026-12-16T10:00:00Z',
  violations: [
    {
      ruleId: 1,
      ruleType: 'MaxPosition',
      subject: 'TEVA',
      actual: 20,
      limit: 10,
      groupKind: null,
      isStub: false,
    },
    {
      ruleId: 2,
      ruleType: 'DailyChange',
      subject: 'AAPL',
      actual: -6,
      limit: 5,
      groupKind: null,
      isStub: false,
    },
  ],
  notChecked: [],
  positionsWithoutPrice: 0,
}

function setup(getViolations: () => ReturnType<ApiService['getViolations']>) {
  const live = { portfolioChanged: signal(0), quoteUpdated: signal(0), violationChanged: signal(0) }
  const api = { getViolations: vi.fn(getViolations) }
  TestBed.configureTestingModule({
    providers: [
      { provide: ApiService, useValue: api },
      { provide: LiveService, useValue: live },
    ],
  })
  return { service: TestBed.inject(ViolationService), api, live }
}

describe('ViolationService', () => {
  it('loads once at start and exposes the count', async () => {
    const { service, api } = setup(() => of(sample))
    TestBed.tick()

    expect(api.getViolations).toHaveBeenCalledTimes(1)
    expect(service.count()).toBe(2)
  })

  it('reloads when prices, the portfolio or the violation set change', async () => {
    const { api, live } = setup(() => of(sample))
    TestBed.tick()

    live.quoteUpdated.update((n) => n + 1)
    TestBed.tick()
    live.portfolioChanged.update((n) => n + 1)
    TestBed.tick()
    live.violationChanged.update((n) => n + 1)
    TestBed.tick()

    expect(api.getViolations).toHaveBeenCalledTimes(4)
  })

  it('keeps the last result when a reload fails', async () => {
    let fail = false
    const { service, live } = setup(() => (fail ? throwError(() => new Error('down')) : of(sample)))
    TestBed.tick()

    fail = true
    live.violationChanged.update((n) => n + 1)
    TestBed.tick()

    expect(service.count()).toBe(2)
  })

  it('counts zero before the first answer', () => {
    const { service } = setup(() => of(sample))

    expect(service.count()).toBe(0)
  })
})
