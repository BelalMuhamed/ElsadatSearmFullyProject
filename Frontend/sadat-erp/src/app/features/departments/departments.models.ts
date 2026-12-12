/** A department (`GET /api/departments`, contract M2 §2.4). */
export interface Department {
  readonly id: number;
  /** In the interface language. */
  readonly name: string;
  readonly nameAr: string;
  readonly nameEn: string | null;
  /** False = not offered in new choices. */
  readonly isActive: boolean;
  /** Employees in it now (deleted ones not counted). */
  readonly employees: number;
  /** False = an employee is or was in it: it can only be stopped. */
  readonly canDelete: boolean;
}

/** Server answers shown under the Arabic name instead of in a toast. */
export const DepartmentErrors = {
  nameTaken: 'Department.NameTaken',
} as const;
