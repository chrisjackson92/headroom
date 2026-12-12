/**
 * Net worth history on the Accounts page (CON-002 §4 `GET /net-worth/history`, T-047).
 *
 * **Design decisions:**
 * - The range and the view live in the URL (`?range=6m&view=split`) and default values are kept
 *   out of it, so the common link stays short. Changing either replaces the history entry
 *   instead of piling up back-button steps.
 * - The request is explicit: `from`, `to` and `interval` from `rangeRequest`, with `to` being
 *   today in the user's time zone.
 * - Own loading, error and empty states (`DataBoundary`), so a failing history never blanks the
 *   account list. "Empty" is handled by the chart frame, which keeps the range filter visible.
 */
import { useSearchParams } from "react-router";

import { DataBoundary } from "@/components/domain/data-boundary";
import { NetWorthHistory } from "@/components/domain/net-worth-history";
import { Skeleton } from "@/components/ui/skeleton";
import { useNetWorthHistory } from "@/hooks/api/use-accounts";
import { todayIn } from "@/lib/dates";
import {
  DEFAULT_RANGE,
  DEFAULT_VIEW,
  type HistoryView,
  parseRange,
  parseView,
  type RangeKey,
  rangeRequest,
} from "@/lib/net-worth-range";

const RANGE_PARAM = "range";
const VIEW_PARAM = "view";

export function NetWorthHistorySection({ timeZone }: { timeZone: string }) {
  const [params, setParams] = useSearchParams();
  const range = parseRange(params.get(RANGE_PARAM));
  const view = parseView(params.get(VIEW_PARAM));
  const history = useNetWorthHistory(rangeRequest(range, todayIn(timeZone)));

  const setParam = (name: string, value: string, fallback: string) => {
    setParams(
      (current) => {
        const next = new URLSearchParams(current);
        if (value === fallback) next.delete(name);
        else next.set(name, value);
        return next;
      },
      { replace: true },
    );
  };

  return (
    <DataBoundary
      query={history}
      label="net worth history"
      skeleton={<Skeleton className="h-96 w-full" />}
      isEmpty={() => false}
      data-testid="net-worth-history-data"
    >
      {(points) => (
        <NetWorthHistory
          points={points}
          range={range}
          view={view}
          onRange={(next: RangeKey) => {
            setParam(RANGE_PARAM, next, DEFAULT_RANGE);
          }}
          onView={(next: HistoryView) => {
            setParam(VIEW_PARAM, next, DEFAULT_VIEW);
          }}
        />
      )}
    </DataBoundary>
  );
}
