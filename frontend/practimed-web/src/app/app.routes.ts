import { Routes } from '@angular/router';
import { providerAuthGuard, providerGuestGuard } from './core/provider/provider-auth.guard';
import { adminAuthGuard, adminGuestGuard, adminPermissionGuard, adminSuperAdminGuard } from './core/admin/admin-auth.guard';
import { studentAuthGuard, studentGuestGuard } from './core/student/student-auth.guard';
import { visitorGateGuard } from './core/guards/visitor-gate.guard';
import { unsavedChangesGuard } from './core/guards/unsaved-changes.guard';

export const routes: Routes = [
  {
    path: '',
    loadComponent: () => import('./features/home/home.component').then((m) => m.HomeComponent),
    title: 'PractiMed — اكتشف فرص التدريب العملي والأجهزة الطبية في مصر'
  },
  {
    path: 'search',
    canActivate: [visitorGateGuard],
    loadComponent: () => import('./features/search/search.component').then((m) => m.SearchComponent),
    title: 'البحث والاستكشاف — PractiMed'
  },
  {
    path: 'equipment/:id',
    canActivate: [visitorGateGuard],
    loadComponent: () =>
      import('./features/equipment/equipment-detail.component').then((m) => m.EquipmentDetailComponent),
    title: 'تفاصيل الجهاز الطبي — PractiMed'
  },
  {
    path: 'training/:id',
    canActivate: [visitorGateGuard],
    loadComponent: () =>
      import('./features/training/training-detail.component').then((m) => m.TrainingDetailComponent),
    title: 'تفاصيل التدريب العملي — PractiMed'
  },
  {
    path: 'facilities',
    canActivate: [visitorGateGuard],
    loadComponent: () =>
      import('./features/facilities/facilities-list.component').then((m) => m.FacilitiesListComponent),
    title: 'ملفات المنشآت — PractiMed'
  },
  {
    path: 'facilities/:id',
    canActivate: [visitorGateGuard],
    loadComponent: () =>
      import('./features/facilities/facility-profile.component').then((m) => m.FacilityProfileComponent),
    title: 'ملف المنشأة — PractiMed'
  },
  {
    path: 'provider/login',
    canDeactivate: [unsavedChangesGuard],
    canActivate: [providerGuestGuard],
    loadComponent: () => import('./features/provider/login.component').then((m) => m.ProviderLoginComponent),
    title: 'دخول مقدمي الخدمة — PractiMed'
  },
  {
    path: 'provider/register',
    canDeactivate: [unsavedChangesGuard],
    canActivate: [providerGuestGuard],
    loadComponent: () => import('./features/provider/register.component').then((m) => m.ProviderRegisterComponent),
    title: 'تسجيل منشأة — PractiMed'
  },
  {
    // Forgotten password for a facility account. No guard: no session yet.
    path: 'provider/forgot-password',
    canDeactivate: [unsavedChangesGuard],
    loadComponent: () =>
      import('./features/provider/forgot-password.component').then((m) => m.ProviderForgotPasswordComponent),
    title: 'نسيت كلمة المرور — PractiMed'
  },
  {
    // The page the emailed code lands on. No guard: the person has no session until the code works.
    path: 'provider/verify',
    loadComponent: () => import('./features/provider/verify.component').then((m) => m.ProviderVerifyComponent),
    title: 'تأكيد البريد — PractiMed'
  },
  {
    path: 'student/login',
    canDeactivate: [unsavedChangesGuard],
    canActivate: [studentGuestGuard],
    loadComponent: () => import('./features/student/login.component').then((m) => m.StudentLoginComponent),
    title: 'دخول الطلاب — PractiMed'
  },
  {
    path: 'student/register',
    canDeactivate: [unsavedChangesGuard],
    canActivate: [studentGuestGuard],
    loadComponent: () => import('./features/student/register.component').then((m) => m.StudentRegisterComponent),
    title: 'إنشاء حساب طالب — PractiMed'
  },
  {
    // Forgotten password: the code comes by email, then a new password. No guard: no session yet.
    path: 'student/forgot-password',
    canDeactivate: [unsavedChangesGuard],
    loadComponent: () =>
      import('./features/student/forgot-password.component').then((m) => m.StudentForgotPasswordComponent),
    title: 'نسيت كلمة المرور — PractiMed'
  },
  {
    // The page the emailed code lands on. No guard: the person has no session until the code works.
    path: 'student/verify',
    loadComponent: () => import('./features/student/verify.component').then((m) => m.StudentVerifyComponent),
    title: 'تأكيد البريد — PractiMed'
  },
  {
    path: 'student',
    canActivate: [studentAuthGuard],
    loadComponent: () => import('./features/student/shell.component').then((m) => m.StudentShellComponent),
    children: [
      {
        path: '',
        loadComponent: () => import('./features/student/profile.component').then((m) => m.StudentProfileComponent),
        title: 'ملفي — PractiMed'
      },
      {
        path: 'comments',
        loadComponent: () => import('./features/student/comments.component').then((m) => m.StudentCommentsComponent),
        title: 'تعليقاتي — PractiMed'
      }
    ]
  },
  {
    path: 'students/:id',
    loadComponent: () =>
      import('./features/students/student-profile.component').then((m) => m.PublicStudentProfileComponent),
    title: 'ملف طالب — PractiMed'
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
        path: 'plan',
        loadComponent: () => import('./features/provider/plan.component').then((m) => m.ProviderPlanComponent),
        title: 'الباقة — PractiMed'
      },
      {
        path: 'articles',
    canActivate: [visitorGateGuard],
        loadComponent: () => import('./features/provider/articles.component').then((m) => m.ProviderArticlesComponent),
        title: 'المقالات — PractiMed'
      },
      {
        path: 'analytics',
        loadComponent: () => import('./features/provider/analytics.component').then((m) => m.ProviderAnalyticsComponent),
        title: 'الإحصائيات — PractiMed'
      },
      {
        path: 'student-reviews',
        loadComponent: () =>
          import('./features/provider/student-reviews.component').then((m) => m.ProviderStudentReviewsComponent),
        title: 'تقييم الطلاب — PractiMed'
      },
      {
        path: 'account',
        loadComponent: () => import('./features/provider/account.component').then((m) => m.ProviderAccountComponent),
        title: 'الحساب — PractiMed'
      },
      {
        path: 'posts',
        loadComponent: () => import('./features/provider/posts.component').then((m) => m.ProviderPostsComponent),
        title: 'المنشورات — PractiMed'
      }
    ]
  },
  {
    path: 'feedback',
    loadComponent: () => import('./features/feedback/feedback.component').then((m) => m.FeedbackComponent),
    title: 'التعليقات — PractiMed'
  },
  {
    path: 'articles',
    loadComponent: () =>
      import('./features/articles/articles-list.component').then((m) => m.ArticlesListComponent),
    title: 'مقالات المنشآت — PractiMed'
  },
  {
    // Reading an article is public: students, providers and visitors all read the same page.
    // Writing is the only thing behind Gold, and that lives on the provider side.
    path: 'articles/:slug',
    loadComponent: () =>
      import('./features/articles/article-detail.component').then((m) => m.ArticleDetailComponent),
    title: 'مقال — PractiMed'
  },
  {
    path: 'admin/login',
    canActivate: [adminGuestGuard],
    loadComponent: () => import('./features/admin/admin-login.component').then((m) => m.AdminLoginComponent),
    title: 'دخول الإدارة — PractiMed'
  },
  {
    path: 'admin/forgot-password',
    loadComponent: () =>
      import('./features/admin/admin-forgot-password.component').then((m) => m.AdminForgotPasswordComponent),
    title: 'استعادة كلمة المرور — PractiMed'
  },
  {
    path: 'admin',
    canActivate: [adminAuthGuard],
    loadComponent: () => import('./features/admin/admin-shell.component').then((m) => m.AdminShellComponent),
    children: [
      {
        path: 'no-access',
        loadComponent: () => import('./features/admin/no-access.component').then((m) => m.AdminNoAccessComponent),
        title: 'لا صلاحية — PractiMed'
      },
      {
        path: '',
        loadComponent: () => import('./features/admin/dashboard.component').then((m) => m.AdminDashboardComponent),
        canActivate: [adminPermissionGuard('statistics.view')],
        title: 'لوحة المعلومات — PractiMed'
      },
      {
        path: 'providers',
        loadComponent: () => import('./features/admin/providers.component').then((m) => m.AdminProvidersComponent),
        canActivate: [adminPermissionGuard('providers.manage', 'providers.approve')],
        title: 'المنشآت — PractiMed'
      },
      {
        path: 'providers/:id',
        loadComponent: () =>
          import('./features/admin/provider-detail.component').then((m) => m.AdminProviderDetailComponent),
        title: 'إدارة منشأة — PractiMed'
      },
      {
        path: 'approvals',
        loadComponent: () => import('./features/admin/approvals.component').then((m) => m.AdminApprovalsComponent),
        canActivate: [adminPermissionGuard('providers.approve')],
        title: 'طلبات الاعتماد — PractiMed'
      },
      {
        path: 'students',
        loadComponent: () => import('./features/admin/students.component').then((m) => m.AdminStudentsComponent),
        canActivate: [adminPermissionGuard('statistics.view')],
        title: 'الطلاب — PractiMed'
      },
      {
        path: 'confirmations',
        loadComponent: () => import('./features/admin/confirmations.component').then((m) => m.AdminConfirmationsComponent),
        canActivate: [adminPermissionGuard('providers.manage')],
        title: 'تأكيد الحسابات — PractiMed'
      },
      {
        path: 'subscriptions',
        loadComponent: () =>
          import('./features/admin/subscriptions.component').then((m) => m.AdminSubscriptionsComponent),
        canActivate: [adminPermissionGuard('subscriptions.manage')],
        title: 'الاشتراكات — PractiMed'
      },
      {
        path: 'payments',
        loadComponent: () => import('./features/admin/payments.component').then((m) => m.AdminPaymentsComponent),
        canActivate: [adminPermissionGuard('subscriptions.manage')],
        title: 'المدفوعات — PractiMed'
      },
      {
        path: 'articles',
        canActivate: [adminPermissionGuard('articles.review')],
        loadComponent: () => import('./features/admin/articles.component').then((m) => m.AdminArticlesComponent),
        title: 'المقالات — PractiMed'
      },
      {
        path: 'team',
        loadComponent: () => import('./features/admin/team.component').then((m) => m.AdminTeamComponent),
        canActivate: [adminSuperAdminGuard],
        title: 'فريق الإدارة — PractiMed'
      },
      {
        path: 'account',
        loadComponent: () => import('./features/admin/account.component').then((m) => m.AdminAccountComponent),
        title: 'كلمة المرور — PractiMed'
      },
      {
        path: 'audit',
        loadComponent: () => import('./features/admin/audit.component').then((m) => m.AdminAuditComponent),
        canActivate: [adminPermissionGuard('statistics.view')],
        title: 'سجل العمليات — PractiMed'
      }
    ]
  },
  {
    path: 'privacy',
    loadComponent: () => import('./features/legal/privacy.component').then((m) => m.PrivacyPageComponent),
    title: 'سياسة الخصوصية — PractiMed'
  },
  {
    path: 'terms',
    loadComponent: () => import('./features/legal/terms.component').then((m) => m.TermsPageComponent),
    title: 'شروط الاستخدام — PractiMed'
  },
  {
    path: '**',
    loadComponent: () =>
      import('./shared/components/not-found/not-found.component').then((m) => m.NotFoundPageComponent),
    title: 'الصفحة غير موجودة — PractiMed'
  }
];
