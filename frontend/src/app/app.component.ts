import { ChangeDetectionStrategy, Component, OnInit, inject } from '@angular/core'
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router'
import {
  LucideEye,
  LucideLayoutDashboard,
  LucideNotebookPen,
  LucideShieldCheck,
  LucideUpload,
  LucideWifi,
  LucideWifiOff,
} from '@lucide/angular'
import { NgxSonnerToaster } from 'ngx-sonner'
import { LiveService } from './core/live.service'

@Component({
  selector: 'app-root',
  imports: [
    RouterOutlet,
    RouterLink,
    RouterLinkActive,
    NgxSonnerToaster,
    LucideLayoutDashboard,
    LucideEye,
    LucideShieldCheck,
    LucideNotebookPen,
    LucideUpload,
    LucideWifi,
    LucideWifiOff,
  ],
  templateUrl: './app.component.html',
  styleUrl: './app.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AppComponent implements OnInit {
  protected readonly live = inject(LiveService)

  ngOnInit(): void {
    void this.live.connect()
  }
}
