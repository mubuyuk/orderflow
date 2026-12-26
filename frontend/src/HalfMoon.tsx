/** The restaurant's mark: a folded pizza that is also a half moon. */
export function HalfMoon() {
  return (
    <svg className="half-moon" viewBox="0 0 100 200" aria-hidden="true">
      <path d="M0 0a100 100 0 0 1 0 200z" fill="var(--crust)" />
      <path d="M0 14a86 86 0 0 1 0 172z" fill="var(--moon)" />
      <circle cx="34" cy="62" r="11" fill="var(--tomato)" />
      <circle cx="56" cy="112" r="11" fill="var(--tomato)" />
      <circle cx="22" cy="146" r="11" fill="var(--tomato)" />
      <circle cx="22" cy="104" r="5" fill="var(--basil)" />
      <circle cx="62" cy="80" r="5" fill="var(--basil)" />
    </svg>
  )
}
