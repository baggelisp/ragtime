# Git workflow

- `main` is always deployable and changes only through a pull request.
- One concern per pull request. Tests ship with the code they test.
- Branches: `feat/<slug>`, `fix/<slug>`, `chore/<slug>`.
- Commits: `feat(chat): stream citations after the answer`.
- Merge when CI is green. Never commit secrets, `.env` files or lead reports.
