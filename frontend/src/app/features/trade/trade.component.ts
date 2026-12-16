import { ChangeDetectionStrategy, Component } from '@angular/core'
import { EmptyStateComponent } from '../../shared/empty-state.component'
import { PageHeaderComponent } from '../../shared/page-header.component'

@Component({
  selector: 'app-trade',
  imports: [PageHeaderComponent, EmptyStateComponent],
  templateUrl: './trade.component.html',
  styleUrl: './trade.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TradeComponent {}
