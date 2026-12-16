import { HttpErrorResponse } from '@angular/common/http'
import { TestBed } from '@angular/core/testing'
import { toast } from 'ngx-sonner'
import { Observable, Subject, of, throwError } from 'rxjs'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { ApiService } from '../../core/api.service'
import { ImportResult } from '../../models/import-result.model'
import { ImportComponent } from './import.component'

vi.mock('ngx-sonner', () => ({ toast: { error: vi.fn(), success: vi.fn() } }))

const positionsResult: ImportResult = {
  format: 'GenericCsv',
  kind: 'Positions',
  positionsImported: 6,
  tradesImported: 0,
  tradesSkipped: 0,
  errors: [],
}

function chooseFile(component: ImportComponent, name = 'generic-positions.csv', size = 365) {
  const file = new File([new Uint8Array(size)], name, { type: 'text/csv' })
  const input = { files: [file], value: 'C:\\fakepath\\x' } as unknown as HTMLInputElement
  component.onFileChosen({ target: input } as unknown as Event)
  return { file, input }
}

function setup(importFile: (file: File) => Observable<ImportResult>) {
  TestBed.configureTestingModule({ providers: [{ provide: ApiService, useValue: { importFile } }] })
  const fixture = TestBed.createComponent(ImportComponent)
  return { fixture, component: fixture.componentInstance, el: fixture.nativeElement as HTMLElement }
}

const q = (el: HTMLElement, id: string) => el.querySelector(`[data-testid="${id}"]`)

describe('ImportComponent', () => {
  beforeEach(() => vi.clearAllMocks())

  it('asks for a file and shows no upload button before one is chosen', async () => {
    const { fixture, el } = setup(() => of(positionsResult))
    await fixture.whenStable()

    expect(q(el, 'upload-button')).toBeNull()
    expect(el.textContent).toContain('בחר קובץ CSV')
    expect(q(el, 'file-input')?.getAttribute('accept')).toContain('.csv')
  })

  it('shows the chosen file name and size, and resets the input so the same file can be picked again', async () => {
    const { fixture, component, el } = setup(() => of(positionsResult))
    const { input } = chooseFile(component, 'generic-positions.csv', 2048)
    await fixture.whenStable()

    expect(q(el, 'selected-file')?.textContent).toContain('generic-positions.csv')
    expect(q(el, 'selected-file')?.textContent).toContain('2.0 KB')
    expect(input.value).toBe('')
  })

  it('uploads the file and shows the result and a success toast', async () => {
    const importFile = vi.fn(() => of(positionsResult))
    const { fixture, component, el } = setup(importFile)
    const { file } = chooseFile(component)
    await fixture.whenStable()

    ;(q(el, 'upload-button') as HTMLButtonElement).click()
    await fixture.whenStable()

    expect(importFile).toHaveBeenCalledWith(file)
    expect(q(el, 'import-result')?.textContent).toContain('יובאו 6 פוזיציות')
    expect(toast.success).toHaveBeenCalledWith('יובאו 6 פוזיציות')
    expect(q(el, 'import-failure')).toBeNull()
  })

  it('describes imported and skipped trades', async () => {
    const result: ImportResult = {
      ...positionsResult,
      kind: 'Trades',
      positionsImported: 0,
      tradesImported: 4,
      tradesSkipped: 2,
    }
    const { fixture, component, el } = setup(() => of(result))
    chooseFile(component, 'generic-trades.csv')
    component.upload()
    await fixture.whenStable()

    expect(q(el, 'import-result')?.textContent).toContain('יובאו 4 עסקאות (2 כבר היו קיימות)')
  })

  it('lists every line error when the server rejects the file with 422', async () => {
    const body = {
      error: {
        code: 'validation_failed',
        message: 'הקובץ לא יובא: נמצאו שגיאות. לא בוצע שינוי בנתונים',
        details: {
          errors: [
            { line: 3, message: 'חסר סימול (symbol)' },
            { line: 5, message: 'כמות: "abc" אינו מספר תקין' },
          ],
        },
      },
      requestId: 'r1',
    }
    const failing = () => throwError(() => new HttpErrorResponse({ status: 422, error: body }))
    const { fixture, component, el } = setup(failing)
    chooseFile(component, 'generic-positions-invalid.csv')
    component.upload()
    await fixture.whenStable()

    expect(q(el, 'import-failure')?.textContent).toContain('לא בוצע שינוי בנתונים')
    const rows = el.querySelectorAll('[data-testid="error-row"]')
    expect(rows.length).toBe(2)
    expect(rows[0].textContent).toContain('3')
    expect(rows[0].textContent).toContain('חסר סימול')
    expect(q(el, 'import-result')).toBeNull()
    expect(toast.error).toHaveBeenCalled()
  })

  it('shows a generic Hebrew message when the server is unreachable', async () => {
    const failing = () =>
      throwError(() => new HttpErrorResponse({ status: 0, error: new ProgressEvent('error') }))
    const { fixture, component, el } = setup(failing)
    chooseFile(component)
    component.upload()
    await fixture.whenStable()

    expect(q(el, 'import-failure')?.textContent).toContain('הייבוא נכשל')
    expect(el.querySelectorAll('[data-testid="error-row"]').length).toBe(0)
  })

  it('disables the button while uploading so a double click cannot submit twice', async () => {
    const pending = new Subject<ImportResult>()
    const importFile = vi.fn(() => pending)
    const { fixture, component, el } = setup(importFile)
    chooseFile(component)
    await fixture.whenStable()

    component.upload()
    component.upload()
    await fixture.whenStable()

    expect(importFile).toHaveBeenCalledTimes(1)
    expect((q(el, 'upload-button') as HTMLButtonElement).disabled).toBe(true)
    pending.next(positionsResult)
    pending.complete()
    await fixture.whenStable()
    expect((q(el, 'upload-button') as HTMLButtonElement).disabled).toBe(false)
  })

  it('clears the previous result when another file is chosen', async () => {
    const { fixture, component, el } = setup(() => of(positionsResult))
    chooseFile(component)
    component.upload()
    await fixture.whenStable()
    expect(q(el, 'import-result')).not.toBeNull()

    chooseFile(component, 'other.csv')
    await fixture.whenStable()

    expect(q(el, 'import-result')).toBeNull()
    expect(q(el, 'selected-file')?.textContent).toContain('other.csv')
  })
})
