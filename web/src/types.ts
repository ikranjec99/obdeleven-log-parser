/**
 * TypeScript mirror of the API contracts and Core models.
 * ASP.NET Core serializes records in camelCase, so field names match 1:1.
 */

/** Projection returned by GET /api/logs and POST /api/logs (Contracts/LogSummary.cs). */
export interface LogSummary {
  id: string;
  fileName: string;
  uploadedUtc: string;
  logDate: string;
  car: string;
  year: number;
  vin: string;
  engine: string;
  mileageKm: number;
  moduleCount: number;
  faultCount: number;
}

/** Contracts/TimelineResponse.cs */
export interface TimelineResponse {
  from: string | null;
  to: string | null;
  count: number;
  events: TimelineEvent[];
}

/** Core/Models/TimelineEvent.cs — one flattened fault event. */
export interface TimelineEvent {
  moduleId: string;
  module: string;
  code: string;
  description: string;
  status: string;
  date: string | null;
  priority: number;
  frequencyCounter: number;
  unlearningCounter: number;
  mileageKm: number;
  engineRpm: number;
  vehicleSpeedKmh: number;
  coolantTempC: number;
  intakeAirTempC: number;
  ambientPressureMbar: number;
  voltage: number;
}

/** GET /api/logs/{id} returns the full typed parse (Core/Models/OBDLog.cs). */
export interface OBDLog {
  logDate: string;
  vehicle: VehicleInfo;
  modules: EcuModule[];
}

export interface VehicleInfo {
  vin: string;
  car: string;
  year: number;
  engine: string;
  mileage: number;
}

export interface EcuModule {
  id: string;
  systemDescription: string;
  softwareNumber: string;
  faults: FaultEntry[];
}

export interface FaultEntry {
  code: string;
  description: string;
  status: string;
  snapshot: FaultSnapshot;
}

export interface FaultSnapshot {
  priority: number;
  frequencyCounter: number;
  unlearningCounter: number;
  mileageKm: number;
  engineRpm: number;
  vehicleSpeedKmh: number;
  coolantTempC: number;
  intakeAirTempC: number;
  ambientPressureMbar: number;
  voltage: number;
  dynamicData: string;
  date: string | null;
}

/** Contracts/ErrorResponse.cs */
export interface ApiError {
  error: string;
}

export interface HealthResponse {
  status: string;
  utc: string;
  /** Per-check breakdown, e.g. { self: "Healthy", sqlite: "Healthy" }. */
  checks?: Record<string, string>;
}
