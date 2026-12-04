import axios from "axios";

const api = axios.create({
  baseURL: "http://localhost:8080/api",
  headers: {
    "Content-Type": "application/json",
  },
});

// Automatically attach JWT token to API requests.
api.interceptors.request.use((config) => {
  const token = localStorage.getItem("dormhub_token");

  if (token) {
    config.headers.Authorization = `Bearer ${token}`;
  }

  return config;
});

// ==================== AUTHENTICATION ====================

export interface LoginRequest {
  username: string;
  password: string;
}

export interface LoginResponse {
  accessToken: string;
  expiresAtUtc: string;
  role: string;
  studentId: string | null;
}

export const login = async (
  username: string,
  password: string
): Promise<LoginResponse> => {
  const response = await api.post<LoginResponse>("/auth/login", {
    username,
    password,
  });

  localStorage.setItem("dormhub_token", response.data.accessToken);
  localStorage.setItem("dormhub_role", response.data.role);

  return response.data;
};

export const getCurrentUser = async () => {
  const response = await api.get("/auth/me");
  return response.data;
};

export const logout = () => {
  localStorage.removeItem("dormhub_token");
  localStorage.removeItem("dormhub_role");
};

// ==================== BUILDINGS ====================

export interface Building {
  id: string;
  name: string;
  address: string | null;
}

export interface CreateBuildingRequest {
  name: string;
  address?: string | null;
}

export const getBuildings = async (): Promise<Building[]> => {
  const response = await api.get<Building[]>("/buildings");
  return response.data;
};

export const createBuilding = async (
  data: CreateBuildingRequest
): Promise<Building> => {
  const response = await api.post<Building>("/buildings", data);
  return response.data;
};

// ==================== ROOMS ====================

export interface Room {
  id: string;
  building: string;
  number: string;
  capacity: number;
  occupied: number;
  monthlyPrice: number;
  status: string;
}

export interface CreateRoomRequest {
  buildingId: string;
  number: string;
  capacity: number;
  monthlyPrice: number;
}

export interface UpdateRoomRequest {
  capacity?: number | null;
  status?: string | null;
}

export const getRooms = async (params?: {
  onlyWithVacancy?: boolean;
  buildingId?: string;
}): Promise<Room[]> => {
  const response = await api.get<Room[]>("/rooms", { params });
  return response.data;
};

export const getRoom = async (id: string): Promise<Room> => {
  const response = await api.get<Room>(`/rooms/${id}`);
  return response.data;
};

export const createRoom = async (
  data: CreateRoomRequest
): Promise<Room> => {
  const response = await api.post<Room>("/rooms", data);
  return response.data;
};

export const updateRoom = async (
  id: string,
  data: UpdateRoomRequest
): Promise<Room> => {
  const response = await api.patch<Room>(`/rooms/${id}`, data);
  return response.data;
};

// ==================== STUDENTS ====================

export interface Student {
  id: string;
  studentCode: string;
  fullName: string;
  email: string | null;
  phone: string | null;
}

export interface CreateStudentRequest {
  studentCode: string;
  fullName: string;
  email?: string | null;
  phone?: string | null;
  password: string;
}

export const getStudents = async (
  search?: string
): Promise<Student[]> => {
  const response = await api.get<Student[]>("/students", {
    params: search ? { search } : {},
  });
  return response.data;
};

export const createStudent = async (
  data: CreateStudentRequest
): Promise<Student> => {
  const response = await api.post<Student>("/students", data);
  return response.data;
};

// ==================== CONTRACTS ====================

export interface Contract {
  id: string;
  studentId: string;
  studentCode: string;
  studentName: string;
  roomId: string;
  building: string;
  roomNumber: string;
  startDate: string;
  endDate: string;
  status: string;
  terminatedOn: string | null;
}

export interface CreateContractRequest {
  studentId: string;
  roomId: string;
  startDate: string;
  endDate: string;
}

export interface RenewContractRequest {
  newEndDate: string;
}

export const getContracts = async (): Promise<Contract[]> => {
  const response = await api.get<Contract[]>("/contracts");
  return response.data;
};
export const getContract = async (id: string): Promise<Contract> => {
  const response = await api.get<Contract>(`/contracts/${id}`);
  return response.data;
};

export const createContract = async (
  data: CreateContractRequest
): Promise<Contract> => {
  const response = await api.post<Contract>("/contracts", data);
  return response.data;
};

export const terminateContract = async (
  id: string
): Promise<Contract> => {
  const response = await api.post<Contract>(
    `/contracts/${id}/terminate`
  );
  return response.data;
};

export const renewContract = async (
  id: string,
  data: RenewContractRequest
): Promise<Contract> => {
  const response = await api.post<Contract>(
    `/contracts/${id}/renew`,
    data
  );
  return response.data;
};

// ==================== INVOICES ====================

export interface Invoice {
  id: string;
  contractId: string;
  studentCode: string;
  studentName: string;
  building: string;
  roomNumber: string;
  month: number;
  year: number;
  electricKwh: number;
  waterM3: number;
  electricAmount: number;
  waterAmount: number;
  roomFee: number;
  totalAmount: number;
  status: string;
  dueDate: string;
  paidAtUtc: string | null;
}

export interface GenerateInvoicesRequest {
  roomId: string;
  month: number;
  year: number;
  electricReading: number;
  waterReading: number;
}

export const getInvoices = async (): Promise<Invoice[]> => {
  const response = await api.get<Invoice[]>("/invoices");
  return response.data;
};

export const generateInvoices = async (
  data: GenerateInvoicesRequest
) => {
  const response = await api.post("/invoices/generate", data);
  return response.data;
};

export const payInvoice = async (id: string) => {
  const response = await api.post(`/invoices/${id}/pay`);
  return response.data;
};

// ==================== GATE ====================

export interface GateLog {
  id?: string;
  granted?: boolean;
  reason?: string;
  studentCode?: string | null;
  studentName?: string | null;
  room?: string | null;
  scannedAtUtc?: string;
}

export interface GateScanRequest {
  token: string;
}

export const getGateLogs = async (
  take = 50
): Promise<GateLog[]> => {
  const response = await api.get<GateLog[]>("/gate/logs", {
    params: { take },
  });
  return response.data;
};

export const scanGate = async (data: GateScanRequest) => {
  const response = await api.post("/gate/scan", data);
  return response.data;
};

export default api;