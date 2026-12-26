import { useEffect, useState } from 'react'

/** State that survives a page reload but not a closed tab. */
export function useSessionState<T>(key: string, initial: T) {
  const [value, setValue] = useState<T>(() => {
    try {
      const saved = sessionStorage.getItem(key)
      return saved === null ? initial : (JSON.parse(saved) as T)
    } catch {
      return initial
    }
  })

  useEffect(() => {
    try {
      sessionStorage.setItem(key, JSON.stringify(value))
    } catch {
      // Storage can be blocked or full. The page still works without it.
    }
  }, [key, value])

  return [value, setValue] as const
}
