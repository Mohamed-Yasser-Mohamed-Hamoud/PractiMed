export interface PagedResult<T> {
  items: T[];
  totalCount: number;
  page: number;
  pageSize: number;
  totalPages: number;
}

export interface Governorate {
  id: number;
  nameAr: string;
  nameEn: string;
  sortOrder: number;
}

export interface Specialty {
  id: number;
  nameAr: string;
  nameEn: string;
  slug: string;
  iconName: string;
  sortOrder: number;
}

export interface EquipmentCategory {
  id: number;
  nameAr: string;
  nameEn: string;
  slug: string;
}

export interface FacilityType {
  id: number;
  code: string;
  nameAr: string;
  nameEn: string;
}

export interface FacilityContact {
  phoneNumber: string | null;
  whatsAppNumber: string | null;
  email: string | null;
  website: string | null;
}

export interface MediaImage {
  id: number;
  imageUrl: string;
  altText: string | null;
  isPrimary: boolean;
}

export interface FacilitySummary {
  id: number;
  nameAr: string;
  nameEn: string | null;
  facilityTypeCode: string;
  facilityTypeNameAr: string;
  governorateId: number;
  governorateNameAr: string;
  cityArea: string;
  address: string;
  coverImageUrl: string | null;
  isDemoData: boolean;
  equipmentCount: number;
  trainingCount: number;
}

export interface EquipmentSummary {
  id: number;
  nameAr: string;
  nameEn: string | null;
  facilityId: number;
  facilityNameAr: string;
  facilityTypeCode: string;
  facilityTypeNameAr: string;
  governorateId: number;
  governorateNameAr: string;
  cityArea: string;
  categoryId: number;
  categoryNameAr: string;
  specialtyId: number;
  specialtyNameAr: string;
  isAvailable: boolean;
  availabilityLabelAr: string;
  isSupervised: boolean;
  primaryImageUrl: string | null;
  isDemoData: boolean;
}

export interface EquipmentDetail {
  id: number;
  nameAr: string;
  nameEn: string | null;
  descriptionAr: string;
  facilityId: number;
  facilityNameAr: string;
  facilityTypeNameAr: string;
  governorateNameAr: string;
  cityArea: string;
  address: string;
  categoryId: number;
  categoryNameAr: string;
  specialtyId: number;
  specialtyNameAr: string;
  isAvailable: boolean;
  availabilityLabelAr: string;
  isSupervised: boolean;
  supervisionInfoAr: string;
  usageRequirementsAr: string;
  capabilities: string[];
  applications: string[];
  contact: FacilityContact | null;
  images: MediaImage[];
  relatedEquipment: EquipmentSummary[];
  isDemoData: boolean;
}

export interface TrainingSummary {
  id: number;
  titleAr: string;
  titleEn: string | null;
  facilityId: number;
  facilityNameAr: string;
  facilityTypeCode: string;
  facilityTypeNameAr: string;
  governorateId: number;
  governorateNameAr: string;
  cityArea: string;
  specialtyId: number;
  specialtyNameAr: string;
  durationAr: string | null;
  attendanceModeAr: string | null;
  certificateInfoAr: string | null;
  isAvailable: boolean;
  isSupervised: boolean;
  primaryImageUrl: string | null;
  isDemoData: boolean;
}

export interface TrainingDetail {
  id: number;
  titleAr: string;
  titleEn: string | null;
  descriptionAr: string;
  facilityId: number;
  facilityNameAr: string;
  facilityTypeNameAr: string;
  governorateNameAr: string;
  cityArea: string;
  address: string;
  specialtyId: number;
  specialtyNameAr: string;
  equipmentCoveredAr: string | null;
  learningObjectives: string[];
  supervisionDetailsAr: string;
  requirementsAr: string;
  durationAr: string | null;
  scheduleAr: string | null;
  attendanceModeAr: string | null;
  certificateInfoAr: string | null;
  isAvailable: boolean;
  isSupervised: boolean;
  contact: FacilityContact | null;
  images: MediaImage[];
  relatedTrainings: TrainingSummary[];
  isDemoData: boolean;
}

export interface FacilityDetail {
  id: number;
  nameAr: string;
  nameEn: string | null;
  descriptionAr: string;
  descriptionEn: string | null;
  facilityTypeCode: string;
  facilityTypeNameAr: string;
  governorateId: number;
  governorateNameAr: string;
  cityArea: string;
  address: string;
  workingHours: string | null;
  supervisionPolicyAr: string | null;
  isDemoData: boolean;
  contact: FacilityContact | null;
  images: MediaImage[];
  availableSpecialties: string[];
  equipment: EquipmentSummary[];
  trainingOpportunities: TrainingSummary[];
}

export interface SearchResultItem {
  itemType: 'training' | 'equipment';
  id: number;
  titleAr: string;
  specialtyNameAr: string;
  specialtyId: number;
  categoryId: number | null;
  categoryNameAr: string | null;
  facilityId: number;
  facilityNameAr: string;
  facilityTypeNameAr: string;
  governorateId: number;
  governorateNameAr: string;
  cityArea: string;
  badgeTextAr: string | null;
  durationAr: string | null;
  isAvailable: boolean;
  isSupervised: boolean;
  imageUrl: string | null;
  isDemoData: boolean;
}

export interface HomeOverview {
  specialties: Specialty[];
  featuredTrainings: TrainingSummary[];
  featuredEquipment: EquipmentSummary[];
  totalFacilitiesCount: number;
  totalEquipmentCount: number;
  totalTrainingCount: number;
}

export interface SearchFilters {
  q?: string;
  type?: 'all' | 'training' | 'equipment';
  governorateId?: number | null;
  specialtyId?: number | null;
  categoryId?: number | null;
  facilityTypeId?: number | null;
  availableOnly?: boolean;
  supervisedOnly?: boolean;
  sort?: string;
  page?: number;
  pageSize?: number;
}
