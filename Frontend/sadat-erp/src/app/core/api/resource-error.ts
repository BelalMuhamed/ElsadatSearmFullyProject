import { generalMessage } from './api.interceptor';
import { ApiError, ClientErrorCodes } from './api.models';

/**
 * The `ApiError` behind a resource's `error()`; null when there is none. The interceptor already
 * turns failures into `ApiError`; the resource wraps it (it is not an `Error`), so it is read back
 * from `cause`. Anything else is a client bug.
 */
export function resourceError(error: unknown): ApiError | null {
  if (!error) {
    return null;
  }
  if (error instanceof ApiError) {
    return error;
  }
  const cause = (error as { cause?: unknown }).cause;
  return cause instanceof ApiError ? cause : new ApiError(-1, ClientErrorCodes.unexpected, generalMessage(500));
}
