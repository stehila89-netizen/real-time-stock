import { Routes } from '@angular/router'

export const routes: Routes = [
  { path: '', pathMatch: 'full', redirectTo: 'portfolio' },
  {
    path: 'portfolio',
    title: 'תיק | StockDesk',
    loadComponent: () =>
      import('./features/portfolio/portfolio.component').then((m) => m.PortfolioComponent),
  },
  {
    path: 'watch',
    title: 'רשימת מעקב | StockDesk',
    loadComponent: () => import('./features/watch/watch.component').then((m) => m.WatchComponent),
  },
  {
    path: 'rule',
    title: 'חוקים | StockDesk',
    loadComponent: () => import('./features/rule/rule.component').then((m) => m.RuleComponent),
  },
  {
    path: 'trade',
    title: 'יומן מסחר | StockDesk',
    loadComponent: () => import('./features/trade/trade.component').then((m) => m.TradeComponent),
  },
  {
    path: 'import',
    title: 'ייבוא | StockDesk',
    loadComponent: () =>
      import('./features/import/import.component').then((m) => m.ImportComponent),
  },
  { path: '**', redirectTo: 'portfolio' },
]
