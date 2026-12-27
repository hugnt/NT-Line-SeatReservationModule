import type {
  ApiRequestLog,
  ApiVersionInfo,
  HateoasLink,
  ProblemDetails,
} from '../types/cinema';
import {isSafeApiHref, parseApiVersionInfo} from '../utils/cinemaRules';
import {generateUuid} from './sessionStorage';

const INSPECTED_HEADERS = [
  'api-supported-versions',
  'api-deprecated-versions',
  'sunset',
  'deprecation',
  'x-idempotency-replay',
  'x-cache',
  'retry-after',
  'x-ratelimit-remaining',
];

export class ApiProblemError extends Error {
  public readonly problem: ProblemDetails;
  public readonly headers: Record<string, string>;

  constructor(problem: ProblemDetails, headers: Record<string, string> = {}) {
    super(problem.detail || problem.title || `HTTP ${problem.status}`);
    this.name = 'ApiProblemError';
    this.problem = problem;
    this.headers = headers;
  }
}

export interface ApiRequestOptions {
  method: string;
  url: string;
  guestId?: string;
  body?: unknown;
  idempotencyKey?: string;
  recordLog?: boolean;
}

export interface ApiResult<T> {
  data: T;
  status: number;
  latencyMs: number;
  headers: Record<string, string>;
  versionInfo: ApiVersionInfo;
}

type LogListener = (logs: ApiRequestLog[]) => void;

let requestLogs: ApiRequestLog[] = [];
const logListeners = new Set<LogListener>();

export function subscribeApiLogs(listener: LogListener): () => void {
  logListeners.add(listener);
  listener(requestLogs);
  return () => {
    logListeners.delete(listener);
  };
}

function pushLog(entry: ApiRequestLog): void {
  requestLogs = [entry, ...requestLogs].slice(0, 5);
  for (const listener of logListeners) {
    listener(requestLogs);
  }
}

function extractInspectedHeaders(headers: Headers): Record<string, string> {
  const out: Record<string, string> = {};
  for (const key of INSPECTED_HEADERS) {
    const val = headers.get(key);
    if (val !== null) {
      out[key] = val;
    }
  }
  return out;
}

function defaultErrorTitle(status: number): string {
  switch (status) {
    case 400:
      return 'Yêu cầu không hợp lệ';
    case 403:
      return 'Không có quyền truy cập';
    case 404:
      return 'Không tìm thấy dữ liệu';
    case 409:
      return 'Xung đột trạng thái ghế';
    case 429:
      return 'Quá nhiều yêu cầu';
    default:
      return `Lỗi máy chủ (${status})`;
  }
}

function defaultErrorDetail(status: number): string {
  switch (status) {
    case 409:
      return 'Ghế bạn chọn vừa được người khác giữ hoặc đã bán.';
    case 429:
      return 'Hệ thống đang giới hạn tần suất gửi yêu cầu. Vui lòng thử lại sau.';
    default:
      return 'Đã có lỗi xảy ra khi xử lý yêu cầu. Vui lòng thử lại.';
  }
}

function extractValidationSummary(errors?: Record<string, string[]>): string | undefined {
  if (!errors) return undefined;
  const messages = Object.values(errors).flat().filter(Boolean);
  return messages.length > 0 ? messages.join(' ') : undefined;
}

/**
 * Base HTTP client for SeatReservation.API.
 * Handles guest/idempotency headers, latency tracking, version header parsing,
 * request logging for Dev Lab, and RFC 7807 ProblemDetails error normalization.
 */
export async function requestJson<T>(options: ApiRequestOptions): Promise<ApiResult<T>> {
  const {method, url, guestId, body, idempotencyKey, recordLog = true} = options;
  const headers: Record<string, string> = {
    Accept: 'application/json, application/problem+json',
  };

  if (guestId) {
    headers['X-Guest-Id'] = guestId;
  }
  if (body !== undefined) {
    headers['Content-Type'] = 'application/json';
  }
  if (idempotencyKey) {
    headers['Idempotency-Key'] = idempotencyKey;
  }

  const startedAt = performance.now();
  let response: Response;

  try {
    response = await fetch(url, {
      method,
      headers,
      body: body !== undefined ? JSON.stringify(body) : undefined,
    });
  } catch {
    const latencyMs = Math.round(performance.now() - startedAt);
    if (recordLog) {
      pushLog({
        id: generateUuid(),
        timestamp: new Date().toLocaleTimeString('vi-VN', {hour12: false}),
        method,
        url,
        status: 0,
        latencyMs,
        headers: {},
      });
    }
    throw new ApiProblemError({
      status: 0,
      title: 'Không thể kết nối máy chủ API',
      detail: 'Kiểm tra kết nối mạng hoặc trạng thái dịch vụ Backend .NET Web API.',
    });
  }

  const latencyMs = Math.max(1, Math.round(performance.now() - startedAt));
  const inspectedHeaders = extractInspectedHeaders(response.headers);
  const versionInfo = parseApiVersionInfo(inspectedHeaders);

  if (recordLog) {
    pushLog({
      id: generateUuid(),
      timestamp: new Date().toLocaleTimeString('vi-VN', {hour12: false}),
      method,
      url,
      status: response.status,
      latencyMs,
      headers: inspectedHeaders,
    });
  }

  if (response.status === 204) {
    return {
      data: undefined as T,
      status: 204,
      latencyMs,
      headers: inspectedHeaders,
      versionInfo,
    };
  }

  let parsedBody: unknown = null;
  try {
    parsedBody = await response.json();
  } catch {
    parsedBody = null;
  }

  if (!response.ok) {
    const p = (parsedBody ?? {}) as Partial<ProblemDetails>;
    const validationSummary = extractValidationSummary(p.errors);
    const problem: ProblemDetails = {
      type: p.type,
      title: p.title || defaultErrorTitle(response.status),
      status: p.status || response.status,
      detail: p.detail || validationSummary || defaultErrorDetail(response.status),
      errors: p.errors,
    };
    throw new ApiProblemError(problem, inspectedHeaders);
  }

  return {
    data: parsedBody as T,
    status: response.status,
    latencyMs,
    headers: inspectedHeaders,
    versionInfo,
  };
}

/**
 * Executes an API call directly from a backend HATEOAS `_links` entry after validating its href.
 */
export async function followLink<T>(
  link: HateoasLink,
  options: Omit<ApiRequestOptions, 'method' | 'url'> & {fallbackMethod?: string} = {},
): Promise<ApiResult<T>> {
  if (!isSafeApiHref(link.href)) {
    throw new ApiProblemError({
      status: 400,
      title: 'Liên kết HATEOAS không hợp lệ',
      detail: `Đường dẫn "${link.href}" không thuộc phạm vi /api/.`,
    });
  }

  return requestJson<T>({
    ...options,
    method: link.method || options.fallbackMethod || 'GET',
    url: link.href,
  });
}
