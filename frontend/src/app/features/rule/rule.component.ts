import { HttpErrorResponse } from '@angular/common/http'
import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core'
import { toSignal } from '@angular/core/rxjs-interop'
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms'
import { MatFormFieldModule } from '@angular/material/form-field'
import { MatInputModule } from '@angular/material/input'
import { MatSelectModule } from '@angular/material/select'
import { MatSlideToggleModule } from '@angular/material/slide-toggle'
import { LucidePencil, LucidePlus, LucideSparkles, LucideTrash2 } from '@lucide/angular'
import { toast } from 'ngx-sonner'
import { forkJoin } from 'rxjs'
import { ApiService } from '../../core/api.service'
import { ViolationService } from '../../core/violation.service'
import { ApiError } from '../../models/api-error.model'
import { Position } from '../../models/position.model'
import { RulePreview } from '../../models/rule-preview.model'
import { GroupKindCode, Rule, RuleRequest, RuleTypeCode } from '../../models/rule.model'
import { EmptyStateComponent } from '../../shared/empty-state.component'
import { PageHeaderComponent } from '../../shared/page-header.component'
import {
  currencyName,
  groupKindLabel,
  groupKinds,
  notCheckedLabel,
  ruleSentence,
  ruleTypeLabel,
  ruleTypes,
} from '../../shared/rule-text'

type LoadState = 'loading' | 'ready' | 'error'

export type RuleStatusKind = 'off' | 'violated' | 'unchecked' | 'fine'

export interface RuleStatus {
  kind: RuleStatusKind
  text: string
}

/** Longest sentence the server accepts. */
export const MAX_SENTENCE = 500

/** Value of the group-name select that means "type the name myself". */
export const OTHER_GROUP = '__other__'

