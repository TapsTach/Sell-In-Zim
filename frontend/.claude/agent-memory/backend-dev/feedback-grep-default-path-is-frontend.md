---
name: grep-default-path-is-frontend
description: The Grep/Glob default search path is the frontend cwd, not the backend — pass an explicit backend path
metadata:
  type: feedback
---

The agent working directory is `frontend/`, so Grep/Glob with no `path` search the frontend tree and
will miss backend files (e.g. a backend slice can appear "not found" while only its frontend
counterpart matches).

**Why:** wasted a round confirming a backend file existed because the default-path Grep returned only
frontend hits.
**How to apply:** when searching backend code, pass an absolute `path` under
`c:\Users\TapiwaTachiona\Desktop\Learn\Sale In Zim\backend\` (or use `ls`/Bash with the full path).
