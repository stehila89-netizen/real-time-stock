import { ChangeDetectionStrategy, Component } from '@angular/core'
import { EmptyStateComponent } from '../../shared/empty-state.component'
import { PageHeaderComponent } from '../../shared/page-header.component'

@Component({
  selector: 'app-watch',
  imports: [PageHeaderComponent, EmptyStateComponent],
  templateUrl: './watch.component.html',
  styleUrl: './watch.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class WatchComponent {}
