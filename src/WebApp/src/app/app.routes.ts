import { Routes } from '@angular/router';

export const routes: Routes = [
  { 
    path: 'pos', 
    loadComponent: () => import('./features/pos/pos.component').then(m => m.PosComponent) 
  },
  { 
    path: 'cocina', 
    loadComponent: () => import('./features/kitchen/kitchen.component').then(m => m.KitchenComponent) 
  },
  { path: '', redirectTo: 'pos', pathMatch: 'full' },
  { path: '**', redirectTo: 'pos' }
];
