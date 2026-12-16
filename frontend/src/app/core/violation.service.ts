import { Injectable, computed, effect, inject, signal, untracked } from '@angular/core'
import { Violations } from '../models/violation.model'
import { ApiService } from './api.service'
import { LiveService } from './live.service'

/** The current violations, shared by the portfolio screen, the rules screen and the navigation badge. */
@Injectable({ providedIn: 'root' })
export class ViolationService {
  private readonly api = inject(ApiService)
  private readonly live = inject(LiveService)

  readonly result = signal<Violations | null>(null)
  readonly count = computed(() => this.result()?.violations.length ?? 0)

  constructor() {
    // Loads once, then again whenever prices, the portfolio or the violation set change.
    effect(() => {
      this.live.portfolioChanged()
      this.live.quoteUpdated()
      this.live.violationChanged()
      untracked(() => this.refresh())
    })
  }

  refresh(): void {
    this.api.getViolations().subscribe({
      next: (result) => this.result.set(result),
      // Keep the last known result; the screens show their own load errors.
      error: () => undefined,
    })
  }
}
