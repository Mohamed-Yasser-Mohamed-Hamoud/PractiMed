/** Shapes the admin panel exchanges with /api/admin. Mirrors DTOs/AdminDtos.cs. */

export interface AdminMe {
  userId: number;
  fullName: string;
  email: string;
  role: string;
  isSuperAdmin: boolean;
  permissions: string[];
}

export interface AdminProviderRow {
  facilityId: number;
  nameAr: string;
  facilityTypeNameAr: string;
  governorateNameAr: string;
  cityArea: string;
  approvalStatus: string;
  isActive: boolean;
  plan: string;
  isGoldActive: boolean;
  planStartedAt: string | null;
  planExpiresAt: string | null;
  ownerName: string;
  ownerEmail: string;
  ownerUserId: number;
  ownerIsActive: boolean;
  equipmentCount: number;
  trainingCount: number;
  articleCount: number;
  createdAt: string;
  isDemoData?: boolean;
}

export interface PlanHistoryItem {
  id: number;
  fromPlan: string;
  toPlan: string;
  startsAt: string | null;
  expiresAt: string | null;
  note: string | null;
  changedByEmail: string | null;
  createdAt: string;
}

export interface AdminArticleRow {
  id: number;
  facilityId: number;
  facilityNameAr: string;
  titleAr: string;
  slug: string;
  status: string;
  summaryAr: string;
  createdAt: string;
  updatedAt: string;
  publishedAt: string | null;
  rejectionReason: string | null;
}

export interface AdminMetricRow {
  metric: number;
  metricNameAr: string;
  total: number;
  last30Days: number;
}

export interface SubscriptionStep {
  label: string;
  at: string;
  detail: string | null;
}

export interface SubscriptionGroup {
  plan: string;
  fromPlan: string;
  toPlan: string | null;
  requestedAt: string | null;
  startsAt: string | null;
  expiresAt: string | null;
  amount: number | null;
  currency: string | null;
  reference: string | null;
  status: string;
  steps: SubscriptionStep[];
}

export interface AdminProviderDetail {
  summary: AdminProviderRow;
  descriptionAr: string;
  contactPhone: string | null;
  contactWhatsApp: string | null;
  contactEmail: string | null;
  workingHours: string | null;
  planNote: string | null;
  highlightsAr: string | null;
  specialties: string[];
  subscriptionHistory: PlanHistoryItem[];
  subscriptions: SubscriptionGroup[];
  articles: AdminArticleRow[];
  metrics: AdminMetricRow[];
}

export interface AdminDashboard {
  totalFacilities: number;
  approvedFacilities: number;
  pendingApprovals: number;
  suspendedFacilities: number;
  goldFacilities: number;
  expiringSoon: number;
  totalProviders: number;
  totalStudents: number;
  totalEquipment: number;
  totalTraining: number;
  totalArticles: number;
  pendingArticles: number;
  adminCount: number;
  recentActivity: {
    id: number;
    actorEmail: string;
    action: string;
    targetType: string | null;
    targetId: number | null;
    details: string | null;
    createdAt: string;
  }[];
}

export interface AdminAuditEntry {
  id: number;
  actorEmail: string;
  actorRole: string;
  action: string;
  targetType: string | null;
  targetId: number | null;
  details: string | null;
  ipAddress: string | null;
  createdAt: string;
}

export interface AdminTeamMember {
  userId: number;
  fullName: string;
  email: string;
  role: string;
  isActive: boolean;
  permissions: string[];
  createdAt: string;
}

export interface AdminStudentRow {
  userId: number;
  fullName: string;
  email: string;
  phoneNumber: string | null;
  isActive: boolean;
  createdAt: string;
}

export interface Paged<T> {
  items: T[];
  totalCount: number;
  page: number;
  pageSize: number;
  totalPages: number;
}

export const ADMIN_PERMISSIONS: { key: string; label: string }[] = [
  { key: 'providers.approve', label: 'مراجعة طلبات المنشآت وقبولها أو رفضها' },
  { key: 'providers.manage', label: 'إدارة حسابات المنشآت (إيقاف وإعادة تفعيل)' },
  { key: 'subscriptions.manage', label: 'إدارة الاشتراكات وتفعيل باقة Gold' },
  { key: 'articles.review', label: 'مراجعة المقالات ونشرها' },
  { key: 'statistics.view', label: 'الاطلاع على إحصائيات المنصة' }
];

/** One wallet transfer in the admin queue. */
export interface AdminPaymentRow {
  id: number;
  facilityId: number | null;
  facilityName: string;
  ownerEmail: string | null;
  plan: string;
  amount: number;
  currency: string;
  reference: string;
  hasReceipt: boolean;
  status: 'Pending' | 'Approved' | 'Rejected';
  submittedAt: string;
  reviewedAt: string | null;
  reviewedByEmail: string | null;
  rejectionReason: string | null;
  activatedUntil: string | null;
  isDemoData?: boolean;
}

/** Counts behind the sidebar badges. Zero means no badge is drawn at all. */
export interface AdminNotifications {
  pendingPayments: number;
  pendingApprovals: number;
  pendingArticles: number;
}

export interface AdminPayments {
  pendingCount: number;
  approvedCount: number;
  rejectedCount: number;
  rows: AdminPaymentRow[];
}

/** Price and wallet number. Null means "not set", which keeps the payment step hidden. */
export interface AdminPaymentSettings {
  price: number | null;
  currency: string;
  walletNumber: string | null;
  walletHolder: string | null;
  durationDays: number;
  updatedAt: string | null;
}