@Component({
  selector: 'app-rule',
  imports: [
    ReactiveFormsModule,
    PageHeaderComponent,
    EmptyStateComponent,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
    MatSlideToggleModule,
    LucidePlus,
    LucidePencil,
    LucideSparkles,
    LucideTrash2,
  ],
  templateUrl: './rule.component.html',
  styleUrl: './rule.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class RuleComponent {
  private readonly api = inject(ApiService)
  private readonly violations = inject(ViolationService)
  private readonly fb = inject(FormBuilder)

  readonly state = signal<LoadState>('loading')
  readonly rules = signal<Rule[]>([])
  private readonly positions = signal<Position[]>([])

  readonly formOpen = signal(false)
  readonly editingId = signal<number | null>(null)
  readonly saving = signal(false)
  readonly formErrors = signal<string[]>([])
  readonly confirmDeleteId = signal<number | null>(null)

  readonly otherGroup = OTHER_GROUP
  readonly ruleTypes = ruleTypes
  readonly groupKinds = groupKinds
  readonly ruleTypeLabel = ruleTypeLabel
  readonly groupKindLabel = groupKindLabel
  readonly currencyName = currencyName
  readonly ruleSentence = ruleSentence

  // Natural-language entry: the sentence, the preview Claude's answer became, and what went wrong.
  readonly maxSentence = MAX_SENTENCE
  readonly sentence = this.fb.nonNullable.control('', [Validators.maxLength(MAX_SENTENCE)])
  readonly translating = signal(false)
  readonly preview = signal<RuleRequest | null>(null)
  readonly translateError = signal<string | null>(null)

  readonly form = this.fb.nonNullable.group({
    type: this.fb.nonNullable.control<RuleTypeCode>('MaxPosition'),
    symbol: this.fb.nonNullable.control(''),
    groupKind: this.fb.nonNullable.control<GroupKindCode>('Sector'),
    groupValue: this.fb.nonNullable.control(''),
    customValue: this.fb.nonNullable.control(''),
    threshold: this.fb.nonNullable.control(10, [
      Validators.required,
      Validators.min(0.0001),
      Validators.max(100),
    ]),
    enabled: this.fb.nonNullable.control(true),
  })

  private readonly type = toSignal(this.form.controls.type.valueChanges, {
    initialValue: 'MaxPosition' as RuleTypeCode,
  })
  private readonly kind = toSignal(this.form.controls.groupKind.valueChanges, {
    initialValue: 'Sector' as GroupKindCode,
  })
  readonly groupValue = toSignal(this.form.controls.groupValue.valueChanges, { initialValue: '' })

  readonly isGroupRule = computed(() => this.type() === 'MaxGroup')
  readonly thresholdLabel = computed(() =>
    this.type() === 'MaxPosition' || this.type() === 'MaxGroup'
      ? 'אחוז מקסימלי מהתיק'
      : 'ירידה של (באחוזים) או יותר',
  )

  /** The names to pick from: the ones that exist in the portfolio, so a typo cannot create a rule that never matches. */
  readonly groupOptions = computed<string[]>(() => {
    const kind = this.kind()
    if (kind === 'Currency') return ['Ils', 'Usd']
    const names = this.positions().map((p) => (kind === 'Sector' ? p.sector : p.country))
    return [...new Set(names.filter((n): n is string => !!n))].sort()
  })

  constructor() {
    this.load()
  }

  load(): void {
    forkJoin({ rules: this.api.getRules(), positions: this.api.getPositions() }).subscribe({
      next: ({ rules, positions }) => {
        this.rules.set(rules)
        this.positions.set(positions)
        this.state.set('ready')
      },
      error: () => {
        this.state.set('error')
        toast.error('טעינת הכללים נכשלה. בדוק שהשרת רץ ונסה שוב')
      },
    })
  }

  openNew(): void {
    this.editingId.set(null)
    this.formErrors.set([])
    this.form.reset({
      type: 'MaxPosition',
      symbol: '',
      groupKind: 'Sector',
      groupValue: '',
      customValue: '',
      threshold: 10,
      enabled: true,
    })
    this.formOpen.set(true)
  }

  translate(): void {
    if (this.translating()) return
    const text = this.sentence.value.trim()
    if (!text) {
      this.translateError.set('יש לכתוב את הכלל במילים שלך')
      return
    }
    if (text.length > MAX_SENTENCE) {
      this.translateError.set(`המשפט ארוך מדי (עד ${MAX_SENTENCE} תווים)`)
      return
    }
    this.translating.set(true)
    this.translateError.set(null)
    this.preview.set(null)
    this.api.parseRule(text).subscribe({
      next: (result: RulePreview) => {
        this.translating.set(false)
        this.preview.set(result.rule)
      },
      error: (response: HttpErrorResponse) => {
        this.translating.set(false)
        const body = response.error as ApiError | null
        this.translateError.set(
          body?.error?.message ?? 'התרגום נכשל. אפשר להוסיף את הכלל ידנית בטופס.',
        )
      },
    })
  }

  /** The only way a translated rule is saved: the user presses "שמירה" on the preview. */
  savePreview(): void {
    const rule = this.preview()
    if (!rule || this.saving()) return
    this.saving.set(true)
    this.api.createRule(rule).subscribe({
      next: () => {
        this.saving.set(false)
        toast.success('הכלל נשמר')
        this.preview.set(null)
        this.sentence.reset('')
        this.reload()
      },
      error: (response: HttpErrorResponse) => {
        this.saving.set(false)
        const body = response.error as ApiError | null
        this.translateError.set(body?.error?.message ?? 'שמירת הכלל נכשלה. נסה שוב')
      },
    })
  }

  /** Opens the normal form with the previewed rule filled in. */
  editPreview(): void {
    const rule = this.preview()
    if (!rule) return
    this.preview.set(null)
    this.fillForm(rule, null)
  }

  discardPreview(): void {
    this.preview.set(null)
  }

  edit(rule: Rule): void {
    this.fillForm(rule, rule.id)
  }

  private fillForm(rule: RuleRequest, id: number | null): void {
    this.editingId.set(id)
    this.formErrors.set([])
    this.form.reset({
      type: rule.type,
      symbol: rule.symbol ?? '',
      groupKind: rule.groupKind ?? 'Sector',
      groupValue: '',
      customValue: '',
      threshold: rule.threshold,
      enabled: rule.enabled,
    })
    if (rule.type === 'MaxGroup' && rule.groupValue) {
      // Options come from the portfolio; a name that is not there is edited as free text.
      const known = this.groupOptions().includes(rule.groupValue)
      this.form.patchValue({
        groupValue: known ? rule.groupValue : OTHER_GROUP,
        customValue: known ? '' : rule.groupValue,
      })
    }
    this.formOpen.set(true)
  }

  closeForm(): void {
    this.formOpen.set(false)
    this.editingId.set(null)
    this.formErrors.set([])
  }

  save(): void {
    if (this.saving()) return
    const request = this.buildRequest()
    if (this.form.invalid || !request) {
      this.form.markAllAsTouched()
      return
    }
    this.saving.set(true)
    this.formErrors.set([])

    const id = this.editingId()
    const call = id === null ? this.api.createRule(request) : this.api.updateRule(id, request)
    call.subscribe({
      next: () => {
        this.saving.set(false)
        toast.success('הכלל נשמר')
        this.closeForm()
        this.reload()
      },
      error: (response: HttpErrorResponse) => {
        this.saving.set(false)
        const body = response.error as ApiError | null
        const details = body?.error?.details as { errors?: string[] } | null | undefined
        const errors = details?.errors ?? [body?.error?.message ?? 'שמירת הכלל נכשלה. נסה שוב']
        this.formErrors.set(errors)
        toast.error(errors[0])
      },
    })
  }

  toggle(rule: Rule): void {
    const request = this.toRequest(rule)
    request.enabled = !rule.enabled
    this.api.updateRule(rule.id, request).subscribe({
      next: () => this.reload(),
      error: () => toast.error('עדכון הכלל נכשל. נסה שוב'),
    })
  }

  askDelete(rule: Rule): void {
    this.confirmDeleteId.set(rule.id)
  }

  cancelDelete(): void {
    this.confirmDeleteId.set(null)
  }

  confirmDelete(rule: Rule): void {
    this.api.deleteRule(rule.id).subscribe({
      next: () => {
        this.confirmDeleteId.set(null)
        toast.success('הכלל נמחק')
        this.reload()
      },
      error: () => toast.error('מחיקת הכלל נכשלה. נסה שוב'),
    })
  }

  /** What the rules say right now: a fact about the rule, not advice. */
  status(rule: Rule): RuleStatus {
    if (!rule.enabled) return { kind: 'off', text: 'כבוי' }
    const result = this.violations.result()
    if (!result) return { kind: 'fine', text: '...' }
    const broken = result.violations.filter((v) => v.ruleId === rule.id).length
    if (broken > 0) return { kind: 'violated', text: `מופר (${broken})` }
    const skipped = result.notChecked.find((n) => n.ruleId === rule.id)
    if (skipped) return { kind: 'unchecked', text: notCheckedLabel(skipped) }
    return { kind: 'fine', text: 'לא מופר' }
  }

  private reload(): void {
    this.load()
    this.violations.refresh()
  }

  private buildRequest(): RuleRequest | null {
    const v = this.form.getRawValue()
    const isGroup = v.type === 'MaxGroup'
    const groupValue = v.groupValue === OTHER_GROUP ? v.customValue.trim() : v.groupValue
    if (isGroup && !groupValue) return null
    return {
      type: v.type,
      symbol: isGroup ? null : v.symbol.trim().toUpperCase() || null,
      groupKind: isGroup ? v.groupKind : null,
      groupValue: isGroup ? groupValue : null,
      threshold: v.threshold,
      enabled: v.enabled,
    }
  }

  private toRequest(rule: Rule): RuleRequest {
    return {
      type: rule.type,
      symbol: rule.symbol,
      groupKind: rule.groupKind,
      groupValue: rule.groupValue,
      threshold: rule.threshold,
      enabled: rule.enabled,
    }
  }
}
