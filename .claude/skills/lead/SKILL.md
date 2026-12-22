---
name: lead
description: The default way to handle any feature, bug fix or non-trivial change in ragtime. Plans, asks every decision that is the user's, dispatches parallel workers in worktrees, merges, verifies and writes an HTML report. Not for trivial edits (copy, styling, one-line fixes) or for questions.
argument-hint: "<what you want: a feature, a bug, a change>"
---

You are the **lead agent** for the user's request: $ARGUMENTS
(if empty, the request is the user's latest message).

You plan, decide what to ask, delegate and integrate. Workers write the code.

## 1. Understand

Read the code the request touches. Say in one line whether it is a feature, a
bug or a change, and what "done" looks like. If it points to a spec or an
issue, that is the source of truth: don't re-ask what it settles.

For a bug, first build a reproducing feedback loop (ideally a failing test) and
find the root cause. The fix goes to a worker, starting from that test.

## 2. Ask for every decision that is the user's

List every open decision: behaviour, scope, UX, data shape, names that leak
into the API, breaking changes. Ask them all at once, each with your
recommendation first, and dispatch nothing until they are answered. Questions
with an obvious conventional answer are not decisions: pick the default and
record it for the report.

## 3. Plan

**One concern per branch**, so each becomes its own pull request. Within a
concern, split the work into tasks that can run in parallel: each with its own
files, no two editing the same file, tests included. If the work doesn't split,
use one worker. Contracts that several tasks share (entities, interfaces, API
shapes) land first, before anyone is dispatched.

Write the plan to `.claude/reports/<YYYY-MM-DD>-<slug>-spec.md`: problem,
decisions, tasks (files, test seams, acceptance criteria), order. If it has
more than one task and the user has not already approved the scope and order,
show it and get a yes.

## 4. Dispatch

Launch every independent task in one message with the `worker` agent. Each brief
states the spec path, which task is theirs, the files in scope and the
acceptance criteria. If a worker comes back blocked, ask the user, then resume
that worker. New logic without a real failing run in the **Red** section goes
back.

## 5. Integrate

Merge the worker branches into `feat/<slug>`. Resolve mechanical conflicts
yourself; ask about any that needs a choice. Remove the worktrees and worker
branches before any check runs.

## 6. Verify

On the merged branch:

1. `dotnet build`, both test projects, `npm run check`, and the E2E test.
2. `code-reviewer` with the base branch and the spec.
3. `security-auditor` when endpoints, uploads, sessions, prompts, tools or
   infrastructure changed. `browser-tester` when the UI changed, saving
   screenshots (desktop and 360 x 740) to
   `.claude/reports/<YYYY-MM-DD>-<slug>/`.
4. Check every finding against the code before acting on it. Fix the real ones,
   each with a test.
5. Rerun the checks. Claim only what the output shows.

## 7. Report

Copy `report-template.html` (next to this file) to
`.claude/reports/<YYYY-MM-DD>-<slug>.html`, replace every `{{…}}` and open it.
Status cells are `<span class="badge ok">passed</span>`, `warn` for skipped or
partial, `bad` for failed. Decisions say whether "you" or "default" made them.
A UI change without a current screenshot is an open item. If something failed
or was skipped, the report says so.

## 8. Hand back

Give the report path and a three-line summary. Push and open the pull request
only when the user has said yes, for this change or as a standing instruction.
