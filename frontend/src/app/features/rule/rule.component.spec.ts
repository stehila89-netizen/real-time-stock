import { HttpErrorResponse } from '@angular/common/http'
import { signal } from '@angular/core'
import { TestBed } from '@angular/core/testing'
import { of, throwError } from 'rxjs'
import { describe, expect, it, vi } from 'vitest'
import { ApiService } from '../../core/api.service'
import { ViolationService } from '../../core/violation.service'
import { Position } from '../../models/position.model'
import { Rule } from '../../models/rule.model'
import { Violations } from '../../models/violation.model'
import { RuleComponent } from './rule.component'

vi.mock('ngx-sonner', () => ({ toast: { error: vi.fn(), success: vi.fn() } }))

const rule = (over: Partial<Rule> = {}): Rule => ({
  id: 1,
  type: 'MaxPosition',
  symbol: 'TEVA',
  groupKind: null,
  groupValue: null,
  threshold: 10,
  enabled: true,
  createdAt: '2026-12-16T10:00:00Z',
  ...over,
})

const position = (symbol: string, sector: string | null, country: string | null): Position => ({
  id: 1,
  broker: 'Meitav',
  symbol,
  market: 'Tase',
  quantity: 1,
  avgBuyPrice: 1,
  currency: 'Ils',
  sector,
  country,
  updatedAt: '2026-12-16T10:00:00Z',
  price: null,
  value: null,
  dayChangePercent: null,
  dayPnl: null,
  quoteAsOf: null,
  isStub: false,
  isStale: false,
})

const none: Violations = {
  asOf: '2026-12-16T10:00:00Z',
  violations: [],
  notChecked: [],
  positionsWithoutPrice: 0,
}

function setup(options: { rules?: Rule[]; violations?: Violations | null } = {}) {
  const api = {
    getRules: vi.fn(() => of(options.rules ?? [])),
    getPositions: vi.fn(() =>
      of([position('TEVA', 'Health', 'Israel'), position('NICE', 'Tech', 'Israel')]),
    ),
    createRule: vi.fn((r) => of({ ...rule(), ...r })),
    updateRule: vi.fn((_id: number, r) => of({ ...rule(), ...r })),
    deleteRule: vi.fn(() => of(undefined)),
  }
  const violations = {
    result: signal(options.violations === undefined ? none : options.violations),
    refresh: vi.fn(),
  }
  TestBed.configureTestingModule({
    providers: [
      { provide: ApiService, useValue: api },
      { provide: ViolationService, useValue: violations },
    ],
  })
  const fixture = TestBed.createComponent(RuleComponent)
  const el = fixture.nativeElement as HTMLElement
  const click = (testId: string) => {
    ;(el.querySelector(`[data-testid="${testId}"]`) as HTMLElement).click()
    fixture.detectChanges()
  }
  return { fixture, el, api, violations, click, component: fixture.componentInstance }
}

const text = (el: HTMLElement, testId: string) =>
  (el.querySelector(`[data-testid="${testId}"]`)?.textContent ?? '').replace(/\s+/g, ' ').trim()

