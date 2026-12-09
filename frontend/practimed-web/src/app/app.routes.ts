import { Routes } from '@angular/router';
import { providerAuthGuard, providerGuestGuard } from './core/provider/provider-auth.guard';

export const routes: Routes = [
  {
    path: '',
    loadComponent: () => import('./features/home/home.component').then((m) => m.HomeComponent),
    title: 'PractiMed — اكتشف فرص التدريب العملي والأجهزة الطبية في مصر'
  },
  {
    path: 'search',
    loadComponent: () => import('./features/search/search.component').then((m) => m.SearchComponent),
    title: 'البحث والاستكشاف — PractiMed'
  },
  {
    path: 'equipment/:id',
    loadComponent: () =>
      import('./features/equipment/equipment-detail.component').then((m) => m.EquipmentDetailComponent),
    title: 'تفاصيل الجهاز الطبي — PractiMed'
  },
  {
    path: 'training/:id',
    loadComponent: () =>
      import('./features/training/training-detail.component').then((m) => m.TrainingDetailComponent),
    title: 'تفاصيل التدريب العملي — PractiMed'
  },
  {
    path: 'facilities',
    loadComponent: () =>
      import('./features/facilities/facilities-list.component').then((m) => m.FacilitiesListComponent),
    title: 'ملفات المنشآت — PractiMed'
  },
  {
    path: 'facilities/:id',
    loadComponent: () =>
      import('./features/facilities/facility-profile.component').then((m) => m.FacilityProfileComponent),
    title: 'ملف المنشأة — PractiMed'
  },
  {
    path: 'provider/login',
    canActivate: [providerGuestGuard],
    loadComponent: () => import('./features/provider/login.component').then((m) => m.ProviderLoginComponent),
    title: 'دخول مقدمي الخدمة — PractiMed'
  },
  {
    path: 'provider/register',
    canActivate: [providerGuestGuard],
    loadComponent: () => import('./features/provider/register.component').then((m) => m.ProviderRegisterComponent),
    title: 'تسجيل منشأة — PractiMed'
  },
  {
    path: 'provider',
    canActivate: [providerAuthGuard],
    loadComponent: () => import('./features/provider/shell.component').then((m) => m.ProviderShellComponent),
    children: [
      {
        path: '',
        loadComponent: () => import('./features/provider/dashboard.component').then((m) => m.ProviderDashboardComponent),
        title: 'لوحة المنشأة — PractiMed'
      },
      {
        path: 'facility',
        loadComponent: () => import('./features/provider/facility.component').then((m) => m.ProviderFacilityComponent),
        title: 'الملف التعريفي للمنشأة — PractiMed'
      },
      {
        path: 'equipment',
        loadComponent: () => import('./features/provider/equipment.component').then((m) => m.ProviderEquipmentComponent),
        title: 'الأجهزة — PractiMed'
      },
      {
        path: 'training',
        loadComponent: () => import('./features/provider/training.component').then((m) => m.ProviderTrainingComponent),
        title: 'فرص التدريب — PractiMed'
      },
      {
        path: 'account',
        loadComponent: () => import('./features/provider/account.component').then((m) => m.ProviderAccountComponent),
        title: 'الحساب — PractiMed'
      }
    ]
  },
  {
    path: '**',
    loadComponent: () =>
      import('./shared/components/not-found/not-found.component').then((m) => m.NotFoundPageComponent),
    title: 'الصفحة غير موجودة — PractiMed'
  }
];
