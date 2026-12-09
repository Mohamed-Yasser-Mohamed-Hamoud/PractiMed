import { AdminMe } from './admin.models';
import { adminRoleLabel, defaultAdminRoute, heldCapabilities } from './admin-capabilities';

const admin = (permissions: string[], isSuperAdmin = false): AdminMe =>
  ({ id: 'x', userId: 'x', role: 'Admin', fullName: 'مستخدم', email: 'a@b.c', isSuperAdmin, permissions }) as unknown as AdminMe;

describe('admin capabilities', () => {
  it('sends an approver to the approvals screen, never back into the dashboard they cannot open', () => {
    expect(defaultAdminRoute(admin(['providers.approve']))).toBe('/admin/approvals');
  });

  it('never returns a section the admin lacks the permission for', () => {
    for (const permissions of [['statistics.view'], ['providers.manage'], ['subscriptions.manage'], ['articles.review']]) {
      const target = defaultAdminRoute(admin(permissions));
      const capability = heldCapabilities(admin(permissions)).find((c) => c.path === target);
      expect(capability?.permission).toBeTruthy();
    }
  });

  it('falls back to the no-access panel when the account holds nothing', () => {
    expect(defaultAdminRoute(admin([]))).toBe('/admin/no-access');
    expect(adminRoleLabel(admin([]))).toBe('بدون صلاحيات');
  });

  it('labels the role from the permission set rather than the account name', () => {
    expect(adminRoleLabel(admin(['providers.approve']))).toBe('اعتماد المنشآت');
    expect(adminRoleLabel(admin(['providers.approve', 'articles.review']))).toBe('اعتماد المنشآت · مراجعة المقالات');
    expect(adminRoleLabel(admin([], true))).toBe('مدير أعلى');
  });

  it('gives a super admin every capability', () => {
    expect(heldCapabilities(admin([], true)).length).toBe(heldCapabilities(admin(['statistics.view', 'providers.manage', 'providers.approve', 'subscriptions.manage', 'articles.review'])).length);
  });
});
