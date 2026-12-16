import { ChangeDetectionStrategy, Component } from '@angular/core'
import { EmptyStateComponent } from '../../shared/empty-state.component'
import { PageHeaderComponent } from '../../shared/page-header.component'

@Component({
  selector: 'app-rule',
  imports: [PageHeaderComponent, EmptyStateComponent],
  templateUrl: './rule.component.html',
  styleUrl: './rule.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class RuleComponent {}
