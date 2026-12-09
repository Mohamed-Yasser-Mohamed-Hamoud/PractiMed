import { Routes } from '@angular/router';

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
    path: '**',
    loadComponent: () =>
      import('./shared/components/not-found/not-found.component').then((m) => m.NotFoundPageComponent),
    title: 'الصفحة غير موجودة — PractiMed'
  }
];
