import { Component } from '@angular/core';

/** Shown when an admin holds no permission at all: nothing of the panel renders but this notice. */
@Component({
  selector: 'app-admin-no-access',
  standalone: true,
  template: `
    <section class="pm-admin__panel">
      <h1 class="pm-admin__title">لا تملك صلاحية</h1>
      <p class="pm-admin__muted">حسابك لا يملك أي صلاحية داخل لوحة الإدارة. راجع المدير الأعلى لمنحك القسم الذي تحتاجه.</p>
    </section>
  `
})
export class AdminNoAccessComponent {}
