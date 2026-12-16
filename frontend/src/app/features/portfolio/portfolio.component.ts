import { DatePipe } from '@angular/common'
import {
  ChangeDetectionStrategy,
  Component,
  effect,
  inject,
  signal,
  untracked,
} from '@angular/core'
import { MatExpansionModule } from '@angular/material/expansion'
import { LucideRefreshCw } from '@lucide/angular'
import { toast } from 'ngx-sonner'
import { ApiService } from '../../core/api.service'
import { LiveService } from '../../core/live.service'
import { Exposure, Portfolio } from '../../models/portfolio.model'
import { EmptyStateComponent } from '../../shared/empty-state.component'
import { PageHeaderComponent } from '../../shared/page-header.component'

type LoadState = 'loading' | 'ready' | 'error'

@Component({
  selector: 'app-portfolio',
  imports: [
    PageHeaderComponent,
    EmptyStateComponent,
    MatExpansionModule,
    DatePipe,
    LucideRefreshCw,
  ],
  templateUrl: './portfolio.component.html',
  styleUrl: './portfolio.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PortfolioComponent {
  private readonly api = inject(ApiService)
  private readonly live = inject(LiveService)

  readonly state = signal<LoadState>('loading')
  readonly portfolio = signal<Portfolio | null>(null)

  readonly sections: { key: keyof Exposure; title: string }[] = [
    { key: 'stock', title: 'חשיפה לפי מניה' },
    { key: 'sector', title: 'חשיפה לפי סקטור' },
    { key: 'country', title: 'חשיפה לפי מדינה' },
    { key: 'currency', title: 'חשיפה לפי מטבע' },
  ]

  constructor() {
    // Loads once, then again on every PortfolioChanged event from SignalR.
    effect(() => {
      this.live.portfolioChanged()
      untracked(() => this.load())
    })
  }

  load(): void {
    this.state.set('loading')
    this.api.getPortfolio().subscribe({
      next: (portfolio) => {
        this.portfolio.set(portfolio)
        this.state.set('ready')
      },
      error: () => {
        this.state.set('error')
        toast.error('טעינת התיק נכשלה. בדוק שהשרת רץ ונסה שוב')
      },
    })
  }
}
