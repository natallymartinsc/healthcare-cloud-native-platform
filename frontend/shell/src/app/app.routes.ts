import { Routes } from '@angular/router';

// Lazy-loaded routes: each feature becomes its own chunk. In Phase 2 these routes will point at
// remote microfrontends instead of local components.
export const routes: Routes = [
  { path: '', pathMatch: 'full', redirectTo: 'patients' },
  { path: 'patients', title: 'Patients', loadComponent: () => import('./features/patients/patient-list').then((m) => m.PatientList) },
  { path: 'patients/new', title: 'New patient', loadComponent: () => import('./features/patients/patient-form').then((m) => m.PatientForm) },
  { path: 'patients/:id', title: 'Patient', loadComponent: () => import('./features/patients/patient-detail').then((m) => m.PatientDetail) },
  { path: 'patients/:id/edit', title: 'Edit patient', loadComponent: () => import('./features/patients/patient-form').then((m) => m.PatientForm) },
  { path: 'devices', title: 'Devices', loadComponent: () => import('./features/devices/device-list').then((m) => m.DeviceList) },
  { path: 'devices/new', title: 'Register device', loadComponent: () => import('./features/devices/device-form').then((m) => m.DeviceForm) },
  { path: 'devices/:id', title: 'Device', loadComponent: () => import('./features/devices/device-detail').then((m) => m.DeviceDetail) },
  { path: '**', redirectTo: 'patients' },
];