describe('RuleComponent', () => {
  it('shows an empty state and the add button at the top when there are no rules', async () => {
    const { fixture, el } = setup()
    await fixture.whenStable()

    expect(text(el, 'empty-state')).toContain('עדיין לא הגדרת כללים')
    const header = el.querySelector('app-page-header')
    expect(header?.querySelector('[data-testid="add-rule"]')?.textContent).toContain('הוספת כלל')
    expect(el.querySelector('[data-testid="rule-form"]')).toBeNull()
  })

  it('lists each rule as a Hebrew sentence', async () => {
    const { fixture, el } = setup({
      rules: [
        rule({ id: 1 }),
        rule({
          id: 2,
          type: 'MaxGroup',
          symbol: null,
          groupKind: 'Sector',
          groupValue: 'Tech',
          threshold: 30,
        }),
      ],
    })
    await fixture.whenStable()

    const sentences = Array.from(el.querySelectorAll('[data-testid="rule-sentence"]')).map((n) =>
      n.textContent?.trim(),
    )
    expect(sentences).toEqual(['מקסימום 10% מהתיק ב-TEVA', 'מקסימום 30% מהתיק בסקטור: Tech'])
  })

  it('shows the state of each rule as a fact', async () => {
    const violations: Violations = {
      ...none,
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
      ],
      notChecked: [{ ruleId: 2, reason: 'fx_missing' }],
    }
    const { fixture, el } = setup({
      rules: [rule({ id: 1 }), rule({ id: 2 }), rule({ id: 3 }), rule({ id: 4, enabled: false })],
      violations,
    })
    await fixture.whenStable()

    const statuses = Array.from(el.querySelectorAll('[data-testid="rule-status"]')).map((n) =>
      n.textContent?.trim(),
    )
    expect(statuses).toEqual(['מופר (1)', 'לא נבדק: שער דולר-שקל לא הוגדר', 'לא מופר', 'כבוי'])
  })

  it('opens the form on add, with a symbol field for stock rules', async () => {
    const { fixture, el, click } = setup()
    await fixture.whenStable()

    click('add-rule')

    expect(el.querySelector('[data-testid="rule-form"]')).not.toBeNull()
    expect(el.querySelector('[data-testid="rule-symbol"]')).not.toBeNull()
    expect(el.querySelector('[data-testid="rule-group-kind"]')).toBeNull()
  })

  it('shows group fields instead of the symbol for a group rule', async () => {
    const { fixture, el, click, component } = setup()
    await fixture.whenStable()
    click('add-rule')

    component.form.patchValue({ type: 'MaxGroup' })
    fixture.detectChanges()

    expect(el.querySelector('[data-testid="rule-group-kind"]')).not.toBeNull()
    expect(el.querySelector('[data-testid="rule-group-value"]')).not.toBeNull()
    expect(el.querySelector('[data-testid="rule-symbol"]')).toBeNull()
  })

  it('offers the sector, country and currency names that exist in the portfolio', async () => {
    const { fixture, click, component } = setup()
    await fixture.whenStable()
    click('add-rule')

    expect(component.groupOptions()).toEqual(['Health', 'Tech'])
    component.form.patchValue({ groupKind: 'Country' })
    expect(component.groupOptions()).toEqual(['Israel'])
    component.form.patchValue({ groupKind: 'Currency' })
    expect(component.groupOptions()).toEqual(['Ils', 'Usd'])
  })

  it('saves a stock rule with an upper-case symbol and reloads the violations', async () => {
    const { fixture, api, violations, click, component } = setup()
    await fixture.whenStable()
    click('add-rule')

    component.form.patchValue({ type: 'Drawdown', symbol: ' teva ', threshold: 15 })
    click('save-rule')

    expect(api.createRule).toHaveBeenCalledWith({
      type: 'Drawdown',
      symbol: 'TEVA',
      groupKind: null,
      groupValue: null,
      threshold: 15,
      enabled: true,
    })
    expect(violations.refresh).toHaveBeenCalled()
    expect(component.formOpen()).toBe(false)
  })

  it('saves an empty symbol as every stock', async () => {
    const { fixture, api, click, component } = setup()
    await fixture.whenStable()
    click('add-rule')

    component.form.patchValue({ symbol: '' })
    click('save-rule')

    expect(api.createRule.mock.calls[0][0].symbol).toBeNull()
  })

  it('saves a group rule with a typed name when "other" is chosen', async () => {
    const { fixture, api, click, component } = setup()
    await fixture.whenStable()
    click('add-rule')

    component.form.patchValue({
      type: 'MaxGroup',
      groupKind: 'Sector',
      groupValue: component.otherGroup,
      customValue: ' Energy ',
      threshold: 25,
    })
    click('save-rule')

    expect(api.createRule).toHaveBeenCalledWith({
      type: 'MaxGroup',
      symbol: null,
      groupKind: 'Sector',
      groupValue: 'Energy',
      threshold: 25,
      enabled: true,
    })
  })

  it('does not save a threshold outside 0 to 100', async () => {
    const { fixture, api, click, component } = setup()
    await fixture.whenStable()
    click('add-rule')

    for (const threshold of [0, -3, 101]) {
      component.form.patchValue({ threshold })
      click('save-rule')
    }

    expect(api.createRule).not.toHaveBeenCalled()
    expect(component.formOpen()).toBe(true)
  })

  it('does not save a group rule without a group name', async () => {
    const { fixture, api, click, component } = setup()
    await fixture.whenStable()
    click('add-rule')

    component.form.patchValue({ type: 'MaxGroup', groupValue: '' })
    click('save-rule')

    expect(api.createRule).not.toHaveBeenCalled()
  })

  it('shows the validation errors the server returns and keeps the form open', async () => {
    const { fixture, el, api, click, component } = setup()
    api.createRule.mockReturnValue(
      throwError(
        () =>
          new HttpErrorResponse({
            status: 422,
            error: {
              error: {
                code: 'validation_failed',
                message: 'הסימול אינו תקין',
                details: { errors: ['הסימול אינו תקין'] },
              },
              requestId: 'x',
            },
          }),
      ),
    )
    await fixture.whenStable()
    click('add-rule')

    click('save-rule')

    expect(text(el, 'form-errors')).toContain('הסימול אינו תקין')
    expect(component.formOpen()).toBe(true)
    expect(component.saving()).toBe(false)
  })

  it('prefills the form when editing and updates the same rule', async () => {
    const { fixture, api, click, component } = setup({ rules: [rule({ id: 7, threshold: 12 })] })
    await fixture.whenStable()

    click('edit-rule')
    expect(component.form.getRawValue().symbol).toBe('TEVA')
    expect(component.form.getRawValue().threshold).toBe(12)

    component.form.patchValue({ threshold: 18 })
    click('save-rule')

    expect(api.updateRule).toHaveBeenCalledWith(
      7,
      expect.objectContaining({ threshold: 18, symbol: 'TEVA' }),
    )
  })

  it('edits a group rule whose name is not in the portfolio as free text', async () => {
    const { fixture, click, component } = setup({
      rules: [
        rule({ id: 3, type: 'MaxGroup', symbol: null, groupKind: 'Sector', groupValue: 'Energy' }),
      ],
    })
    await fixture.whenStable()

    click('edit-rule')

    expect(component.form.getRawValue().groupValue).toBe(component.otherGroup)
    expect(component.form.getRawValue().customValue).toBe('Energy')
  })

  it('turns a rule off and on without changing anything else', async () => {
    const { fixture, api, component } = setup({ rules: [rule({ id: 4, threshold: 9 })] })
    await fixture.whenStable()

    component.toggle(component.rules()[0])

    expect(api.updateRule).toHaveBeenCalledWith(4, {
      type: 'MaxPosition',
      symbol: 'TEVA',
      groupKind: null,
      groupValue: null,
      threshold: 9,
      enabled: false,
    })
  })

  it('asks before deleting, and deletes only after the confirmation', async () => {
    const { fixture, el, api, click } = setup({ rules: [rule({ id: 5 })] })
    await fixture.whenStable()

    click('delete-rule')
    expect(api.deleteRule).not.toHaveBeenCalled()
    expect(el.textContent).toContain('למחוק את הכלל?')

    click('confirm-delete')
    expect(api.deleteRule).toHaveBeenCalledWith(5)
  })

  it('can back out of a delete', async () => {
    const { fixture, el, api, click } = setup({ rules: [rule({ id: 5 })] })
    await fixture.whenStable()

    click('delete-rule')
    click('cancel-delete')

    expect(api.deleteRule).not.toHaveBeenCalled()
    expect(el.querySelector('[data-testid="delete-rule"]')).not.toBeNull()
  })

  it('shows an error state when the rules cannot be loaded', async () => {
    const { fixture, el, api } = setup()
    api.getRules.mockReturnValue(throwError(() => new Error('down')))
    fixture.componentInstance.load()
    await fixture.whenStable()
    fixture.detectChanges()

    expect(text(el, 'empty-state')).toContain('לא הצלחנו לטעון')
  })
})
