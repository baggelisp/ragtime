# TypeScript and React conventions

## Files and folders

- One routed page per folder, one level deep, kebab-case: `src/pages/chat/`.
  Its parts live in `_components/` and `_hooks/`, never beside the page file.
- One component per file. Used by two or more pages: `src/components/<domain>/`.
  Used once: stays next to its only consumer.
- Three or more components sharing a name prefix move into a folder named after
  the parent, one level deep.
- `src/utils/` holds static-method classes (`DateUtility.formatDate(...)`),
  never loose functions. Each method has tests for null, empty and zero.
- `src/api/` holds one static-method class per resource (`DocumentsApi.list(…)`);
  `src/schemas/` holds the zod schemas and their inferred types, `<domain>.schema.ts`.
- Constants used by several files: `src/constants/<domain>.constant.ts`.

## Components

- `const Name = ({ … }: NameProps) => { … }`. Never `function`. Props types are
  named after the component.
- Sub-components carry the parent's prefix (`ChatMessageCitation`). Suffix by
  role: `*Dialog`, `*Form`, `*List`, `*Card`, `*Section`, `*Tag`, `*Alert`.
- No fragment roots. No helpers that return JSX: make a component.
- No `??`, `||` or ternaries inside JSX. Resolve into a `const` before the
  `return`, with a `decide*` function at the bottom of the file.
- No inline arrow functions on JSX props: declare `handle*`.
- No `{flag && <X />}`: pass `isVisible` and return `null` inside. For either/or,
  branch in the parent with an early return.
- No `.map()` with item markup in a template: extract a `*List`.
- No prop spreading. Pass whole objects, not their fields one by one.
- Props are required unless a call site really omits them, and exist only if
  their value varies.
- Booleans are positive: `isVisible`, `isDisabled`.
- Absent values are `null`, not `undefined`.
- A component never sets its own outer margin. The parent owns spacing with
  `gap-*`.

## Mobile first

- Unprefixed Tailwind classes describe the phone; `md:` and up widen it. No
  `max-*` rescue breakpoints.
- Rows wrap (`flex-wrap`), grids start at one column, tap targets are at least
  40px, and nothing scrolls the page sideways. Check at 360 x 740.
- Tailwind classes are written inline, never extracted to constants.

## State and data

- Logic lives in hooks, markup in components. A custom hook never calls another
  custom hook; the component wires them together.
- Server state goes through TanStack Query. Never `useEffect` + `fetch`.
- No `setState` in `useEffect`; derive values, or reset with `key`.
- State transitions with more than one field are pure functions in a reducer.
- Loading and error state per request, never one combined flag.

## Forms and feedback

- React Hook Form with a zod schema factory that takes `t`. Every field has a
  bounded rule with a translated message shown on the field.
- Errors are alerts that stay on screen, never toasts.
- Destructive actions ask for confirmation.

## Text

- All visible text goes through `useTranslation`; keys are static literals and
  exist in both `en.json` and `el.json`. Plurals through i18n. No em dashes.
- A code from the API may pick its text through a typed map to literal keys
  (`as const`), so the key type stays a union of real keys.

## TypeScript

- No `any`, no `as` casts (except `as const`); parse unknown data with zod.
- More than two parameters: one object typed `<FunctionName>Params`.
- `is*` for predicates, `decide*` for resolvers. Full words, no single letters.
- Early returns, `const` over `let`, named constants for domain values.
- A `switch` returns per case and always has a `default`.
- When an expression spans lines, the operator starts the line (Prettier does
  this). Single quotes, no semicolons, four spaces.
