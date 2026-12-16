import { DatePipe, DecimalPipe } from '@angular/common'
import {
  ChangeDetectionStrategy,
  Component,
  effect,
  inject,
  signal,
  untracked,
} from '@angular/core'
import { MatExpansionModule } from '@angular/material/expansion'
import { MatTableModule } from '@angular/material/table'
import { LucideRefreshCw } from '@lucide/angular'
import { toast } from 'ngx-sonner'
import { forkJoin } from 'rxjs'
import { ApiService } from '../../core/api.service'
import { LiveService } from '../../core/live.service'
import { ViolationService } from '../../core/violation.service'
import { Exposure, Portfolio } from '../../models/portfolio.model'
import { Position } from '../../models/position.model'
import { EmptyStateComponent } from '../../shared/empty-state.component'
import {
  brokerLabel,
  changeClass,
  currencyLabel,
  exposureKeyLabel,
  marketLabel,
  signed,
} from '../../shared/labels'
import { PageHeaderComponent } from '../../shared/page-header.component'
import { notCheckedLabel, violationSentence } from '../../shared/rule-text'

type LoadState = 'loading' | 'ready' | 'error'

@Component({
  selector: 'app-portfolio',
  imports: [
    PageHeaderComponent,
    EmptyStateComponent,
    MatExpansionModule,
    MatTableModule,
    DatePipe,
    DecimalPipe,
    LucideRefreshCw,
  ],
  templateUrl: './portfolio.component.html',
  styleUrl: './portfolio.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PortfolioComponent {
  private readonly api = inject(ApiService)
  private readonly live = inject(LiveService)
  private readonly violationService = inject(ViolationService)

  readonly violations = this.violationService.result
  readonly violationSentence = violationSentence
  readonly notCheckedLabel = notCheckedLabel

  readonly state = signal<LoadState>('loading')
  readonly portfolio = signal<Portfolio | null>(null)
  readonly positions = signal<Position[]>([])

  readonly positionColumns = [
    'broker',
    'symbol',
    'market',
    'quantity',
    'avgBuyPrice',
    'price',
    'dayChange',
    'value',
    'sector',
  ]
  readonly brokerLabel = brokerLabel
  readonly marketLabel = marketLabel
  readonly currencyLabel = currencyLabel
  readonly exposureKeyLabel = exposureKeyLabel
  readonly signed = signed
  readonly changeClass = changeClass

  readonly sections: { key: keyof Exposure; title: string }[] = [
    { key: 'stock', title: 'חשיפה לפי מניה' },
    { key: 'sector', title: 'חשיפה לפי סקטור' },
    { key: 'country', title: 'חשיפה לפי מדינה' },
    { key: 'currency', title: 'חשיפה לפי מטבע' },
  ]

  constructor() {
    // Loads once, then again on every PortfolioChanged (import) and QuoteUpdated (new prices) event.
    effect(() => {
      this.live.portfolioChanged()
      this.live.quoteUpdated()
      untracked(() => this.load())
    })
  }

  load(): void {
    // Refreshes keep the data on screen; only the very first load shows the loading state.
    if (!this.portfolio()) this.state.set('loading')
    forkJoin({ portfolio: this.api.getPortfolio(), positions: this.api.getPositions() }).subscribe({
      next: ({ portfolio, positions }) => {
        this.portfolio.set(portfolio)
        this.positions.set(positions)
        this.state.set('ready')
      },
      error: () => {
        this.state.set('error')
        toast.error('טעינת התיק נכשלה. בדוק שהשרת רץ ונסה שוב')
      },
    })
  }
}
