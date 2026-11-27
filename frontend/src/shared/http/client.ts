import axios from "axios";
import type { AxiosError } from "axios";

export type ApiError = {
  status: number;
  title: string;
  detail?: string;
  code?: string;
  errors?: Record<string, string[]>;
};

export const http = axios.create({
  baseURL: "/api",
  timeout: 20_000,
  headers: { "Content-Type": "application/json" },
});

http.interceptors.request.use((config) => {
  const token = localStorage.getItem("hrms.token");
  if (token) config.headers.Authorization = `Bearer ${token}`;
  return config;
});

http.interceptors.response.use(
  (res) => res,
  (error: AxiosError<ApiError>) => {
    if (error.response?.status === 401) {
      localStorage.removeItem("hrms.token");
      if (location.pathname !== "/login") location.assign("/login");
    }
    return Promise.reject(error);
  }
);

export function toApiError(error: unknown): ApiError {
  const e = error as AxiosError<ApiError>;
  const data = e.response?.data;

  // Chỉ dùng body của server khi đúng hợp đồng ApiError.
  // Proxy trả 500 kèm body rỗng vẫn phải ra thông báo đọc được.
  if (data && typeof data === "object" && typeof data.title === "string") {
    return data;
  }

  return {
    status: e.response?.status ?? 0,
    title: "Không kết nối được máy chủ",
    detail: "Kiểm tra lại kết nối hoặc thử lại sau.",
  };
}
