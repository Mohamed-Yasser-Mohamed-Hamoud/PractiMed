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
}

export interface ProviderMe {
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
}

export interface ImageStatus {
  store: string;
  probed: boolean;
  writable: boolean;
  detail: string | null;
  maxBytesPerImage: number;
}
