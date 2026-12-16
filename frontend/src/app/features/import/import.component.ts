import { ChangeDetectionStrategy, Component } from '@angular/core'
import { EmptyStateComponent } from '../../shared/empty-state.component'
import { PageHeaderComponent } from '../../shared/page-header.component'

@Component({
  selector: 'app-import',
  imports: [PageHeaderComponent, EmptyStateComponent],
  templateUrl: './import.component.html',
  styleUrl: './import.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ImportComponent {}
