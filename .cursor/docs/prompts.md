# Prompts that work well in this repo

Copy, fill the `<…>`, paste into Cursor chat / agent.

**New use case**
> Using the add-use-case skill, add `<what>` to the `<Employee|Leave>` module. Rule: `<rule in one sentence>`. Add the rule to MODULE_SPECIFICATION with the next ID, tests first, then MVC + API.

**Policy change from the client**
> Using the leave-policy-change skill: the client wants `<policy>`. Show me which files change and the new spec row before editing.

**Bug**
> `<symptom, URL, user role>`. Check `.cursor/docs/gotchas.md` first. Write a failing test that reproduces it, then fix.

**Review before sending to client**
> Run the code-review skill on the changes since `<branch/commit>`. Then run verify-app and give me a one-paragraph summary I can paste into the PR.

**New module**
> Using the add-module skill, scaffold `<Attendance>` with only: `<feature list>`. Ask me about anything listed under open questions in roadmap-backlog.md before deciding.

**Explain for client**
> Explain how `<feature>` works for a non-technical HR reviewer, using the rule IDs from MODULE_SPECIFICATION. Max 10 lines.
