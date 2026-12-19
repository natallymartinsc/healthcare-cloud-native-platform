export interface Paged<T> {
  items: T[];
  page: number;
  pageSize: number;
  totalCount: number;
}

export type Sex = 'Female' | 'Male' | 'Other' | 'Unknown';
export const SEXES: readonly Sex[] = ['Female', 'Male', 'Other', 'Unknown'];

export interface Patient {
  id: string;
  medicalRecordNumber: string;
  givenName: string;
  familyName: string;
  birthDate: string;
  sex: Sex;
  status: 'Active' | 'Inactive';
  deactivationReason: string | null;
  createdAt: string;
  updatedAt: string;
}

export interface PatientInput {
  givenName: string;
  familyName: string;
  birthDate: string;
  sex: Sex;
}

export interface RegisterPatientInput extends PatientInput {
  medicalRecordNumber: string;
}

export interface PatientHistoryEntry {
  id: string;
  changeType: string;
  occurredAt: string;
  details: string;
}

export const DEVICE_TYPES = [
  'VitalSignsMonitor',
  'PulseOximeter',
  'EcgMonitor',
  'Thermometer',
  'BloodPressureMonitor',
] as const;
export type DeviceType = (typeof DEVICE_TYPES)[number];

export interface Assignment {
  id: string;
  deviceId: string;
  patientId: string;
  assignedAt: string;
  unassignedAt: string | null;
}

export interface Device {
  id: string;
  serialNumber: string;
  type: DeviceType;
  model: string;
  firmwareVersion: string;
  status: 'Active' | 'Retired';
  supportedSignals: string[];
  registeredAt: string;
  retiredAt: string | null;
  currentAssignment: Assignment | null;
}

export interface RegisterDeviceInput {
  serialNumber: string;
  type: DeviceType;
  model: string;
  firmwareVersion: string;
}
