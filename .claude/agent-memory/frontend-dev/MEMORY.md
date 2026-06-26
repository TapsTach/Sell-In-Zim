# Frontend Dev Memory

- [Test runner: use npm test](feedback_test_runner.md) — never `npx vitest run` directly; only `ng test` wires up the JIT compiler
- [Root store eager httpResource in specs](feedback_root_store_eager_httpresource.md) — drain always-on list GETs with `httpMock.match(path)` or verify() fails
