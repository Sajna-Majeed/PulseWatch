export interface ApiResponse<T> {
  success: boolean;
  data: T | null;
  message: string | null;
  errors: string[];
  timestampUtc: string;
}

export interface HealthStatus {
  status: string;
  api: string;
  database: string;
  timestampUtc: string;
}
