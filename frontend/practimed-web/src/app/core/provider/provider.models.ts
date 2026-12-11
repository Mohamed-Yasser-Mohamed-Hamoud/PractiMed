/** Shapes the provider portal exchanges with /api/provider. Mirrors DTOs/ProviderDtos.cs. */

export interface ProviderContact {
  phoneNumber: string | null;
  whatsAppNumber: string | null;
  email: string | null;
  website: string | null;
}

export interface ProviderImage {
  id: number;
  imageUrl: string;
  altText: string | null;
  sortOrder: number;
}

export interface ProviderSpecialty {
  id: number;
  nameAr: string;
}

export interface ProviderFacilityDetail {
  id: number;
  nameAr: string;
  descriptionAr: string;
  facilityTypeId: number;
  facilityTypeNameAr: string;
  governorateId: number;
  governorateNameAr: string;
  cityArea: string;
  address: string;
  workingHours: string | null;
  supervisionPolicyAr: string | null;
  approvalStatus: string;
  isActive: boolean;
  contact: ProviderContact | null;
  specialties: ProviderSpecialty[];
  images: ProviderImage[];
  equipmentCount: number;
  trainingCount: number;
  isGold?: boolean;
  highlightsAr?: string | null;
  isDemoData?: boolean;
}

export interface ProviderFacilityUpdate {
  nameAr: string;
  descriptionAr: string;
  governorateId: number;
  cityArea: string;
  address: string;
  workingHours: string | null;
  supervisionPolicyAr: string | null;
  phoneNumber: string | null;
  whatsAppNumber: string | null;
  email: string | null;
  website: string | null;
  specialtyIds: number[];
  /** Gold only: the extra profile section. Sent only by a Gold facility. */
  highlightsAr?: string | null;
}

export interface ProviderMe {
  /** False for an account created through Google, which has no password of its own. */
  hasPassword: boolean;
  id: number;
  fullName: string;
  email: string;
  facility: { id: number; nameAr: string; approvalStatus: string } | null;
}

export interface RegisterProvider {
  fullName: string;
  email: string;
  password: string;
  confirmPassword: string;
  facilityNameAr: string;
  facilityTypeId: number;
  governorateId: number;
  cityArea: string;
  address: string;
  descriptionAr: string;
  phoneNumber: string | null;
  contactEmail: string | null;
  website: string | null;
  specialtyIds: number[];
}

export interface EquipmentListItem {
  id: number;
  nameAr: string;
  descriptionAr: string;
  categoryId: number;
  categoryNameAr: string;
  specialtyId: number;
  specialtyNameAr: string;
  isAvailable: boolean;
  isSupervised: boolean;
  imageCount: number;
}

export interface EquipmentDetail extends EquipmentListItem {
  nameEn: string | null;
  images: ProviderImage[];
  supervisionInfoAr: string;
  usageRequirementsAr: string;
  capabilitiesText: string | null;
  applicationsText: string | null;
}

export interface EquipmentUpsert {
  nameAr: string;
  nameEn: string | null;
  descriptionAr: string;
  categoryId: number;
  specialtyId: number;
  isAvailable: boolean;
  isSupervised: boolean;
  supervisionInfoAr: string;
  usageRequirementsAr: string;
  capabilitiesText: string | null;
  applicationsText: string | null;
}

export interface TrainingListItem {
  id: number;
  titleAr: string;
  descriptionAr: string;
  specialtyId: number;
  specialtyNameAr: string;
  isAvailable: boolean;
  isSupervised: boolean;
  durationAr: string | null;
  /** The course price in EGP; null on courses written before the field existed. */
  priceEgp: number | null;
  imageCount: number;
}

export interface TrainingDetail extends TrainingListItem {
  titleEn: string | null;
  images: ProviderImage[];
  learningObjectivesText: string | null;
  supervisionDetailsAr: string;
  requirementsAr: string;
  scheduleAr: string | null;
  attendanceModeAr: string | null;
  certificateInfoAr: string | null;
}

export interface TrainingUpsert {
  titleAr: string;
  titleEn: string | null;
  descriptionAr: string;
  specialtyId: number;
  learningObjectivesText: string | null;
  supervisionDetailsAr: string;
  requirementsAr: string;
  durationAr: string | null;
  scheduleAr: string | null;
  attendanceModeAr: string | null;
  certificateInfoAr: string | null;
  isAvailable: boolean;
  isSupervised: boolean;
  priceEgp: number | null;
}

export interface ImageStatus {
  store: string;
  probed: boolean;
  writable: boolean;
  detail: string | null;
  maxBytesPerImage: number;
}

/** Gold plan, articles and analytics, mirroring DTOs/GoldDtos.cs. */
export interface PlanHistoryItem {
  id: number;
  fromPlan: string;
  toPlan: string;
  startsAt: string | null;
  expiresAt: string | null;
  note: string | null;
  createdAt: string;
}

/** One dated step of a subscription: the request, the decision, the activation. */
export interface SubscriptionStep {
  label: string;
  at: string;
  detail: string | null;
}

/** One subscription read as a history. */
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

export interface ProviderPlan {
  plan: string;
  isGold: boolean;
  startedAt: string | null;
  expiresAt: string | null;
  note: string | null;
  history: PlanHistoryItem[];
  subscriptions: SubscriptionGroup[];
  /** True when the facility ever held Gold, so a lapsed plan keeps read-only history. */
  hadGold?: boolean;
}

export interface ProviderArticle {
  id: number;
  titleAr: string;
  slug: string;
  summaryAr: string;
  bodyAr: string;
  status: string;
  rejectionReason: string | null;
  createdAt: string;
  updatedAt: string;
  submittedAt: string | null;
  publishedAt: string | null;
}

export interface ProviderArticleUpsert {
  titleAr: string;
  summaryAr: string;
  bodyAr: string;
}

export interface ProviderMetric {
  metric: number;
  metricNameAr: string;
  last7Days: number;
  last30Days: number;
  lifetime: number;
}

export interface ProviderAnalytics {
  range: string;
  isGold: boolean;
  fromDate: string;
  toDate: string;
  metrics: ProviderMetric[];
  commentsCount: number;
  articlesCount: number;
  promotedCount: number;  /** Never-Gold facility: the API sends no numbers at all. */
  locked?: boolean;
  /** Gold expired: the numbers are saved history, not a live dashboard. */
  isReadOnlyHistory?: boolean;
}

/** One submitted wallet transfer, as the provider sees it. */
export interface ProviderPaymentRequest {
  id: number;
  status: 'Pending' | 'Approved' | 'Rejected';
  amount: number;
  currency: string;
  reference: string;
  hasReceipt: boolean;
  submittedAt: string;
  reviewedAt: string | null;
  rejectionReason: string | null;
  activatedUntil: string | null;
}

/** Everything the plan page needs to offer the manual transfer, or to say why it cannot. */
export interface ProviderPaymentInfo {
  price: number | null;
  currency: string;
  durationDays: number;
  walletNumber: string | null;
  walletHolder: string | null;
  isConfigured: boolean;
  isGoldActive: boolean;
  goldExpiresAt: string | null;
  hasPending: boolean;
  latest: ProviderPaymentRequest | null;
}

/** Same answer as the student side: account created, code sent, no session yet. */
export interface PendingAccount {
  userId: number;
  fullName: string;
  email: string;
  emailSent: boolean;
}
