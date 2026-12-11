/** Shapes the student pages exchange with /api/student, /api/students and /api/reviews. */

export type ReviewTargetType = 'Student' | 'Facility';

export interface Review {
  id: number;
  targetType: ReviewTargetType;
  targetId: number;
  targetName: string;
  authorUserId: number;
  authorName: string;
  authorRole: string;
  authorFacilityName: string | null;
  rating: number | null;
  note: string;
  createdAt: string;
  updatedAt: string | null;
  canEdit: boolean;
  /** Seeded demo content: the author is a demo account. */
  isDemo?: boolean;
}

export interface ProfileReviews {
  averageRating: number | null;
  reviewCount: number;
  reviews: Review[];
}

export interface StudentMe {
  userId: number;
  /** False for an account created through Google, which has no password of its own. */
  hasPassword: boolean;
  fullName: string;
  email: string;
  phoneNumber: string | null;
  university: string;
  academicYear: number;
  averageRating: number | null;
  reviewCount: number;
  reviews: Review[];
}

export interface StudentProfile {
  userId: number;
  fullName: string;
  university: string;
  academicYear: number;
  averageRating: number | null;
  reviewCount: number;
  reviews: Review[];
}

export interface StudentListItem {
  userId: number;
  fullName: string;
  university: string;
  academicYear: number;
  averageRating: number | null;
  reviewCount: number;
}

export interface PagedStudents {
  items: StudentListItem[];
  totalCount: number;
  page: number;
  pageSize: number;
  totalPages: number;
}

export interface RegisterStudent {
  fullName: string;
  email: string;
  phoneNumber: string;
  university: string;
  academicYear: number;
  password: string;
  confirmPassword: string;
}

export interface ReviewWrite {
  rating: number | null;
  note: string;
}

export interface ReviewCreate extends ReviewWrite {
  targetType: ReviewTargetType;
  targetId: number;
}

/** Arabic label for a year of study, 1 to 7. */
export const ACADEMIC_YEARS: { value: number; label: string }[] = [
  { value: 1, label: 'السنة الأولى' },
  { value: 2, label: 'السنة الثانية' },
  { value: 3, label: 'السنة الثالثة' },
  { value: 4, label: 'السنة الرابعة' },
  { value: 5, label: 'السنة الخامسة' },
  { value: 6, label: 'السنة السادسة' },
  { value: 7, label: 'السنة السابعة' }
];

/** English label for a year of study, used where the text is built in code rather than in a template. */
export function academicYearLabelEn(year: number): string {
  const labels = ['', 'First year', 'Second year', 'Third year', 'Fourth year', 'Fifth year', 'Sixth year', 'Seventh year'];
  return year >= 1 && year <= 7 ? labels[year] : '';
}

export function academicYearLabel(year: number): string {
  if (!year || year < 1) {
    return '';
  }

  return ACADEMIC_YEARS.find((item) => item.value === year)?.label ?? `السنة ${year}`;
}

/**
 * What registration answers with: the account row exists, the code is on its way to the email, and
 * no session has been issued yet. The account opens on the verify page.
 */
export interface PendingAccount {
  userId: number;
  fullName: string;
  email: string;
  emailSent: boolean;
}
