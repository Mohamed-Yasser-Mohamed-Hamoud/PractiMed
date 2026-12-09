import { Component, inject, OnInit, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { AdminApiService } from '../../core/admin/admin-api.service';
import { AdminDashboard } from '../../core/admin/admin.models';
import { AdminAuthService } from '../../core/admin/admin-auth.service';
import { describeHttpError } from '../../core/http-error';
import { uiDateLocale } from '../../core/services/language.service';

/** Platform-wide numbers and the last few admin actions. */
@Component({
  selector: 'app-admin-dashboard',
  standalone: true,
  imports: [RouterLink],
  template: `
    <div class="pm-page-head">
      <h1 class="pm-page-title">لوحة المعلومات</h1>
      <span class="pm-badge pm-badge--neutral">{{ today() }}</span>
    </div>

    @if (error()) {
      <p class="pm-alert pm-alert--error">{{ error() }}</p>
    }

    @if (!auth.can('statistics.view')) {
      <div class="pm-card pm-card--pad">
        <p class="pm-text-muted">لا تملك صلاحية عرض إحصائيات المنصة. اطلب من المدير الأعلى منحها لك.</p>
      </div>
    } @else if (data(); as d) {
      <div class="pm-admin-stats">
        <article class="pm-admin-stat">
          <span class="pm-admin-stat__label">المنشآت</span>
          <strong class="pm-admin-stat__value tabular-nums">{{ d.totalFacilities }}</strong>
          <span class="pm-admin-stat__hint">{{ d.approvedFacilities }} معتمدة</span>
        </article>
        <article class="pm-admin-stat">
          <span class="pm-admin-stat__label">طلبات بانتظار الاعتماد</span>
          <strong class="pm-admin-stat__value tabular-nums">{{ d.pendingApprovals }}</strong>
          <a routerLink="/admin/approvals" class="pm-admin-stat__hint">مراجعة الطلبات</a>
        </article>
        <article class="pm-admin-stat">
          <span class="pm-admin-stat__label">منشآت Gold</span>
          <strong class="pm-admin-stat__value tabular-nums">{{ d.goldFacilities }}</strong>
          <span class="pm-admin-stat__hint">{{ d.expiringSoon }} تنتهي خلال ١٤ يوماً</span>
        </article>
        <article class="pm-admin-stat">
          <span class="pm-admin-stat__label">مقالات بانتظار المراجعة</span>
          <strong class="pm-admin-stat__value tabular-nums">{{ d.pendingArticles }}</strong>
          <a routerLink="/admin/articles" class="pm-admin-stat__hint">فتح المراجعة</a>
        </article>
        <article class="pm-admin-stat">
          <span class="pm-admin-stat__label">مقدمو الخدمة</span>
          <strong class="pm-admin-stat__value tabular-nums">{{ d.totalProviders }}</strong>
          <span class="pm-admin-stat__hint">{{ d.suspendedFacilities }} منشأة موقوفة</span>
        </article>
        <article class="pm-admin-stat">
          <span class="pm-admin-stat__label">الطلاب</span>
          <strong class="pm-admin-stat__value tabular-nums">{{ d.totalStudents }}</strong>
          <a routerLink="/admin/students" class="pm-admin-stat__hint">عرض القائمة</a>
        </article>
        <article class="pm-admin-stat">
          <span class="pm-admin-stat__label">الأجهزة والتدريبات</span>
          <strong class="pm-admin-stat__value tabular-nums">{{ d.totalEquipment }} / {{ d.totalTraining }}</strong>
          <span class="pm-admin-stat__hint">إجمالي المحتوى المنشور</span>
        </article>
        <article class="pm-admin-stat">
          <span class="pm-admin-stat__label">حسابات الإدارة</span>
          <strong class="pm-admin-stat__value tabular-nums">{{ d.adminCount }}</strong>
          <span class="pm-admin-stat__hint">مدير أعلى ومديرون</span>
        </article>
      </div>

      <section class="pm-card pm-card--pad pm-mt">
        <h2 class="pm-card__title">آخر العمليات الإدارية</h2>
        @if (d.recentActivity.length === 0) {
          <p class="pm-text-muted">لا توجد عمليات مسجلة بعد.</p>
        } @else {
          <ul class="pm-admin-feed">
            @for (item of d.recentActivity; track item.id) {
              <li>
                <span class="pm-admin-feed__action">{{ actionLabel(item.action) }}</span>
                <span class="pm-admin-feed__meta">{{ item.actorEmail }} · {{ fmt(item.createdAt) }}</span>
                @if (item.details) {
                  <span class="pm-admin-feed__detail">{{ item.details }}</span>
                }
              </li>
            }
          </ul>
        }
      </section>
    } @else {
      <p class="pm-text-muted">جارٍ التحميل…</p>
    }
  `
})
export class AdminDashboardComponent implements OnInit {
  private readonly api = inject(AdminApiService);
  readonly auth = inject(AdminAuthService);
  readonly data = signal<AdminDashboard | null>(null);
  readonly error = signal<string | null>(null);

  ngOnInit(): void {
    if (!this.auth.can('statistics.view')) {
      return;
    }

    this.api.dashboard().subscribe({
      next: (value) => this.data.set(value),
      error: (err: unknown) => this.error.set(describeHttpError(err).message)
    });
  }

  today(): string {
    return new Date().toLocaleDateString(uiDateLocale(), { day: 'numeric', month: 'long', year: 'numeric' });
  }

  fmt(value: string): string {
    return new Date(value).toLocaleString(uiDateLocale(), { dateStyle: 'short', timeStyle: 'short' });
  }

  actionLabel(action: string): string {
    const labels: Record<string, string> = {
      'provider.approved': 'اعتماد منشأة',
      'provider.rejected': 'رفض منشأة',
      'provider.suspended': 'إيقاف منشأة',
      'provider.reactivated': 'إعادة تفعيل منشأة',
      'plan.changed': 'تغيير باقة',
      'article.published': 'نشر مقال',
      'article.rejected': 'رفض مقال',
      'admin.created': 'إنشاء حساب إداري',
      'admin.permissions': 'تعديل صلاحيات',
      'admin.status': 'تعطيل أو تفعيل حساب إداري',
      'admin.bootstrapped': 'تهيئة المدير الأعلى'
    };
    return labels[action] ?? action;
  }
}
