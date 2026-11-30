const SESSION_KEY = "pharmaflow-session-v2";
const TOKEN_KEY = "accessToken";
const EXPIRY_KEY = "expiresAt";
const API_URL_KEY = "pharmaflow_api_url";

function configuredBaseUrl() {
  const configured = window.PHARMAFLOW_API_URL || localStorage.getItem(API_URL_KEY);
  return String(configured || "http://localhost:5000/api").replace(/\/+$/, "");
}

function relativePublicPage(name) {
  return new URL(`../../pages/public/${name}`, import.meta.url).href;
}

export function getAccessToken() {
  return localStorage.getItem(TOKEN_KEY);
}

export function getAuthSession() {
  try {
    return JSON.parse(localStorage.getItem(SESSION_KEY) || "null");
  } catch {
    return null;
  }
}

export function setAuthSession(login) {
  const user = login.user;
  localStorage.setItem(TOKEN_KEY, login.accessToken);
  localStorage.setItem(EXPIRY_KEY, login.expiresAt);
  localStorage.setItem(SESSION_KEY, JSON.stringify({
    ...user,
    id: user.id,
    labId: user.laboratoryId,
    name: user.fullName,
    email: user.email,
    role: String(user.role || "").toUpperCase(),
    status: String(user.status || "").toUpperCase(),
    accessToken: login.accessToken,
    expiresAt: login.expiresAt
  }));
}

export function clearAuthSession() {
  localStorage.removeItem(TOKEN_KEY);
  localStorage.removeItem(EXPIRY_KEY);
  localStorage.removeItem(SESSION_KEY);
}

function redirectToLogin() {
  clearAuthSession();
  if (!location.pathname.endsWith("/pages/public/login.html")) {
    location.assign(relativePublicPage("login.html"));
  }
}

function redirectToDeactivated() {
  clearAuthSession();
  if (!location.pathname.endsWith("/pages/public/account-deactivated.html")) {
    location.assign(relativePublicPage("account-deactivated.html"));
  }
}

function getProblemMessage(problem, status) {
  const validationErrors = problem?.errors;
  if (validationErrors && typeof validationErrors === "object") {
    const messages = Object.entries(validationErrors).flatMap(([field, values]) => {
      const entries = Array.isArray(values) ? values : [values];
      const fieldName = field.replace(/^\$\./, "");
      return entries
        .filter(value => typeof value === "string" && value.trim())
        .map(value => `${fieldName}: ${value}`);
    });
    if (messages.length) return messages.join("\n");
  }

  return problem?.detail || problem?.title || `Request failed (${status}).`;
}

async function checkDeactivatedStatus() {
  const token = getAccessToken();
  if (!token) return false;
  try {
    const response = await fetch(`${configuredBaseUrl()}/auth/me`, {
      headers: { Authorization: `Bearer ${token}` }
    });
    if (!response.ok) return false;
    const user = await response.json();
    return ["INACTIVE", "DEACTIVATED"].includes(String(user.status || "").toUpperCase());
  } catch (error) {
    console.error("Unable to confirm the account status after a forbidden response.", error);
    return false;
  }
}

async function request(path, options = {}) {
  const headers = new Headers(options.headers || {});
  const token = getAccessToken();
  if (token) headers.set("Authorization", `Bearer ${token}`);

  const isForm = options.body instanceof FormData;
  if (options.body != null && !isForm && !headers.has("Content-Type")) {
    headers.set("Content-Type", "application/json");
  }

  const response = await fetch(`${configuredBaseUrl()}${path.startsWith("/") ? path : `/${path}`}`, {
    ...options,
    headers
  });

  if (response.status === 401) {
    redirectToLogin();
    throw new ApiError(response.status, "Your session has expired. Please sign in again.");
  }
  if (response.status === 403) {
    const user = getAuthSession();
    if (user?.status === "INACTIVE" || user?.status === "DEACTIVATED" ||
        await checkDeactivatedStatus()) {
      redirectToDeactivated();
    }
  }
  if (!response.ok) {
    const problem = await response.json().catch(() => null);
    throw new ApiError(
      response.status,
      getProblemMessage(problem, response.status),
      problem
    );
  }
  return response;
}

export class ApiError extends Error {
  constructor(status, message, problem = null) {
    super(message);
    this.name = "ApiError";
    this.status = status;
    this.problem = problem;
  }
}

export async function apiGet(path) {
  const response = await request(path);
  return response.status === 204 ? null : response.json();
}

export async function apiPost(path, body) {
  const response = await request(path, {
    method: "POST",
    body: body instanceof FormData ? body : JSON.stringify(body ?? {})
  });
  return response.status === 204 ? null : response.json();
}

export async function apiPut(path, body) {
  const response = await request(path, {
    method: "PUT",
    body: body instanceof FormData ? body : JSON.stringify(body ?? {})
  });
  return response.status === 204 ? null : response.json();
}

export async function apiPatch(path, body) {
  const response = await request(path, {
    method: "PATCH",
    body: body instanceof FormData ? body : JSON.stringify(body ?? {})
  });
  return response.status === 204 ? null : response.json();
}

export async function apiDelete(path) {
  const response = await request(path, { method: "DELETE" });
  return response.status === 204 ? null : response.json();
}

export async function apiUpload(path, formData, method = "POST") {
  if (!(formData instanceof FormData)) {
    throw new TypeError("apiUpload expects a FormData instance.");
  }
  const response = await request(path, { method, body: formData });
  return response.status === 204 ? null : response.json();
}

export async function apiDownload(path) {
  const response = await request(path);
  const blob = await response.blob();
  const disposition = response.headers.get("Content-Disposition") || "";
  const filename = disposition.match(/filename\*=UTF-8''([^;]+)|filename="?([^";]+)"?/i);
  return {
    blob,
    filename: filename ? decodeURIComponent(filename[1] || filename[2]) : "download"
  };
}

export function saveDownload(download) {
  const url = URL.createObjectURL(download.blob);
  const link = document.createElement("a");
  link.href = url;
  link.download = download.filename;
  link.click();
  setTimeout(() => URL.revokeObjectURL(url), 1000);
}
