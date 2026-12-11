/**
 * MSW handlers typed from the generated `schema.d.ts` (AGT-002-FE §5).
 *
 * `mockRoute(method, path, status, body)` only compiles when `path` and `method` exist in the
 * OpenAPI document and `body` matches the declared response for `status`, so contract drift
 * breaks tests at compile time. `mockProblem()` returns RFC 9457 errors for any route (CON-002:
 * every route may also return 401/404/429 without listing them).
 *
 * @example
 * ```ts
 * server.use(mockRoute("get", "/health/ready", 200, "Healthy"));
 * server.use(mockProblem("get", "/health/ready", problem(503, "internal_error")));
 * ```
 */
import { http, HttpResponse } from "msw/http";

import type { components, paths } from "@/lib/api/schema";

type HttpMethod = "get" | "post" | "put" | "patch" | "delete";
type Operation<P extends keyof paths, M extends HttpMethod> = NonNullable<paths[P][M]>;
type Responses<P extends keyof paths, M extends HttpMethod> =
  Operation<P, M> extends { responses: infer R } ? R : never;
type BodyOf<R> = R extends { content: infer C } ? C[keyof C] : null;

export type HeadroomProblem = components["schemas"]["HeadroomProblem"];
export type HeadroomValidationProblem = components["schemas"]["HeadroomValidationProblem"];

/** `/api/accounts/{id}` → `/api/accounts/:id` (MSW path syntax), resolved against the page. */
function toMswPath(path: string): string {
  return path.replace(/\{(\w+)\}/g, ":$1");
}

function respond(status: number, body: unknown, headers: Record<string, string> = {}): Response {
  if (body === null || body === undefined) return new HttpResponse(null, { status, headers });
  if (typeof body === "string") return HttpResponse.text(body, { status, headers });
  return HttpResponse.json(body as Record<string, unknown>, { status, headers });
}

/** A handler whose body is checked against the documented response for `status`. */
export function mockRoute<
  P extends keyof paths,
  M extends HttpMethod,
  S extends keyof Responses<P, M> & number,
>(
  method: M,
  path: P,
  status: S,
  body: BodyOf<Responses<P, M>[S]>,
  headers?: Record<string, string>,
) {
  return http[method](toMswPath(path), () => respond(status, body, headers));
}

/**
 * Like `mockRoute`, but also records each request body so a test can assert what was sent.
 * Returns the handler and the live list of bodies (`undefined` for requests without a body).
 */
export function recordRoute<
  P extends keyof paths,
  M extends HttpMethod,
  S extends keyof Responses<P, M> & number,
>(method: M, path: P, status: S, body: BodyOf<Responses<P, M>[S]>) {
  const bodies: unknown[] = [];
  const handler = http[method](toMswPath(path), async ({ request }) => {
    const text = await request.text();
    const parsed: unknown = text.length > 0 ? JSON.parse(text) : undefined;
    bodies.push(parsed);
    return respond(status, body);
  });
  return { handler, bodies };
}

/** A Problem Details error response for any documented route. */
export function mockProblem(
  method: HttpMethod,
  path: keyof paths,
  body: HeadroomProblem | HeadroomValidationProblem,
  headers: Record<string, string> = {},
) {
  return http[method](toMswPath(path), () =>
    HttpResponse.json(body, {
      status: body.status,
      headers: { "Content-Type": "application/problem+json", ...headers },
    }),
  );
}

/** Builds a CON-001 §3 Problem Details body. */
export function problem(
  status: number,
  code: string,
  extra: Partial<HeadroomValidationProblem> = {},
): HeadroomProblem | HeadroomValidationProblem {
  return {
    type: `https://headroom.app/errors/${code}`,
    title: code.replace(/_/g, " "),
    status,
    code,
    traceId: "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-01",
    ...extra,
  };
}
