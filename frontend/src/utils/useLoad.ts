import { useEffect, useState, type DependencyList } from 'react'

/** Loads data on mount and when dependencies change; errors are rethrown during render for the route error page. */
export function useLoad<T>(load: () => Promise<T>, deps: DependencyList) {
  const [data, setData] = useState<T | undefined>(undefined)
  const [error, setError] = useState<unknown>(undefined)

  useEffect(() => {
    let active = true
    load()
      .then((result) => active && setData(result))
      .catch((reason: unknown) => active && setError(reason))
    return () => {
      active = false
    }
    // The caller's dependency list decides when to reload, like useCallback.
    // oxlint-disable-next-line react-hooks/exhaustive-deps
  }, deps)

  if (error) throw error

  return { data }
}
